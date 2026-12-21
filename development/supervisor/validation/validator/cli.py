import argparse
import json
from validator.core.evidence import ROOT, PROJECT, load
from validator.core.registry import Registry
from validator.core.general import validate_model
from validator.core.scenario import validate_scenario


def _main():
    parser=argparse.ArgumentParser(description='Двухуровневая валидация СКИФ')
    parser.add_argument('command',choices=['register','validate-model','validate-all','validate-scenario','experiments','demo'])
    parser.add_argument('--model',choices=['model_03_beam_python','model_05','model_06'])
    parser.add_argument('--profile',choices=['integration-demo','integration','scientific'],default='integration-demo')
    parser.add_argument('--scenario')
    parser.add_argument('--experiment')
    parser.add_argument('--static-only',action='store_true')
    parser.add_argument('--diagnostic',action='store_true')
    parser.add_argument('--no-reuse',action='store_true')
    args=parser.parse_args()
    if args.command=='register':
        if not args.model:parser.error('--model обязателен')
        print(Registry().register(args.model));return 0
    if args.command=='validate-model':
        if not args.model:parser.error('--model обязателен')
        result=validate_model(args.model,args.profile,reuse=not args.no_reuse)
    elif args.command=='validate-all':
        result={m:validate_model(m,args.profile,reuse=not args.no_reuse) for m in ['model_03_beam_python','model_05','model_06']}
        print(json.dumps({m:dict(decision=r['decision'],folder=r['folder'],reused=r['reused']) for m,r in result.items()},indent=2));return 0 if all(r['decision']=='ADMITTED' for r in result.values()) else 1
    elif args.command=='validate-scenario':
        if not args.scenario:parser.error('--scenario обязателен')
        result=validate_scenario(args.scenario,static_only=args.static_only,diagnostic=args.diagnostic)
    elif args.command in ('experiments','demo'):
        from validator.experiments import experiments
        result=experiments(args.experiment,reuse=not args.no_reuse)
    print(json.dumps({k:result[k] for k in ['decision','folder','validationId'] if k in result},ensure_ascii=False,indent=2))
    return 0 if result['decision']=='ADMITTED' else 1


def main():
    try:
        return _main()
    except Exception as exc:
        from validator.core.evidence import new_run,save
        from validator.core.decision import check
        from validator.reporting.report import render
        import subprocess
        category='infrastructure_error' if isinstance(exc,(OSError,subprocess.SubprocessError)) else 'validator_error'
        folder=new_run('interrupted')
        result=dict(validationId=folder.name,decision='INSUFFICIENT_DATA',checks=[check('execution','UNKNOWN','Проверка не завершена: '+repr(exc),category=category)],folder=str(folder))
        save(folder/'configuration.json',dict(error=repr(exc)))
        render(folder,result)
        print(json.dumps(result,ensure_ascii=False,indent=2))
        return 1
