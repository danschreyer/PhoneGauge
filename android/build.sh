#!/bin/bash
# Baut A5Monitor.apk. Braucht: aapt, dalvik-exchange, zipalign, apksigner, libandroid-23-java, JDK.
set -euo pipefail
cd "$(dirname "$0")"
bash ui/join.sh
JAR=/usr/lib/android-sdk/platforms/android-23/android.jar
KEY=${A5_KEYSTORE:-signing.keystore}
rm -rf build && mkdir -p build/classes
[ -f "$KEY" ] || keytool -genkeypair -keystore "$KEY" -storepass a5monitor -alias a5 -keyalg RSA -keysize 2048 -validity 20000 -dname CN=A5Monitor
aapt package -f -m -J build -M AndroidManifest.xml -S res -A assets -I "$JAR" -F build/raw.apk
javac -nowarn -source 8 -target 8 -bootclasspath "$JAR" -d build/classes src/at/a5monitor/*.java
dalvik-exchange --dex --min-sdk-version=21 --output=build/classes.dex build/classes
(cd build && aapt add raw.apk classes.dex >/dev/null)
zipalign -f 4 build/raw.apk build/aligned.apk
apksigner sign --ks "$KEY" --ks-pass pass:a5monitor --min-sdk-version 21 --out build/A5Monitor.apk build/aligned.apk
apksigner verify --min-sdk-version 21 build/A5Monitor.apk
