#!/usr/bin/env bash
set -euo pipefail
NAME=${CONTAINER:-skif-model-05}
LABEL=$(docker inspect -f '{{index .Config.Labels "skif.model"}}' "$NAME")
[[ "$LABEL" == model_05 ]] || { echo "Refusing to remove unrelated container $NAME" >&2; exit 1; }
docker stop --time 10 "$NAME"
docker rm "$NAME"
