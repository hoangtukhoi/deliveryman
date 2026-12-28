#!/bin/bash
# Build APK: bash tools/android/build.sh        -> build/AnhShipper-v<ver>.apk (điện thoại thật, arm64)
# Ổ C gần đầy nên mọi thứ tạm (gradle, bee, temp) để ở ổ F.
export TEMP='F:\Unity\_tmp\t' TMP='F:\Unity\_tmp\t' GRADLE_USER_HOME='F:\Unity\_tmp\gradle' BEE_CACHE_DIRECTORY='F:\Unity\_tmp\bee'
export ANDROID_USER_HOME='F:\Unity\_tmp\android' JAVA_TOOL_OPTIONS='-Djava.io.tmpdir=F:/Unity/_tmp/t'
# Unity chép cả biến môi trường vào log khi lỗi: bỏ các khoá bí mật ra trước
for v in $(env | grep -oiE "^[A-Z0-9_]*(KEY|TOKEN|SECRET|PASSWORD)[A-Z0-9_]*=" | tr -d =); do unset "$v"; done
mkdir -p /f/Unity/_tmp/t /f/Unity/_tmp/gradle /f/Unity/_tmp/android
F:/Unity/6000.7.0f1/Editor/Unity.exe -batchmode -quit -projectPath 'f:\game\unity\ShipperSaiGon' -buildTarget Android -executeMethod ${APK_METHOD:-BuildApk.BuildRealtime} -logFile f:/game/art/work/v13/apk.log
echo "exit $?"; grep -n "Build apk\|error CS\|FAILED\|What went wrong\|Exception:" f:/game/art/work/v13/apk.log | head -20; ls -la /f/game/build/*.apk
