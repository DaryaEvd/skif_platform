from dataclasses import dataclass, asdict
from time import perf_counter
import subprocess

STATUSES = {'PASS', 'FAIL', 'UNKNOWN', 'NOT_APPLICABLE'}
# Only registered exclusions are accepted. Runtime checks may be excluded for static scope,
# but a separate mandatory UNKNOWN then prevents a full scenario admission.
EXCLUSIONS = {'static_scope': 'Контрольный расчёт не входит в статический анализ',
              'no_edges': 'У сценария отсутствуют связи'}


def aggregate(checks):
    mandatory = [c for c in checks if c.get('required', True)]
    if any(c['status'] == 'FAIL' for c in mandatory):
        return 'REJECTED'
    active = [c for c in mandatory if c['status'] != 'NOT_APPLICABLE']
    if not active or any(c['status'] != 'PASS' for c in active):
        return 'INSUFFICIENT_DATA'
    if any(c['status'] == 'NOT_APPLICABLE' and
           (c.get('exclusionRule') not in EXCLUSIONS or not c.get('notApplicableReason')) for c in mandatory):
        return 'INSUFFICIENT_DATA'
    return 'ADMITTED'


def check(check_id, status, explanation, actual=None, *, expected=None, obj=None,
          scope='configuration', required=True, evidence=None, category=None, seconds=0.0,
          exclusion=None):
    if status not in STATUSES:
        raise ValueError('Unknown check status')
    return dict(checkId=check_id, ruleVersion='1.0.0', object=obj, scope=scope,
                required=required, expectedCriterion=expected if expected is not None else explanation, actual=actual, status=status,
                explanation=explanation, evidence=evidence or [], durationSeconds=seconds,
                category=category or {'PASS':'verified','FAIL':'contract_violation',
                    'UNKNOWN':'missing_evidence','NOT_APPLICABLE':'excluded'}[status],
                exclusionRule=exclusion, notApplicableReason=EXCLUSIONS.get(exclusion))


class Checks:
    def __init__(self, obj, scope='configuration'):
        self.rows = []
        self.obj, self.scope = obj, scope
        self.last = perf_counter()

    def add(self, code, status, explanation, actual=None, **kwargs):
        kwargs.setdefault('seconds',perf_counter()-self.last)
        row = check(code, status, explanation, actual, obj=self.obj, scope=self.scope, **kwargs)
        self.last = perf_counter()
        self.rows.append(row)
        return row

    def test(self, code, fn, explanation, **kwargs):
        start = perf_counter()
        try:
            actual = fn()
            status = 'PASS'
            category = 'verified'
        except AssertionError as exc:
            actual, status, category = str(exc), 'FAIL', 'contract_violation'
        except (OSError, TimeoutError, subprocess.SubprocessError) as exc:
            actual, status, category = str(exc), 'UNKNOWN', 'infrastructure_error'
        except Exception as exc:
            actual, status, category = repr(exc), 'UNKNOWN', 'validator_error'
        return self.add(code, status, explanation, actual, category=category,
                        seconds=perf_counter()-start, **kwargs)


def require(condition, message):
    if not condition:
        raise AssertionError(message)
