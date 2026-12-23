# Handoff — Ailisi branch (test)

This branch (`test`, developed locally as `ailisi`) forks from `master` at
`5b84c90` (v0.03 + HANDOFF.md). Everything below is on top of that base.
Version stays **0.03 / versionCode 3** on purpose; do not bump without the
owner's say-so. The original engineering handoff is `HANDOFF.md` — its red
lines (save fields, enum values, character names/appearance, writing style)
still apply unless noted here.

## What changed, commit by commit

- `4e2ea81` — All VFX replaced (first pass, comic-ink style) + 78 character
  in-between frames added across 8 forms (240-frame uniqueness audit).
  Idle 1→2, run 6→8, jump 4→6, dodge 3→5, attack stages 2→3, hurt 3→4,
  skills up to 4–6 frames.
- `50bbab0` — Hand-painted brush-stroke VFX sample (light slash + impact).
  This is the style anchor the owner picked.
- `5301b18` — Cel-shaded sample (superseded by the owner's final choice;
  kept in history only).
- `65fcdb8` — Full hand-painted multi-frame VFX rollout: 16 sequences,
  89 frames (grow → peak hold → shatter/dissipate), 22 single textures +
  2 projectiles redrawn in the same style. Colors are baked per element,
  no runtime tinting. Code only plays/layers/times the frames.
- `743a3f1` — App icon: purple fat-cat (Mengqi-like) adaptive icon
  (background/foreground/monochrome) wired in
  `Chapter1ProjectBuilder.ConfigureAppIcon()`, plus the APK build fix
  (see Building below) and `Docs/AILISI-APK-BUILD.md` /
  `Tools/build-apk-ailisi.sh`.
- `052d3af` — Same icon wired into the Windows build entry
  (windows-mono module works on the Linux editor; no Windows build shipped).
- `526c4c5` — Gameplay/feel pass:
  - Xia Weisong reworked as support: slower normals (0.44–0.60s), lower
    damage (8/9/13 vs Luo's 28/34/52), normals release wind, 3rd hit is a
    small tornado, skill is a 2.4s gathering tornado (pull + 25% damage amp,
    low damage). Old fist-cone/whirlwind/vortex VFX removed.
  - Zhuo Jiabin attack frames fully replaced (windup → slash → recover,
    bigger arcs, hitstop/shake), skill shuriken redrawn hand-painted metal.
  - Luo Xiang skill is hold-to-charge (~1s): new charge frame, full charge
    = 118 damage (from 68), bigger radius, instant 2.6s stun on normal
    enemies (elites/boss immune). Tap = normal skill. Touch + keyboard.
  - Form renamed to 罗想·锤 (Luo Xiang · Hammer) in shop/team/form cards;
    story dialogue still says 罗想.
  - Jump removed (touch button, Space, double jump, tutorial text).
    Jump frames remain on disk, no longer called.
  - Mobile touch mode no longer shows the keyboard "F" pickup prompt.
- `3ad30cc` — Japanese voice acting installed: 71 clips in
  `Assets/_Game/Audio/Voice/` (32 story lines split from 4 long takes +
  39 battle lines). Builder auto-scans the folder by filename = loc key,
  so adding a line is drop-file-and-rebuild. Cutscene/dialogue playback,
  battle triggers (switch/skill/full-charge/low-HP once per fight/down/
  victory/heal), voice volume row restored in settings (5 rows).
  Plays in both language modes.
- `220e862` — SFX pack 1: 17 clips in `Assets/_Game/Audio/SfxEleven/`,
  loudness-normalized (combat ≈ -16 LUFS, UI quieter). Replaced hammer
  hit / Zhuo slash / Xia wind / switch / dodge / enemy down / UI confirm;
  new triggers for charge, full-charge release, sword hit, shuriken throw,
  UI click/open, dialogue advance, pickup, coin, footsteps.
  `SfxId` appended 10 ids at the tail; existing ids untouched.
- `a159e44` — Enemy SFX pack: 5 clips (guard baton swing, shield block,
  hammer-on-shield, shield break, enemy alert sting on first windup).
  `SfxId` appended GuardAttack / ShieldBlock / EnemyAlert.
- `0d58aa8` — Per-hero VFX fix after device playtest:
  - Root cause of "everyone has the same yellow/blue effect covering the
    hands": all heroes shared two slash textures (light=blue, heavy=
    orange-yellow) with the passed color force-whitened, hit bursts were
    hardcoded yellow, and effects were ~2× character height.
  - Now each hero has their own colors (Luo orange-red, Zhuo blue-white
    blade, Xia classic amber fist, Xia wind teal-green); hit burst is a
    new neutral white-hot 4-frame sequence tinted by attacker. Normal-
    attack effects roughly halved in size, shorter, anchored to
    weapon/hand; projectile spawn raised to hand height; shuriken aura
    shrunk.
  - Xia classic (at this commit) became pure fists, no wind; Zhuo's three
    kunai redrawn forged-steel with red cord wrap, same style as the
    skill shuriken. (Classic form removed entirely in the next commit.)
