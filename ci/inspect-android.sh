#!/usr/bin/env bash
# Prints what a built APK or AAB really contains: application id, version, target API and whether the
# billing, ads and consent libraries were packed. Run on the GitHub runner after the Unity build.
set -uo pipefail
file="$1"
echo "== $file ($(du -h "$file" | cut -f1))"
work=$(mktemp -d)
unzip -q -o "$file" -d "$work"
tools=$(ls -d "${ANDROID_HOME:-/usr/local/lib/android/sdk}"/build-tools/* 2>/dev/null | sort -V | tail -n 1)
case "$file" in
  *.apk)
    if [ -x "$tools/aapt2" ]; then
      "$tools/aapt2" dump badging "$file" | grep -E "^(package|sdkVersion|targetSdkVersion|uses-permission|native-code)" || true
    fi
    ;;
  *.aab)
    manifest="$work/base/manifest/AndroidManifest.xml"
    # The bundle keeps the manifest as a protobuf; the readable strings are enough for a glance.
    [ -f "$manifest" ] && strings "$manifest" | grep -E "^(com\.protekgames|[0-9]+\.[0-9]+\.[0-9]+|ca-app-pub)" | sort -u | head -n 10
    ;;
esac
missing=0
check() {
  if grep -rqa --include='*.dex' "$2" "$work"; then echo "ok       $1"; else echo "MISSING  $1"; missing=1; fi
}
check "Google Mobile Ads SDK" "Lcom/google/android/gms/ads/MobileAds;"
check "UMP consent SDK" "Lcom/google/android/ump/ConsentInformation;"
check "Google Play Billing" "Lcom/android/billingclient/api/BillingClient;"
check "Unity Ads mediation adapter" "Lcom/google/ads/mediation/unity/UnityMediationAdapter;"
rm -rf "$work"
if [ "${2:-}" = "--require-sdks" ] && [ "$missing" -ne 0 ]; then
  echo "::error::$file lacks an SDK that the store build needs."
  exit 1
fi
