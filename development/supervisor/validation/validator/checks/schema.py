from pathlib import Path
from urllib.parse import urldefrag
from jsonschema import Draft202012Validator
from jsonschema.exceptions import SchemaError
from referencing import Registry, Resource
from referencing.jsonschema import DRAFT202012
from validator.core.evidence import ROOT, load


def registry():
    resources = []
    for path in (ROOT/'schemas').glob('*.json'):
        data = load(path)
        resources.append((data['$id'], Resource.from_contents(data, default_specification=DRAFT202012)))
    return Registry().with_resources(resources)


def schema(ref):
    # No network resolution or arbitrary file access from configuration.
    return registry().resolver().lookup(ref).contents


def validate(value, ref):
    errors = list(Draft202012Validator(schema(ref), registry=registry()).iter_errors(value))
    if errors:
        raise AssertionError('; '.join(f'{list(e.path)}: {e.message}' for e in errors[:8]))
    return 'JSON Schema Draft 2020-12: соответствует'


def verify_refs(ref):
    reg = registry()
    visited = set()
    def visit(value, resolver):
        if isinstance(value, dict):
            if '$ref' in value:
                target = value['$ref']
                resolved = resolver.lookup(target)
                if target not in visited:
                    visited.add(target)
                    visit(resolved.contents, resolved.resolver)
            for child in value.values():
                visit(child, resolver)
        elif isinstance(value, list):
            for child in value:
                visit(child, resolver)
    resolved = reg.resolver().lookup(ref)
    try:
        Draft202012Validator.check_schema(resolved.contents)
    except SchemaError as exc:
        raise AssertionError('Некорректная JSON Schema: '+exc.message) from exc
    visit(resolved.contents, resolved.resolver)
    return sorted(visited)
