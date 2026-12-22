#!/usr/bin/env python3
"""Create a bounded audit archive using an explicit source/evidence allowlist."""
import argparse
import pathlib
import zipfile

parser=argparse.ArgumentParser()
parser.add_argument('report',type=pathlib.Path)
parser.add_argument('destination',type=pathlib.Path)
args=parser.parse_args()
root=pathlib.Path(__file__).resolve().parent.parent
report=args.report.resolve()
if report.parent!=root/'validation-results' or not (report/'report.json').is_file():
    parser.error('Укажите завершённый каталог демонстрации в validation-results')
excluded={'.venv','__pycache__','.pytest_cache','build','registry','.git','.aws','.codex','.agents'}
files=set()
def collect(base,patterns=('*',)):
    for p in base.rglob('*'):
        if p.is_file() and not p.is_symlink() and not any(x in excluded or x.endswith('.egg-info') for x in p.relative_to(base).parts) and any(p.match(pattern) for pattern in patterns):
            if p.name in ('.env','core') or p.suffix in ('.pyc','.o','.so','.dll','.exe'):continue
            files.add(p)
collect(root/'validation')
collect(report)
collect(root/'scripts/model_05')
collect(root/'validation_demo',('*.py','*.sh','*.md','input.json','scenarios.json'))
# Avoid legacy result directories: only its source/control files are necessary.
files={p for p in files if not (root/'validation_demo/results') in p.parents}
collect(root/'models/model_06/src',('*.cpp','*.h','*.json'))
collect(root/'models/model_06/include',('*.hpp','*.h'))
collect(root/'models/model_05/Assets',('*.cs',))
files.add(root/'models/model_03/monochromatic-beam-slit-block/Assets/Scripts/model/BeamModel.cs')
files.update((root/'docs').glob('validation*.md'))
files.add(root/'docs/model_05_validation.md')
if (root/'docs/practice/otchet_end.pdf').exists():files.add(root/'docs/practice/otchet_end.pdf')
for manifest in (root/'validation/build').glob('*/build-manifest.json'):files.add(manifest)
# x mode never overwrites an earlier audit archive.
with zipfile.ZipFile(args.destination,'x',compression=zipfile.ZIP_DEFLATED) as archive:
    for p in sorted(files):archive.write(p,str(p.relative_to(root)))
print(f'{args.destination}: {len(files)} файлов, {args.destination.stat().st_size} байт')
