#!/bin/bash
# 艾莉丝版 APK 打包：对 Unity 已导出的 Gradle 工程跑 assembleRelease。
# 根因与修法见 Docs/AILISI-APK-BUILD.md。只本地，不推送。
set -e
PROJ="$(cd "$(dirname "$0")/.." && pwd)"
G="$PROJ/Library/Bee/Android/Prj/IL2CPP/Gradle"
AP="$HOME/workspace/tools/unity/editors/6000.7.1f1/Editor/Data/PlaybackEngines/AndroidPlayer"
TOOLS="$HOME/workspace/tools/apkbuild"
OUT="$HOME/workspace/your_files/luoxiang2-ailisi/luoxiang2-ailisi-test.apk"

if [ ! -d "$G/launcher" ]; then
  echo "Gradle 工程未导出，先在 Unity 跑 Chapter1ProjectBuilder.BuildAndroidApk" >&2
  exit 1
fi

# 本地 CONNECT 代理桥（Java 直连 egress proxy 被 reset，见文档）
if ! curl -s -x http://127.0.0.1:18080 -o /dev/null --max-time 5 https://dl.google.com/ ; then
  nohup python3 "$TOOLS/pyproxy.py" > /tmp/pyproxy.log 2>&1 &
  sleep 1
fi

# Gradle 代理指向本地桥（写在 GRADLE_USER_HOME，不污染工程）
mkdir -p "$TOOLS/gradle-home"
cat > "$TOOLS/gradle-home/gradle.properties" <<'EOF'
systemProp.http.proxyHost=127.0.0.1
systemProp.http.proxyPort=18080
systemProp.http.nonProxyHosts=localhost|127.*|[::1]
systemProp.https.proxyHost=127.0.0.1
systemProp.https.proxyPort=18080
systemProp.https.nonProxyHosts=localhost|127.*|[::1]
org.gradle.jvmargs=-Xmx4096M
EOF

export JAVA_HOME="$AP/OpenJDK"
export ANDROID_HOME="$AP/SDK"
export GRADLE_USER_HOME="$TOOLS/gradle-home"
# preferIPv4Stack 必须经 JAVA_TOOL_OPTIONS 才能进 daemon JVM；
# trustStore 带 egress proxy 的 CA。见 Docs/AILISI-APK-BUILD.md
export JAVA_TOOL_OPTIONS="-Djava.net.preferIPv4Stack=true -Djavax.net.ssl.trustStore=$TOOLS/cacerts -Djavax.net.ssl.trustStorePassword=changeit"

# 固定签名：注入 signingConfigs.ailisi 并让 release 用它，避免每次 debug 签名不同不能覆盖安装。
# 密钥在仓库外，路径/密码只从环境变量读，绝不写进仓库或 build.gradle（见 Docs/AILISI-APK-BUILD.md）。
: "${LUOXIANG2_KEYSTORE_PATH:?set LUOXIANG2_KEYSTORE_PATH to the keystore file outside the repo}"
: "${LUOXIANG2_KEYSTORE_PASS:?set LUOXIANG2_KEYSTORE_PASS}"
[ -f "$LUOXIANG2_KEYSTORE_PATH" ] || { echo "keystore not found: $LUOXIANG2_KEYSTORE_PATH" >&2; exit 1; }
export LUOXIANG2_KEY_ALIAS="${LUOXIANG2_KEY_ALIAS:-ailisi}"
export LUOXIANG2_KEY_PASS="${LUOXIANG2_KEY_PASS:-$LUOXIANG2_KEYSTORE_PASS}"
python3 - "$G/launcher/build.gradle" <<'PYEOF'
import sys, pathlib, re
p = pathlib.Path(sys.argv[1])
t = p.read_text()
# Unity export embeds literal keystore path/passwords in signingConfigs;
# rewrite every such line to read from the environment instead.
t = re.sub(r"storeFile file\('[^']*'\)", "storeFile file(System.getenv('LUOXIANG2_KEYSTORE_PATH'))", t)
t = re.sub(r"storePassword '[^']*'", "storePassword System.getenv('LUOXIANG2_KEYSTORE_PASS')", t)
t = re.sub(r"keyAlias '[^']*'", "keyAlias System.getenv('LUOXIANG2_KEY_ALIAS')", t)
t = re.sub(r"keyPassword '[^']*'", "keyPassword System.getenv('LUOXIANG2_KEY_PASS')", t)
if "signingConfigs {" not in t:
    cfg = """    signingConfigs {
        ailisi {
            storeFile file(System.getenv('LUOXIANG2_KEYSTORE_PATH'))
            storePassword System.getenv('LUOXIANG2_KEYSTORE_PASS')
            keyAlias System.getenv('LUOXIANG2_KEY_ALIAS')
            keyPassword System.getenv('LUOXIANG2_KEY_PASS')
        }
    }

"""
    t = t.replace("    buildTypes {", cfg + "    buildTypes {", 1)
    i = t.find("release {")
    j = t.find("signingConfig signingConfigs.debug", i)
    if j != -1:
        t = t[:j] + "signingConfig signingConfigs.ailisi" + t[j+len("signingConfig signingConfigs.debug"):]
p.write_text(t)
print("signing config env-based, literal credentials scrubbed")
PYEOF

cd "$G"
"$TOOLS/gradle-9.3.1/bin/gradle" :launcher:assembleRelease
mkdir -p "$(dirname "$OUT")"
cp "$G/launcher/build/outputs/apk/release/launcher-release.apk" "$OUT"
ls -lh "$OUT"
