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
                File.WriteAllText(StatePath, JsonUtility.ToJson(_localState, true), Encoding.UTF8);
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
            if (string.IsNullOrWhiteSpace(_remoteManifest.contentZipUrl)) return;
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
            if (!string.IsNullOrWhiteSpace(url))
            {
                if (!string.IsNullOrEmpty(_workingMirrorPrefix) &&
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
                var manifest = JsonUtility.FromJson<HotUpdateManifest>(json);
                if (manifest != null)
                {
                    _remoteManifest = manifest;
                    Directory.CreateDirectory(RootDir);
                    File.WriteAllText(CachedManifestPath, json, Encoding.UTF8);
                    _localState.lastCheckedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                    SaveLocalState();

                    if (manifest.mirrorPrefixes != null && manifest.mirrorPrefixes.Length > 0)
                        _config.mirrorPrefixes = manifest.mirrorPrefixes;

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
                        Progress = Mathf.Clamp01(req.downloadProgress * 0.85f);
                        int pct = Mathf.RoundToInt(req.downloadProgress * 100f);
                        StatusMessage = string.Format(Loc.Get("notice_downloading"), pct);
                        OnStateChanged?.Invoke();
                        yield return null;
                    }
                    if (req.result == UnityWebRequest.Result.Success && File.Exists(tmpZip))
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

        private bool TryApplyZipInternal(string zipPath, string expectedSha256, out int parsedContentVer, out string err)
        {
            parsedContentVer = AppliedContentVersion;
            err = "";
            if (!File.Exists(zipPath))
            {
                err = "missing_zip";
                return false;
            }

            string actualSha = ComputeSha256Hex(zipPath);
            if (!string.IsNullOrWhiteSpace(expectedSha256) &&
                !string.Equals(actualSha, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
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
                    foreach (var entry in archive.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name)) continue;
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

                if (Directory.Exists(PackDir)) Directory.Delete(PackDir, true);
                Directory.Move(stagingDir, PackDir);

                if (File.Exists(LocOverridePath))
                {
                    if (!TryLoadLocOverrideFile(LocOverridePath, out int locVer))
                    {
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
                var pack = JsonUtility.FromJson<LocOverridePack>(File.ReadAllText(path, Encoding.UTF8));
                if (pack == null) return false;
                contentVersion = Mathf.Max(1, pack.contentVersion);
                var zh = new Dictionary<string, string>();
                var en = new Dictionary<string, string>();
                if (pack.zh != null)
                    foreach (var e in pack.zh)
                        if (e != null && !string.IsNullOrEmpty(e.key)) zh[e.key] = e.value ?? "";
                if (pack.en != null)
                    foreach (var e in pack.en)
                        if (e != null && !string.IsNullOrEmpty(e.key)) en[e.key] = e.value ?? "";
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
                    if (string.IsNullOrWhiteSpace(prefix)) continue;
                    string p = prefix.Trim();
                    if (!p.EndsWith("/")) p += "/";
                    foreach (string u in rawUrls)
                    {
                        if (u.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase) ||
                            u.StartsWith("https://raw.githubusercontent.com/", StringComparison.OrdinalIgnoreCase))
                        {
                            result.Add((p + u, p));
                        }
                    }
                }
            }
            // Direct GitHub fallback last
            foreach (string u in rawUrls)
                result.Add((u, ""));
            return result;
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
