import hashlib
import json
import platform
import sys
import uuid
from datetime import datetime, timezone
from pathlib import Path
from importlib.metadata import version

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT.parent
METHOD = 'two-level-1.0.0'


def canonical(value):
    return json.dumps(value, sort_keys=True, ensure_ascii=False, allow_nan=False, separators=(',', ':')).encode()


def digest(value):
    return hashlib.sha256(value if isinstance(value, bytes) else canonical(value)).hexdigest()


def file_digest(path):
    with Path(path).open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def load(path):
    return json.loads(Path(path).read_text())


def save(path, value):
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2, allow_nan=False) + '\n')


def now():
    return datetime.now(timezone.utc).isoformat()


def environment():
    return dict(python=sys.version, platform=platform.platform(), machine=platform.machine(),
                dependencies={x: version(x) for x in ('jsonschema', 'referencing', 'rpds-py')})


def new_run(label):
    path = PROJECT / 'validation-results' / (datetime.now(timezone.utc).strftime('%Y%m%dT%H%M%SZ') + '-' + label + '-' + uuid.uuid4().hex[:8])
    path.mkdir(parents=True, exist_ok=False)
    save(path / 'environment.json', environment())
    return path


def tree_manifest(path, patterns=('*',)):
    path = Path(path)
    return {str(p.relative_to(path)): file_digest(p) for p in sorted(path.rglob('*'))
            if p.is_file() and '__pycache__' not in p.parts and any(p.match(q) for q in patterns)}
