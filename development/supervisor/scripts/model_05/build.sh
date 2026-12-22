#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
PROJECT="$ROOT/models/model_05"
VERSION=$(sed -n 's/^m_EditorVersion: //p' "$PROJECT/ProjectSettings/ProjectVersion.txt" | tr -d '\r')
UNITY=${UNITY_EDITOR:-${UNITY:-"$HOME/Unity/Hub/Editor/$VERSION/Editor/Unity"}}
[[ -x "$UNITY" ]] || { echo "Unity $VERSION not found; set UNITY_EDITOR" >&2; exit 1; }
LOGDIR="$ROOT/validation-results/model_05/build-$(date -u +%Y%m%dT%H%M%SZ)-$$"
mkdir -p "$LOGDIR" "$PROJECT/Builds"
"$UNITY" -version > "$LOGDIR/editor-version.txt" 2>&1
[[ $(cat "$LOGDIR/editor-version.txt") == "$VERSION" ]] || { echo "Editor version mismatch: see $LOGDIR" >&2; exit 1; }
ENGINE="$(dirname "$UNITY")/Data/PlaybackEngines/LinuxStandaloneSupport/Variations"
[[ -d "$ENGINE/linux64_server_nondevelopment_mono" ]] || { echo "Install Linux Dedicated Server Build Support for Unity $VERSION in Unity Hub" >&2; exit 1; }
# Always build in a new directory. Preserve previous output but invalidate its marker on failure.
if [[ -f "$PROJECT/Builds/ModelApi/model-api-build.json" ]]; then
  mv "$PROJECT/Builds/ModelApi/model-api-build.json" "$LOGDIR/previous-model-api-build.json"
fi
STAGING=$(mktemp -d "$PROJECT/Builds/ModelApi-staging-XXXXXX")
echo "Unity: $UNITY; build log: $LOGDIR/unity.log"
export UNITY_MODEL_BUILD_DIR="$STAGING"
set +e
timeout --signal=TERM --kill-after=30 "${BUILD_TIMEOUT_SECONDS:-1800}" "$UNITY" -batchmode -nographics -quit -projectPath "$PROJECT" -buildTarget Linux64 -executeMethod BuildModelApi.Linux -logFile "$LOGDIR/unity.log"
RC=$?
set -e
printf '%s\n' "$RC" > "$LOGDIR/exit-code.txt"
[[ $RC -eq 0 ]] || { echo "Unity failed ($RC); see $LOGDIR/unity.log" >&2; exit "$RC"; }
python3 "$ROOT/scripts/model_05/verify-build.py" "$STAGING" | tee "$LOGDIR/verification.json"
if [[ -d "$PROJECT/Builds/ModelApi" ]]; then mv "$PROJECT/Builds/ModelApi" "$PROJECT/Builds/ModelApi-previous-$(date +%s)-$$"; fi
mv "$STAGING" "$PROJECT/Builds/ModelApi"
echo "Dedicated Server ready: $PROJECT/Builds/ModelApi"
