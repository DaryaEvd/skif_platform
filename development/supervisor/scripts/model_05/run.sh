#!/usr/bin/env bash
set -euo pipefail
ROOT=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/../.." && pwd)
RUNS_ROOT=${RUNS_ROOT:-"$ROOT/validation-results/model_05/runs"}
mkdir -p "$RUNS_ROOT"
RUNS_ROOT=$(cd "$RUNS_ROOT" && pwd)
docker run -d --name "${CONTAINER:-skif-model-05}" --label skif.model=model_05 \
  -p "127.0.0.1:${PORT:-8080}:8080" -e MODEL_SERVER_MODE=1 -e PORT=8080 -e RUNS_ROOT=/runs \
  --mount "type=bind,src=$RUNS_ROOT,dst=/runs" "${IMAGE:-skif-model-05:local}"