- `c5ba431` — Six fixes:
  - Zhuo skill recast: 3.0s recast window after first cast; cooldown
    starts only on recast or window timeout. Icon shows red pulse ring,
    dark-red mask drain and countdown number; touch button synced.
  - Xia classic form deleted; only Xia · Wind remains. Shop/team cards
    4→3, classic fist attacks and its skill removed; wind skill still
    shop-unlocked (preserves buy-wind → Zhuo joins story beat). Enum
    values untouched (`XiaClassic=2` placeholder); old saves with the
    classic slot auto-convert to wind form on load.
  - Swap-lock story line: shield-guard tutorial guides swap to Luo,
    then swapping locks (prompt shown) through gate → ambush → shop →
    Zhuo joins, and only unlocks after team formation completes.
    Touch button shows locked state; keyboard/touch/HUD portrait all
    blocked while locked.
  - Idle is single-frame original art + procedural sine breathing
    (float/scale) for all characters; the added 2nd idle frames are
    disabled (two-frame idle never reads as coherent). Remaining 66
    in-between frames defringed (white edge removed), verified on dark
    background.
  - Buff/debuff badges and damage/status popups no longer render on
    character bodies: badges moved to HP-bar ends, popups offset beside
    /above the target, smaller and faster. HP bars unchanged.
  - Story backlog (galgame-style): every cutscene/dialogue line is
    recorded (speaker + text); lines with ♪ replay their Japanese voice
    on tap. Entry points: dialogue UI backlog button + pause menu.
    Scrolling list opens at the latest line.

- `97f2482` — Preview 12 (supersedes the classic-form deletion above;
  story/copy text untouched, zero diff in `Loc.cs`):
  - Xia Weisong opens with fists: he has no magic crystal at the start,
    so the classic form is a temporary opening form only — fist normals
    and a fist-shockwave skill, no wind. It is **not selectable** and
    appears in no list (shop/team/formation); buying 夏威松·风 in the
    shop replaces the slot with the wind form and classic disappears.
    New hand-painted fist skill icon, distinct from the wind icon.
  - Xia · Wind **can be in the party** (owner correction after preview12):
    formation cards are 罗想·锤, 夏威松·风 (selectable once bought) and
    卓佳滨·忍者; classic is never listed. Xia is not auto-removed at
    formation. Selectability is defined in ONE place,
    `HeroPartyDirector.IsFormUnlocked` (classic never, wind after
    purchase, others normal); the earlier remove-Xia-at-formation patch
    logic was deleted, not layered over. Team-tutorial goal is Xia Wind
    + Zhuo deployed (matches the original tutorial copy).
    Save-compatible, enum values untouched: Xia's slot form follows the
    wind unlock via `SyncXiaFormWithUnlock`.
  - All 321 character frames (originals + in-betweens) defringed in
    full: white edges and white holes removed (alpha sharpening,
    iterative near-white edge deletion, decontamination, small interior
    holes ≤25px filled). Zhuo was worst (~27k edge pixels). Verified
    on dark-background contact sheets.
  - Combat VFX now render behind characters (sorting order 300→10),
    still anchored to weapon/hit points, so effects no longer cover
    bodies or hands.
  - Smoke verifier 44 PASS / 0 FAIL after this round.

## Deliberately missing (owner's choice, do not "fix")

- Voice lines not recorded: `dlg_gate_opened`, Wu Shurui's 3 boss lines,
  hurt grunts, 3rd-hit shouts, shop lines. Code skips missing clips silently.
- Enemy hurt sounds: owner finds them noisy; do not add.
- SFX not generated (owner judged them unnecessary): stun, heal, ambush,
  bell, transform, gate, tornado loop, god/boss entrances, victory,
  guard down/whistle/charge, Wu cast/teleport/summon/laugh/down.
  Those spots keep the previous sounds.
