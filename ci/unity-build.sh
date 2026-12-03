#!/usr/bin/env bash
# Runs inside the unityci/editor image: signs in with the Unity account (Personal licence), runs the build
# methods given as arguments (default: the QA APK) and returns the licence seat.
# Needs UNITY_EMAIL and UNITY_PASSWORD. PIPHOP_SCREENSHOTS=0 skips the screenshots.
set -uo pipefail

CLIENT=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
SDK=/opt/unity/Editor/Data/PlaybackEngines/AndroidPlayer/SDK
# "shots-only" as the first argument skips the builds and only photographs the screens.
shots_only=false
if [ "${1:-}" = "shots-only" ]; then shots_only=true; shift; set --; elif [ "$#" -eq 0 ]; then set -- AndroidQaApk; fi

echo "::group::Activate Unity licence"
activated=false
if [ -x "$CLIENT" ] && "$CLIENT" --activate-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" --include-personal; then
  activated=true
else
  echo "Licensing client activation did not succeed, trying the editor sign-in."
  if unity-editor -batchmode -nographics -quit -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -logFile -; then
    activated=true
  fi
fi
echo "::endgroup::"
if [ "$activated" != true ]; then
  echo "::error::Unity licence activation failed. Check UNITY_EMAIL and UNITY_PASSWORD."
  exit 2
fi

echo "::group::Android SDK platforms"
ls "$SDK/platforms" 2>/dev/null || echo "No platforms folder at $SDK"
if [ ! -d "$SDK/platforms/android-36" ]; then
  manager=$(ls "$SDK"/cmdline-tools/*/bin/sdkmanager 2>/dev/null | head -n 1)
  if [ -n "$manager" ]; then
    echo "Installing platforms;android-36 with $manager"
    [ "$shots_only" = true ] || yes | "$manager" --sdk_root="$SDK" "platforms;android-36" || echo "::warning::Android platform 36 was not installed; the build targets the newest platform in the image."
  else
    echo "::warning::sdkmanager not found; the build targets the newest platform in the image."
  fi
fi
echo "::endgroup::"

status=0
for method in "$@"; do
  echo "::group::Unity build ($method)"
  unity-editor -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android \
    -executeMethod "PipHop.EditorTools.PipHopBuild.$method" -logFile -
  status=$?
  echo "::endgroup::"
  if [ "$status" -ne 0 ]; then
    echo "::error::Unity build $method failed with exit code $status."
    break
  fi
done

if [ "$status" -eq 0 ] && [ "${PIPHOP_SCREENSHOTS:-1}" = 1 ]; then
  echo "::group::Screenshots of the game screens"
  # Needs a graphics device, so no -nographics; the tool exits the editor itself.
  timeout 600 unity-editor -batchmode -projectPath "$PWD" -buildTarget Android \
    -executeMethod PipHop.EditorTools.PipHopScreenshots.Capture -logFile - \
    || echo "::warning::Screenshots were not captured (exit $?). The build is not affected."
  echo "::endgroup::"
fi

echo "::group::Return Unity licence"
"$CLIENT" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" \
  || unity-editor -batchmode -nographics -quit -returnlicense -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -logFile - \
  || echo "Licence return failed; the seat frees itself later."
echo "::endgroup::"

# The container runs as root; let the runner read the outputs and cache the Library.
chmod -R a+rwX Builds Library Screenshots Assets Packages 2>/dev/null || true
exit $status
