import subprocess
import resource
import time
from validator.core.evidence import PROJECT, save, load, file_digest

BIN = PROJECT/'validation_demo/build/xrd'


def execute(parameters, folder, binary=None):
    binary = binary or BIN
    folder.mkdir(parents=True, exist_ok=False)
    save(folder/'input.json', parameters)
    start = time.perf_counter()
    with (folder/'stdout.log').open('wb') as stdout, (folder/'stderr.log').open('wb') as stderr:
        def no_core_dump():
            resource.setrlimit(resource.RLIMIT_CORE, (0, 0))
        proc = subprocess.run([str(binary), 'input.json', 'output.json'], cwd=folder,
                              stdout=stdout, stderr=stderr, timeout=30, preexec_fn=no_core_dump)
    output = load(folder/'output.json') if (folder/'output.json').is_file() else None
    record = dict(exitCode=proc.returncode, resultExists=output is not None,
                  output=output, durationSeconds=time.perf_counter()-start,
                  artifactDigest=file_digest(binary), evidence=str(folder))
    save(folder/'execution.json', {k:v for k,v in record.items() if k != 'output'})
    return record