- APK signing is fixed since 2026-12-23: keystore OUTSIDE the repo
  (`~/.local/share/luoxiang2-signing/ailisi-release.keystore`, mode 600), alias `ailisi`,
  password only via env `LUOXIANG2_KEYSTORE_PASS` (path via `LUOXIANG2_KEYSTORE_PATH`)
  (store and key), wired in `Chapter1ProjectBuilder.BuildAndroidApk` and
  injected by `Tools/build-apk-ailisi.sh`. Cert SHA-256
  `8A:40:F4:C0:FF:45:32:30:78:09:DD:5B:34:E6:C4:0F:89:4F:BD:92:A9:4B:21:8C:B5:94:3A:D7:4A:F1:2C:22`.
  Builds from this branch overwrite-install over each other; the first
  fixed-signed build still needs one uninstall of the old debug-signed
  install. Installing over the master build requires uninstall first.

## Known issues / audit notes

- `?.` null-conditional usage is widespread (~801 occurrences project-wide
  at last count). Many are reasonable (optional audio/voice), but critical
  paths (characters/enemies/save/stage triggers/switch & skills) can fail
  silently. Planned governance stage 1: make critical paths log errors,
  keep justified skips with comments, add an audit script counting `?.`.
  Not started yet.
- Large core scripts (`HeroPartyDirector.cs` ~1800 lines,
  `Chapter1StageDirector.cs` ~1388 lines) with dormant branches from
  disabled mechanics. Splitting is planned stage 2; not started.
- Scene/prefabs/UI are rebuilt from code on every build
  (`Chapter1ProjectBuilder.cs`, `HoyoUiBuilder.cs`); Inspector edits are
  overwritten. Scene coordinates are hardcoded in the builder.
- `AutoSmokeVerifier` is the only automated test; parts of it teleport the
  hero instead of playing. A no-teleport simulated-input playthrough test
  is planned (governance stage 1) but not built yet. Current smoke result:
  audio/voice checks PASS; known FAIL is a headless-window left-edge check
  (`leftEdge=-23.98`), plus occasional timing flakes (dodge/shuriken bleed).
- Main line still ends after "追上吴书睿" (empty street, no chapter-1 boss
  fight wired) — inherited from master, unchanged here.
- Background is one street texture tiled 12×; seam softened, not seamless.
- Weak spots in new art: dust ring is thin, wind vortex slightly elliptical,
  boss rune circle rotation subtle; a few in-between frames are close to
  their neighbors (Xia wind-form run/palm-push).

## Building

- Unity **6000.7.1f1**. Scene/prefabs/UI regenerate from code each build.
- Linux dev build + smoke:
  `Unity -batchmode -nographics -quit -projectPath . -executeMethod Luo2.Editor.Chapter1ProjectBuilder.BuildLinuxDevPreview`
  then run the player with `-luo2-verify <outdir>` under Xvfb.
- Android APK: this machine's network layer breaks Java/Gradle in three
  ways; the working recipe is documented in `Docs/AILISI-APK-BUILD.md`.
  Short version: unset the `*_proxy` env vars for the Unity process and set
  `JAVA_TOOL_OPTIONS` with `-Djava.net.preferIPv4Stack=true`, the local
  CONNECT bridge proxy (127.0.0.1:18080) and the egress CA truststore,
  run `BuildAndroidApk` (its internal Gradle step fails; the exported
  Gradle project is complete), then run `Tools/build-apk-ailisi.sh`.
  Verified output: `com.luoxiang.hegang2`, 0.03/code 3, arm64, fat-cat
  icon, v2 signature from the fixed signing keystore (outside repo, env-configured).
- On this VM: prefix Unity execs with
  `mount -t tmpfs -o size=2048M tmpfs /dev/shm && ` and reactivate the
  Personal license after restarts (`unity license activate --personal
  --accept-eula`).

## Reports

Per-round preview reports/screenshots were kept outside the repo
(`your_files/luoxiang2-ailisi/preview*/REPORT.md` on the dev machine):
preview4 = final VFX, preview5 = gameplay pass, preview6-voice,
preview7-sfx, preview8-enemy-sfx, preview10-fix3 (per-hero VFX),
preview11-fix2 (recast/classic removal/swap lock/idle/backlog),
preview12-xia (opening fists/classic unselectable/Xia leaves party/
full defringe/VFX behind characters).
