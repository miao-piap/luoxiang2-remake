using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Luo2.Core
{
    [Serializable]
    public sealed class HotUpdateConfig
    {
        public string repoSlug = "miao-piap/luoxiang2-remake";
        public string clientVersion = "0.03";
        public int builtInContentVersion = 3;
        public string[] mirrorPrefixes = { "https://gh-proxy.org/", "https://gh-proxy.com/" };
        public string announcementId = "v0.03";
        public string announcementTitle = "v0.03 更新公告 · 缥缈游戏开屏、安卓适配与音画重做";
        public string announcementDate = "2026-12-22";
        public string announcementBody =
            "① 新增「缥缈游戏」开屏动画：星雾徽章渐入渐出，点击或按空格可跳过。\n" +
            "② 安卓全面适配：放大字体/界面、CG 超宽屏铺满、原生触屏提示并隐藏电脑键帽。\n" +
            "③ 全角色与投射物特效重做：夏威松拳风、卓佳滨飞镖查克拉拖尾、苦无/风刃/刀光/喝药/换人升级。\n" +
            "④ 全面重制战斗音效并移除旧版 AI 配音：实录打击/刀剑/风魔法/重锤/破盾/喝药/落地音效，保留 5 首 PeriTune 自适应配乐。\n" +
            "⑤ 修复任务栏星标排版、街道接缝与移动端 HUD 间距；对话期自动隐退触屏摇杆。";
    }

    [Serializable]
    public sealed class HotUpdateManifest
    {
        public string clientVersion = "0.03";
        public int contentVersion = 3;
        public string contentZipUrl = "";
        public string contentSha256 = "";
        public string releasePageUrl = "";
        public string windowsDownloadUrl = "";
        public string androidDownloadUrl = "";
        public string announcementId = "";
        public string announcementTitle = "";
        public string announcementDate = "";
        public string announcementBody = "";
        public string[] mirrorPrefixes;
        // Base64 RSA-2048 PKCS#1 v1.5 / SHA-256 signature over CanonicalManifestText().
        // Unsigned or badly signed manifests are rejected fail-closed; the private
        // key lives outside the repo (Tools/sign-hotupdate.py), only the public
        // key below is embedded.
        public string signature = "";
    }

    [Serializable]
    public sealed class HotUpdateLocalState
    {
        public int appliedContentVersion = 1;
        public string appliedSha256 = "";
        public string lastCheckedAt = "";
    }

    [Serializable]
    public sealed class LocOverrideEntry
    {
        public string key = "";
        public string value = "";
    }

    [Serializable]
    public sealed class LocOverridePack
    {
        public int contentVersion = 1;
        public LocOverrideEntry[] zh;
        public LocOverrideEntry[] en;
    }

    /// <summary>
    /// V30 Update Announcement & Hot-Update Service:
    /// - Works cleanly offline with built-in announcement config inside StreamingAssets (and embedded fallback for Android APK).
    /// - Checks GitHub Releases / raw manifest (with China mirror fallbacks) when repoSlug is configured.
    /// - Downloads content hot-patch ZIPs, verifies SHA-256, extracts safely (Zip-Slip guarded), and applies live Loc overrides.
    /// </summary>
    public sealed class HotUpdateService : MonoBehaviour
    {
        // --- Trust root & hard limits (first-batch audit fixes) ---
        private const string AllowedRepoPath = "/miao-piap/luoxiang2-remake/";
        private const long MaxManifestBytes = 256 * 1024;
        private const long MaxZipBytes = 50L * 1024 * 1024;
        private const long MaxEntryBytes = 20L * 1024 * 1024;
        private const long MaxTotalUncompressedBytes = 100L * 1024 * 1024;
        private const int MaxZipEntries = 200;
        private const int MaxLocEntries = 5000;
        private static readonly string[] AllowedMirrorHosts = { "gh-proxy.org", "gh-proxy.com" };
        // RSA-2048 public key (modulus/exponent), private key outside repo.
        private const string PublicKeyModulusB64 =
            "wwV05ZrI+Tfinc/cdjiWgZGpuOUgE2dGxGHS3pYIl0xz5TIztkujPxsFq0Ky2OxaiMYtAvGVVCTXgWDBQriWoXM+GTZOm3wpFhcQkNrQCrMhQUcHf7L0kSmTHuUdgI62dBIdqMjpVhmaN9YpMgDTsxd449ID8VeW/ALHLAk3b1Dn9QnggBybzFTZzuMWBVHDEN0lljaRegY1/KHaX1atSi24ZQi95tHavBsRs2bpveksr2/dl8lBfcyPNn/pGYwdIdIf694WbbZP2mTs4Q0WbdCzKvQUrkEPJXPUkC5hxcV8i8/8uXvjNXppxgMuzFfLNzuokpsXyvFVNYBuasAvjQ==";
        private const string PublicKeyExponentB64 = "AQAB";

        public static HotUpdateService Instance { get; private set; }

        public event Action OnStateChanged;

        public string ClientVersion { get; private set; } = "0.03";
        public int AppliedContentVersion { get; private set; } = 3;
        public int LatestContentVersion { get; private set; } = 3;
        public string LatestClientVersion { get; private set; } = "0.03";

        public string CurrentAnnouncementId { get; private set; } = "v0.03";
        public string CurrentAnnouncementTitle { get; private set; } = "";
        public string CurrentAnnouncementDate { get; private set; } = "";
        public string CurrentAnnouncementBody { get; private set; } = "";

        public string StatusMessage { get; private set; } = "";
        public float Progress { get; private set; }
        public bool IsBusy { get; private set; }
        public bool HasHotPatchAvailable { get; private set; }
        public bool HasClientUpgradeAvailable { get; private set; }
        public bool HasUnreadAnnouncement =>
            !string.IsNullOrEmpty(CurrentAnnouncementId) &&
            SaveService.Data.lastSeenAnnouncementId != CurrentAnnouncementId;

        private HotUpdateConfig _config = new HotUpdateConfig();
        private HotUpdateManifest _remoteManifest;
        private HotUpdateLocalState _localState = new HotUpdateLocalState();
        private Coroutine _activeRoutine;
        private bool _verifyMode;
        private string _workingMirrorPrefix = "https://gh-proxy.org/";

        private string RootDir => Path.Combine(Application.persistentDataPath, "HotUpdate");
        private string StatePath => Path.Combine(RootDir, "local_state.json");
        private string CachedManifestPath => Path.Combine(RootDir, "cached_manifest.json");
        private string PackDir => Path.Combine(RootDir, "pack");
        private string LocOverridePath => Path.Combine(PackDir, "loc_overrides.json");

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _verifyMode = HasVerifyArg();
            InitializeFromDisk();
        }

        private void Start()
        {
            if (!_verifyMode && !string.IsNullOrWhiteSpace(_config.repoSlug))
            {
                CheckForUpdates(silent: true);
            }
        }

        private static bool HasVerifyArg()
        {
            try
            {
                foreach (var a in Environment.GetCommandLineArgs())
                    if (string.Equals(a, "-luo2-verify", StringComparison.OrdinalIgnoreCase))
                        return true;
            }
            catch { }
            return false;
        }

        private void InitializeFromDisk()
        {
            _config = LoadBuiltInConfig();
            ClientVersion = string.IsNullOrWhiteSpace(_config.clientVersion) ? Application.version : _config.clientVersion;
            if (string.IsNullOrWhiteSpace(ClientVersion)) ClientVersion = "0.03";
            LatestClientVersion = ClientVersion;

            _localState = LoadLocalState();
            AppliedContentVersion = Mathf.Max(_config.builtInContentVersion, _localState.appliedContentVersion);
            LatestContentVersion = AppliedContentVersion;

            ApplyAnnouncement(_config.announcementId, _config.announcementTitle, _config.announcementDate, _config.announcementBody);

            // Overlay cached remote manifest announcement only if it is at least as new as the built-in config
            if (File.Exists(CachedManifestPath))
            {
                try
                {
                    var cached = JsonUtility.FromJson<HotUpdateManifest>(File.ReadAllText(CachedManifestPath, Encoding.UTF8));
                    if (cached != null && !IsManifestTrusted(cached))
                    {
                        // Tampered/unsigned cache: drop it, never apply.
                        try { File.Delete(CachedManifestPath); } catch { }
                        cached = null;
                    }
                    if (cached != null)
                    {
                        int verCmp = CompareSemVer(cached.clientVersion, ClientVersion);
                        bool cachedIsNewerOrSame = verCmp > 0 || (verCmp == 0 && cached.contentVersion >= _config.builtInContentVersion);
                        if (cachedIsNewerOrSame)
                        {
                            _remoteManifest = cached;
                            if (!string.IsNullOrEmpty(cached.announcementTitle))
                                ApplyAnnouncement(cached.announcementId, cached.announcementTitle, cached.announcementDate, cached.announcementBody);
                            EvaluateRemoteFlags(cached);
                        }
                        else
                        {
                            try { File.Delete(CachedManifestPath); } catch { }
                        }
                    }
                }
                catch { }
            }

            // Apply cached hot-patch loc overrides immediately on startup
            if (File.Exists(LocOverridePath))
                TryLoadLocOverrideFile(LocOverridePath, out _);

            StatusMessage = string.IsNullOrWhiteSpace(_config.repoSlug)
                ? Loc.Get("notice_repo_unconfigured")
                : Loc.Get("notice_up_to_date");

            OnStateChanged?.Invoke();
        }

        private HotUpdateConfig LoadBuiltInConfig()
        {
            string cfgPath = Path.Combine(Application.streamingAssetsPath, "hotupdate_config.json");
            try
            {
                if (!cfgPath.Contains("://") && File.Exists(cfgPath))
                {
                    var parsed = JsonUtility.FromJson<HotUpdateConfig>(File.ReadAllText(cfgPath, Encoding.UTF8));
                    if (parsed != null) return parsed;
                }
            }
            catch { }
            return new HotUpdateConfig();
        }

        private HotUpdateLocalState LoadLocalState()
        {
            try
            {
                if (File.Exists(StatePath))
                {
                    var st = JsonUtility.FromJson<HotUpdateLocalState>(File.ReadAllText(StatePath, Encoding.UTF8));
                    if (st != null) return st;
                }
            }
            catch { }
            return new HotUpdateLocalState { appliedContentVersion = _config.builtInContentVersion };
        }

        private void SaveLocalState()
        {
            try
            {
                Directory.CreateDirectory(RootDir);
                _localState.appliedContentVersion = AppliedContentVersion;
                WriteFileAtomic(StatePath, JsonUtility.ToJson(_localState, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[HotUpdateService] Failed saving local state: {ex.Message}");
            }
        }

        private void ApplyAnnouncement(string id, string title, string date, string body)
        {
            if (!string.IsNullOrEmpty(id)) CurrentAnnouncementId = id;
            if (!string.IsNullOrEmpty(title)) CurrentAnnouncementTitle = title;
            if (!string.IsNullOrEmpty(date)) CurrentAnnouncementDate = date;
            if (!string.IsNullOrEmpty(body)) CurrentAnnouncementBody = body;
        }

        public void MarkAnnouncementSeen()
        {
            if (!string.IsNullOrEmpty(CurrentAnnouncementId))
                SaveService.SetLastSeenAnnouncementId(CurrentAnnouncementId);
            OnStateChanged?.Invoke();
        }

        public void CheckForUpdates(bool silent = false)
        {
            if (IsBusy) return;
            if (_verifyMode || string.IsNullOrWhiteSpace(_config.repoSlug))
            {
                StatusMessage = Loc.Get("notice_repo_unconfigured");
                Progress = 0f;
                OnStateChanged?.Invoke();
                return;
            }
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(CheckUpdatesCoroutine(silent));
        }

        public void DownloadAndApplyHotPatch()
        {
            if (IsBusy || _remoteManifest == null || !HasHotPatchAvailable) return;
            if (!IsManifestTrusted(_remoteManifest)) return;
            if (!IsAllowedRemoteUrl(_remoteManifest.contentZipUrl)) return;
            if (!IsValidSha256Hex(_remoteManifest.contentSha256)) return;
            if (_activeRoutine != null) StopCoroutine(_activeRoutine);
            _activeRoutine = StartCoroutine(DownloadPatchCoroutine(_remoteManifest));
        }

        public void OpenClientUpgradeDownload()
        {
            if (_remoteManifest == null) return;
            string url = Application.platform == RuntimePlatform.Android
                ? _remoteManifest.androidDownloadUrl
                : _remoteManifest.windowsDownloadUrl;
            if (string.IsNullOrWhiteSpace(url))
                url = _remoteManifest.releasePageUrl;
            if (!string.IsNullOrWhiteSpace(url) && IsAllowedRemoteUrl(url))
            {
                if (IsAllowedMirrorPrefix(_workingMirrorPrefix) &&
                    url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase))
                {
                    string prefix = _workingMirrorPrefix.EndsWith("/") ? _workingMirrorPrefix : _workingMirrorPrefix + "/";
                    url = prefix + url;
                }
                Application.OpenURL(url);
            }
        }

        private IEnumerator CheckUpdatesCoroutine(bool silent)
        {
            IsBusy = true;
            Progress = 0.08f;
            if (!silent) StatusMessage = Loc.Get("notice_checking");
            OnStateChanged?.Invoke();

            string slug = _config.repoSlug.Trim().Trim('/');
            var candidates = new List<string>
            {
                $"https://github.com/{slug}/releases/latest/download/hotupdate.json",
                $"https://raw.githubusercontent.com/{slug}/master/LiveUpdate/hotupdate.json"
            };
            var fullUrls = ExpandWithMirrors(candidates);

            string json = null;
            foreach (var item in fullUrls)
            {
                using (var req = UnityWebRequest.Get(item.url))
                {
                    req.timeout = 8;
                    yield return req.SendWebRequest();
                    if (req.result == UnityWebRequest.Result.Success && !string.IsNullOrWhiteSpace(req.downloadHandler.text))
                    {
                        json = req.downloadHandler.text;
                        _workingMirrorPrefix = item.mirrorPrefix;
                        break;
                    }
                }
            }

            IsBusy = false;
            if (string.IsNullOrWhiteSpace(json))
            {
                Progress = 0f;
                if (!silent) StatusMessage = Loc.Get("notice_offline");
                _activeRoutine = null;
                OnStateChanged?.Invoke();
                yield break;
            }

            try
            {
                if (Encoding.UTF8.GetByteCount(json) > MaxManifestBytes)
                    throw new InvalidDataException("manifest too large");
                var manifest = JsonUtility.FromJson<HotUpdateManifest>(json);
                if (manifest != null && !IsManifestTrusted(manifest))
                {
                    // Mirror tampering / unsigned manifest: reject, keep old state.
                    Debug.LogWarning("[HotUpdateService] Rejected untrusted manifest (bad signature or URL).");
                    manifest = null;
                }
                if (manifest != null)
                {
                    _remoteManifest = manifest;
                    Directory.CreateDirectory(RootDir);
                    WriteFileAtomic(CachedManifestPath, json);
                    _localState.lastCheckedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    SaveLocalState();

                    // Manifest-supplied mirror prefixes are IGNORED: mirrors come
                    // only from the built-in config and the code whitelist.

                    if (!string.IsNullOrEmpty(manifest.announcementTitle))
                        ApplyAnnouncement(manifest.announcementId, manifest.announcementTitle, manifest.announcementDate, manifest.announcementBody);

                    EvaluateRemoteFlags(manifest);
                    Progress = 1f;
                    if (HasClientUpgradeAvailable)
                        StatusMessage = string.Format(Loc.Get("notice_client_avail"), LatestClientVersion, ClientVersion);
                    else if (HasHotPatchAvailable)
                        StatusMessage = string.Format(Loc.Get("notice_hotpatch_avail"), LatestContentVersion);
                    else
                        StatusMessage = Loc.Get("notice_up_to_date");
                }
                else
                {
                    Progress = 0f;
                    StatusMessage = Loc.Get("notice_offline");
                }
            }
            catch
            {
                Progress = 0f;
                StatusMessage = Loc.Get("notice_offline");
            }

            _activeRoutine = null;
            OnStateChanged?.Invoke();
        }

        private void EvaluateRemoteFlags(HotUpdateManifest m)
        {
            LatestClientVersion = string.IsNullOrWhiteSpace(m.clientVersion) ? ClientVersion : m.clientVersion;
            LatestContentVersion = Mathf.Max(AppliedContentVersion, m.contentVersion);
            HasClientUpgradeAvailable = CompareSemVer(LatestClientVersion, ClientVersion) > 0;
            HasHotPatchAvailable = !HasClientUpgradeAvailable
                                   && m.contentVersion > AppliedContentVersion
                                   && !string.IsNullOrWhiteSpace(m.contentZipUrl);
        }

        private IEnumerator DownloadPatchCoroutine(HotUpdateManifest manifest)
        {
            IsBusy = true;
            Progress = 0f;
            StatusMessage = string.Format(Loc.Get("notice_downloading"), 0);
            OnStateChanged?.Invoke();

            Directory.CreateDirectory(RootDir);
            string tmpZip = Path.Combine(RootDir, "hotupdate_tmp.zip");
            if (File.Exists(tmpZip)) File.Delete(tmpZip);

            var urls = ExpandWithMirrors(new List<string> { manifest.contentZipUrl });
            bool downloaded = false;

            foreach (var item in urls)
            {
                using (var req = UnityWebRequest.Get(item.url))
                {
                    req.timeout = 45;
                    req.downloadHandler = new DownloadHandlerFile(tmpZip) { removeFileOnAbort = true };
                    var op = req.SendWebRequest();
                    while (!op.isDone)
                    {
                        if (req.downloadedBytes > (ulong)MaxZipBytes)
                        {
                            req.Abort();
                            break;
                        }
                        Progress = Mathf.Clamp01(req.downloadProgress * 0.85f);
                        int pct = Mathf.RoundToInt(req.downloadProgress * 100f);
                        StatusMessage = string.Format(Loc.Get("notice_downloading"), pct);
                        OnStateChanged?.Invoke();
                        yield return null;
                    }
                    if (req.result == UnityWebRequest.Result.Success && File.Exists(tmpZip)
                        && new FileInfo(tmpZip).Length <= MaxZipBytes)
                    {
                        _workingMirrorPrefix = item.mirrorPrefix;
                        downloaded = true;
                        break;
                    }
                }
            }

            if (!downloaded)
            {
                IsBusy = false;
                Progress = 0f;
                StatusMessage = Loc.Get("notice_offline");
                _activeRoutine = null;
                OnStateChanged?.Invoke();
                yield break;
            }

            Progress = 0.90f;
            StatusMessage = Loc.Get("notice_verifying");
            OnStateChanged?.Invoke();
            yield return null;

            bool ok = TryApplyZipInternal(tmpZip, manifest.contentSha256, out int newVer, out string err);
            try { if (File.Exists(tmpZip)) File.Delete(tmpZip); } catch { }

            IsBusy = false;
            if (ok)
            {
                AppliedContentVersion = Mathf.Max(AppliedContentVersion, Mathf.Max(manifest.contentVersion, newVer));
                _localState.appliedSha256 = manifest.contentSha256 ?? "";
                SaveLocalState();
                HasHotPatchAvailable = false;
                Progress = 1f;
                StatusMessage = string.Format(Loc.Get("notice_applied"), AppliedContentVersion);
            }
            else
            {
                Progress = 0f;
                StatusMessage = err == "sha_mismatch" ? Loc.Get("notice_sha_fail") : Loc.Get("notice_offline");
                Debug.LogWarning($"[HotUpdateService] Patch apply failed: {err}");
            }

            _activeRoutine = null;
            OnStateChanged?.Invoke();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD || LUO2_TEST_BUILD
        public bool TryApplyLocalHotPatchZipForTest(string zipPath, string expectedSha256, out string err)
        {
            bool ok = TryApplyZipInternal(zipPath, expectedSha256, out int newVer, out err);
            if (ok)
            {
                AppliedContentVersion = Mathf.Max(AppliedContentVersion, newVer);
                OnStateChanged?.Invoke();
            }
            return ok;
        }

        public void ClearLocalHotPatchForTest()
        {
            Loc.ClearHotOverrides();
            AppliedContentVersion = _config.builtInContentVersion;
            try
            {
                if (Directory.Exists(PackDir)) Directory.Delete(PackDir, true);
            }
            catch { }
            OnStateChanged?.Invoke();
        }
#endif

        private bool TryApplyZipInternal(string zipPath, string expectedSha256, out int parsedContentVer, out string err)
        {
            parsedContentVer = AppliedContentVersion;
            err = "";
            if (!File.Exists(zipPath))
            {
                err = "missing_zip";
                return false;
            }

            if (!IsValidSha256Hex(expectedSha256))
            {
                err = "sha_missing";
                return false;
            }
            if (new FileInfo(zipPath).Length > MaxZipBytes)
            {
                err = "zip_too_large";
                return false;
            }
            string actualSha = ComputeSha256Hex(zipPath);
            if (!string.Equals(actualSha, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                err = "sha_mismatch";
                return false;
            }

            string stagingDir = Path.Combine(RootDir, "pack_staging");
            try
            {
                if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, true);
                Directory.CreateDirectory(stagingDir);
                string stagingFull = Path.GetFullPath(stagingDir);

                using (var archive = ZipFile.OpenRead(zipPath))
                {
                    if (archive.Entries.Count > MaxZipEntries)
                    {
                        err = "too_many_entries";
                        return false;
                    }
                    long totalUncompressed = 0;
                    foreach (var entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue;
                        // Content packs are data only: JSON, bounded size/ratio.
                        if (!entry.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                            || entry.Length > MaxEntryBytes
                            || (entry.CompressedLength > 0 && entry.Length / Math.Max(1, entry.CompressedLength) > 100))
                        {
                            err = "unsafe_zip_entry";
                            return false;
                        }
                        totalUncompressed += entry.Length;
                        if (totalUncompressed > MaxTotalUncompressedBytes)
                        {
                            err = "zip_too_large";
                            return false;
                        }
                        string destPath = Path.GetFullPath(Path.Combine(stagingFull, entry.FullName));
                        // Zip-Slip guard
                        if (!destPath.StartsWith(stagingFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(destPath, stagingFull, StringComparison.OrdinalIgnoreCase))
                        {
                            err = "unsafe_zip_entry";
                            return false;
                        }
                        Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                        entry.ExtractToFile(destPath, overwrite: true);
                    }
                }

                // Keep previous pack as rollback copy before swapping in.
                string backupDir = Path.Combine(RootDir, "pack_backup");
                if (Directory.Exists(backupDir)) Directory.Delete(backupDir, true);
                if (Directory.Exists(PackDir)) Directory.Move(PackDir, backupDir);
                Directory.Move(stagingDir, PackDir);

                if (File.Exists(LocOverridePath))
                {
                    if (!TryLoadLocOverrideFile(LocOverridePath, out int locVer))
                    {
                        // Roll back to the previous pack instead of leaving a bad one live.
                        try
                        {
                            Directory.Delete(PackDir, true);
                            if (Directory.Exists(backupDir)) Directory.Move(backupDir, PackDir);
                            string oldLoc = LocOverridePath;
                            if (File.Exists(oldLoc)) TryLoadLocOverrideFile(oldLoc, out _);
                            else Loc.ClearHotOverrides();
                        }
                        catch { }
                        err = "bad_loc_json";
                        return false;
                    }
                    parsedContentVer = Mathf.Max(parsedContentVer, locVer);
                }
                return true;
            }
            catch (Exception ex)
            {
                err = ex.Message;
                return false;
            }
        }

        private static bool TryLoadLocOverrideFile(string path, out int contentVersion)
        {
            contentVersion = 1;
            try
            {
                if (new FileInfo(path).Length > MaxEntryBytes) return false;
                var pack = JsonUtility.FromJson<LocOverridePack>(File.ReadAllText(path, Encoding.UTF8));
                if (pack == null) return false;
                if ((pack.zh != null && pack.zh.Length > MaxLocEntries)
                    || (pack.en != null && pack.en.Length > MaxLocEntries)) return false;
                contentVersion = Mathf.Max(1, pack.contentVersion);
                var zh = new Dictionary<string, string>();
                var en = new Dictionary<string, string>();
                if (pack.zh != null)
                    foreach (var e in pack.zh)
                        if (e != null && !string.IsNullOrEmpty(e.key) && e.key.Length <= 128 && (e.value ?? "").Length <= 4096) zh[e.key] = e.value ?? "";
                if (pack.en != null)
                    foreach (var e in pack.en)
                        if (e != null && !string.IsNullOrEmpty(e.key) && e.key.Length <= 128 && (e.value ?? "").Length <= 4096) en[e.key] = e.value ?? "";
                Loc.ApplyHotOverrides(zh, en);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private List<(string url, string mirrorPrefix)> ExpandWithMirrors(List<string> rawUrls)
        {
            var result = new List<(string url, string mirrorPrefix)>();
            // China GitHub mirrors FIRST so domestic players don't wait for GitHub timeouts!
            if (_config.mirrorPrefixes != null)
            {
                foreach (string prefix in _config.mirrorPrefixes)
                {
                    if (!IsAllowedMirrorPrefix(prefix)) continue;
                    string p = prefix.Trim();
                    if (!p.EndsWith("/")) p += "/";
                    foreach (string u in rawUrls)
                    {
                        if (IsAllowedRemoteUrl(u))
                        {
                            result.Add((p + u, p));
                        }
                    }
                }
            }
            // Direct GitHub fallback last
            foreach (string u in rawUrls)
                if (IsAllowedRemoteUrl(u))
                    result.Add((u, ""));
            return result;
        }

        // Canonical text covered by the manifest signature. Tools/sign-hotupdate.py
        // must produce byte-identical text.
        public static string CanonicalManifestText(HotUpdateManifest m)
        {
            return string.Join("\n", new[]
            {
                m.clientVersion ?? "",
                m.contentVersion.ToString(),
                m.contentZipUrl ?? "",
                (m.contentSha256 ?? "").Trim().ToLowerInvariant(),
                m.releasePageUrl ?? "",
                m.windowsDownloadUrl ?? "",
                m.androidDownloadUrl ?? "",
                m.announcementId ?? "",
                m.announcementTitle ?? "",
                m.announcementDate ?? "",
                m.announcementBody ?? ""
            });
        }

        private static bool IsManifestTrusted(HotUpdateManifest m)
        {
            if (m == null || string.IsNullOrWhiteSpace(m.signature)) return false;
            if (!IsAllowedRemoteUrl(m.contentZipUrl, allowEmpty: true)
                || !IsAllowedRemoteUrl(m.releasePageUrl, allowEmpty: true)
                || !IsAllowedRemoteUrl(m.windowsDownloadUrl, allowEmpty: true)
                || !IsAllowedRemoteUrl(m.androidDownloadUrl, allowEmpty: true))
                return false;
            if (!string.IsNullOrWhiteSpace(m.contentZipUrl) && !IsValidSha256Hex(m.contentSha256))
                return false;
            try
            {
                using (var rsa = RSA.Create())
                {
                    rsa.ImportParameters(new RSAParameters
                    {
                        Modulus = Convert.FromBase64String(PublicKeyModulusB64),
                        Exponent = Convert.FromBase64String(PublicKeyExponentB64)
                    });
                    byte[] data = Encoding.UTF8.GetBytes(CanonicalManifestText(m));
                    byte[] sig = Convert.FromBase64String(m.signature.Trim());
                    return rsa.VerifyData(data, sig, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool IsAllowedRemoteUrl(string url, bool allowEmpty = false)
        {
            if (string.IsNullOrWhiteSpace(url)) return allowEmpty;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttps) return false;
            bool hostOk = string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase)
                          || string.Equals(uri.Host, "raw.githubusercontent.com", StringComparison.OrdinalIgnoreCase);
            return hostOk && uri.AbsolutePath.StartsWith(AllowedRepoPath, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAllowedMirrorPrefix(string prefix)
        {
            if (string.IsNullOrWhiteSpace(prefix)) return false;
            if (!Uri.TryCreate(prefix.Trim(), UriKind.Absolute, out Uri uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttps) return false;
            foreach (string host in AllowedMirrorHosts)
                if (string.Equals(uri.Host, host, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static bool IsValidSha256Hex(string sha)
        {
            if (string.IsNullOrWhiteSpace(sha) || sha.Trim().Length != 64) return false;
            foreach (char c in sha.Trim())
                if (!Uri.IsHexDigit(c)) return false;
            return true;
        }

        private static void WriteFileAtomic(string path, string contents)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, contents, Encoding.UTF8);
            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, path + ".bak", true); return; }
                catch { }
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(tmp, path);
        }

        public static string ComputeSha256Hex(string filePath)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(filePath))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        private static int CompareSemVer(string a, string b)
        {
            int[] pa = ParseVer(a);
            int[] pb = ParseVer(b);
            for (int i = 0; i < 3; i++)
            {
                if (pa[i] != pb[i]) return pa[i].CompareTo(pb[i]);
            }
            return 0;
        }

        private static int[] ParseVer(string v)
        {
            var res = new[] { 0, 0, 0 };
            if (string.IsNullOrWhiteSpace(v)) return res;
            string clean = v.Trim().TrimStart('v', 'V');
            string[] parts = clean.Split('.');
            for (int i = 0; i < Mathf.Min(3, parts.Length); i++)
                int.TryParse(parts[i], out res[i]);
            return res;
        }
    }
}
