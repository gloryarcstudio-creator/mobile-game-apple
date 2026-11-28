#!/usr/bin/env bash
# Runs inside the unityci/editor image: signs in with the Unity account (Personal licence),
# builds the QA APK and returns the licence seat. Needs UNITY_EMAIL and UNITY_PASSWORD.
set -uo pipefail

CLIENT=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
METHOD="${1:-PipHop.EditorTools.PipHopBuild.AndroidQaApk}"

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

echo "::group::Unity build ($METHOD)"
unity-editor -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod "$METHOD" -logFile -
status=$?
echo "::endgroup::"

if [ "$status" -eq 0 ] && [ "${PIPHOP_SCREENSHOTS:-1}" = 1 ]; then
  echo "::group::Screenshots of the game screens"
  # Needs a graphics device, so no -nographics; the tool exits the editor itself.
  timeout 600 unity-editor -batchmode -projectPath "$PWD" -buildTarget Android \
    -executeMethod PipHop.EditorTools.PipHopScreenshots.Capture -logFile - \
    || echo "::warning::Screenshots were not captured (exit $?). The APK build is not affected."
  echo "::endgroup::"
fi

echo "::group::Return Unity licence"
"$CLIENT" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" \
  || unity-editor -batchmode -nographics -quit -returnlicense -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" -logFile - \
  || echo "Licence return failed; the seat frees itself later."
echo "::endgroup::"

# The container runs as root; let the runner read the outputs and cache the Library.
chmod -R a+rwX Builds Library Screenshots 2>/dev/null || true
exit $status
