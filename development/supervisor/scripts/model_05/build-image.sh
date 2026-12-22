#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
python3 "$ROOT/scripts/model_05/verify-build.py"
# A minimal context avoids sending old Unity builds, caches and unrelated models.
CONTEXT=$(mktemp -d "$ROOT/models/model_05/Builds/docker-context-XXXXXX")
mkdir -p "$CONTEXT/models/model_05/Builds"
cp -a "$ROOT/models/model_05/Builds/ModelApi" "$CONTEXT/models/model_05/Builds/"
cp "$ROOT/models/model_05/Dockerfile.api" "$CONTEXT/Dockerfile"
docker build -t "${IMAGE:-skif-model-05:local}" "$CONTEXT"
