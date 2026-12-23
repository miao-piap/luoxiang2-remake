# 艾莉丝版 APK 打包修法（2026-12-22 实测跑通）

## 结论
正常 Gradle 打包能跑通，不用手动组包。2026-12-22 实测
`:launcher:assembleRelease` BUILD SUCCESSFUL（5m14s，122 tasks），
APK 206MB，包名 com.luoxiang.hegang2，versionName 0.03 / versionCode 3，
签名 v2 校验通过，图标为胖猫（梦琪形象）。

## 固定签名（2026-12-23）
以前每次导出都是 Gradle 临时 debug 签名，签名次次不同，手机不能覆盖安装。
固定密钥在**仓库外**（本机 `~/.local/share/luoxiang2-signing/ailisi-release.keystore`，
权限 600），alias `ailisi`，证书 SHA-256
`E8:77:A6:09:8C:4A:E0:6F:59:E5:08:23:3A:28:AC:2B:D3:74:A0:FD:44:7D:D0:4E:9E:D7:0C:87:54:63:CB:C0`。
keystore 文件和密码**绝不进仓库**：打包前设环境变量
`LUOXIANG2_KEYSTORE_PATH`（仓库外 keystore 路径）和 `LUOXIANG2_KEYSTORE_PASS`
（可选 `LUOXIANG2_KEY_ALIAS` / `LUOXIANG2_KEY_PASS`，默认 alias `ailisi`、
key 密码同 store 密码）。`Chapter1ProjectBuilder.BuildAndroidApk` 和
`Tools/build-apk-ailisi.sh` 都只从环境变量读，缺失直接报错停；注入
launcher/build.gradle 的 signingConfigs 也只写 `System.getenv(...)`，
不落明文。2026-12-23 已轮换签名（新证书指纹见上；旧包不能覆盖安装新包，
需先卸载一次）。git 历史已核查：keystore 文件和明文密码从未进入
任何提交（历史里只有路径和 ***REMOVED*** 占位），无需清历史/强推。
热更新清单签名私钥也在同一仓库外目录
（hotupdate-private.pem），用 Tools/sign-hotupdate.py 签名，
游戏内只内置公钥，未签名清单一律拒绝。
此后本分支的包可互相覆盖安装；第一个固定签名包仍需先卸载旧 debug 包一次。

## 根因（实测，非理论）
这台机器的网络层会拦截 Java 的双栈 socket：Java 默认
`new Socket("127.0.0.1", port)` 时本地地址变成全局 IPv6 地址，
连接被 reset / 提示 "Other TCP connections is turned off"。
Gradle daemon 连 127.0.0.1 因此失败，看起来像被代理劫持。

- 只加 `systemProp.http.nonProxyHosts=localhost|127.*|[::1]`：实测无效，
  daemon 仍连不上（问题不在代理绕过）。
- `org.gradle.jvmargs` 里加 `-Djava.net.preferIPv4Stack=true`：实测被
  Gradle 过滤掉，daemon JVM 参数里没有这一项。
- `systemProp.java.net.preferIPv4Stack=true`：实测无效（应用太晚，
  网络栈已初始化）。
- 有效修法：`JAVA_TOOL_OPTIONS="-Djava.net.preferIPv4Stack=true ..."`，
  client 和 daemon 两个 JVM 启动时都带上，回环立刻通。

## 另外两个坑
1. Java 直连 egress proxy（hatch-egress-proxy:3128）被 reset，
   curl/python 正常。解法：本地起一个 Python CONNECT 桥
   （~/workspace/tools/apkbuild/pyproxy.py，监听 127.0.0.1:18080，
   转发到 egress proxy 并带认证），Gradle 代理指向 127.0.0.1:18080。
2. egress proxy 是 TLS 中间人，Java 信任库不认它的 CA，
   下载依赖报 PKIX path building failed。解法：把
   /usr/local/share/ca-certificates/hatch-egress-ca.crt 导入一份
   cacerts 副本（~/workspace/tools/apkbuild/cacerts），
   JAVA_TOOL_OPTIONS 带 -Djavax.net.ssl.trustStore 指向它。
3. /tmp 只有 512M，Gradle 缓存放 /tmp 会爆。GRADLE_USER_HOME 放
   ~/workspace/tools/apkbuild/gradle-home，Gradle 本体也在
   ~/workspace/tools/apkbuild/gradle-9.3.1。

## 以后打包流程
1. Unity 跑 Chapter1ProjectBuilder.BuildAndroidApk（导出 Gradle 工程到
   Library/Bee/Android/Prj/IL2CPP/Gradle，Unity 自带那步 Gradle 会失败，
   不用管，导出产物是全的：assets、libil2cpp.so、libunity.so、图标 res）。
   Unity exec 前缀 `mount -t tmpfs -o size=2048M tmpfs /dev/shm && `，
   许可证失效跑 `unity license activate --personal --accept-eula`。
2. 跑 Tools/build-apk-ailisi.sh，它负责起代理桥、设环境、Gradle 打包、
   拷 APK 到 ~/workspace/your_files/luoxiang2-ailisi/luoxiang2-ailisi-test.apk。
