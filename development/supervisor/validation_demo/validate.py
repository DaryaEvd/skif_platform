"""Локальная демонстрация. Python 3.10+, стандартная библиотека."""
from pathlib import Path
from datetime import datetime, timezone
from html import escape
import json, hashlib, subprocess, platform, time, uuid, sys, os

ROOT = Path(__file__).resolve().parent
BIN = ROOT/'build/xrd'
P,F,U = 'PASS','FAIL','UNKNOWN'
def digest(data):
    return hashlib.sha256(data).hexdigest()
def load(path):
    return json.loads(path.read_text())
def save(path,obj):
    path.write_text(json.dumps(obj,ensure_ascii=False,indent=2,allow_nan=False))
def now():
    return datetime.now(timezone.utc).isoformat()
def decide(states):
    if F in states: return F
    if not states or any(s not in (P,'NA_JUSTIFIED') for s in states) or P not in states: return U
    return P
def valid_image(a):
    if not isinstance(a,dict) or (a.get('width'),a.get('height'),a.get('max_val'))!=(981,1043,1048575):return False
    r,c,v = (a.get(k) for k in ('rows','cols','vals'))
    return (all(isinstance(x,list) for x in (r,c,v)) and len(r)==len(c)==len(v)
        and len(set(zip(r,c)))==len(v)
        and all(type(x)==int and 0<=x<1043 for x in r)
        and all(type(x)==int and 0<=x<981 for x in c)
        and all(type(x)==int and 0<x<=1048575 for x in v))
def slit(positions,unit):
    left,right=positions
    if not left<right: raise ValueError('Нарушен порядок створок')
    return {'range':[left,right],'unit':unit,'width':right-left}
def edge(msg,factor):
    if msg['unit'] is None:return U
    return P if {'m':1000,'mm':1}.get(msg['unit'])==factor else F

def run(folder,name,inp):
    wd=folder/name
    wd.mkdir()
    save(wd/'input.json',inp)
    rec={'runId':str(uuid.uuid4()),'recordedAt':now(),'id':name,'checks':{},'inputHash':digest((wd/'input.json').read_bytes())}
    start=time.monotonic()
    try:
        with (wd/'stderr.log').open('wb') as err:
            proc=subprocess.run([BIN,'input.json','output.json'],cwd=wd,stdout=subprocess.DEVNULL,stderr=err,timeout=15)
        rec['exit']=proc.returncode
        rec['checks']['exit_zero']=proc.returncode==0
        out=wd/'output.json'
        rec['checks']['fresh_file']=out.is_file()
        if out.is_file():
            rec['outputHash']=digest(out.read_bytes())
            d=load(out)
            rec['checks']['no_error']='error' not in d
            rec['error']=d.get('error')
            rec['checks']['echo']=all(d.get(k)==inp[k] for k in ('equipment','random_seed','exposure_time')) and d.get('threads_number')==inp['threads_num']
            a=d.get('image_CSR')
            rec['checks']['pixel_arrays']=valid_image(a)
            rec['timestamp']=d.get('timestamp')
            if rec['checks']['pixel_arrays']:
                rec.update(total=sum(a['vals']),pixels=len(a['vals']),imageHash=digest(json.dumps(a,sort_keys=True).encode()))
    except (ValueError,TypeError,AttributeError,subprocess.TimeoutExpired) as exc:
        rec['error']=str(exc)
        rec['checks']['readable_in_time']=False
    rec['seconds']=round(time.monotonic()-start,5)
    rec['status']=P if all(rec['checks'].values()) else F
    save(wd/'run.json',rec)
    return rec

def main():
    if not BIN.exists():sys.exit('Сначала выполните bash build.sh')
    folder=ROOT/'results'/uuid.uuid4().hex
    folder.mkdir(parents=True)
    cfg=load(ROOT/'scenarios.json')
    base=load(ROOT/'input.json')
    save(folder/'scenarios.json',cfg)
    save(folder/'base.json',base)
    report=dict(validationId=folder.name,recordedAt=now(),profile=cfg['profile'],modelId=cfg['modelId'],
        artifactDigest=digest(BIN.read_bytes()),configurationHash=digest(json.dumps([cfg,base],sort_keys=True).encode()),
        validatorHash=digest(Path(__file__).read_bytes()),environment=platform.platform(),python=sys.version,ruleVersion='1.0',runs=[],cases=[])
    def execute(name,inp):
        r=run(folder,name,inp)
        report['runs'].append(r)
        print(name,r['status'],r.get('total'),r.get('error') or '')
        return r
    a,b=[execute(n,base) for n in ('A1','A2')]
    repeat=(P if a['imageHash']==b['imageHash'] else F) if a['status']==b['status']==P else U
    general=decide([a['status'],b['status'],repeat])
    report.update(repeatability=repeat,generalDemo=general)
    bad=load(ROOT/'input.json')
    bad['equipment']['source']['energy']['std']=0
    neg=execute('N1',bad)
    changed=dict(base,random_seed=84)
    execute('D1',changed)
    schema=load(ROOT/'model_06/src/performer/input_schema.json')
    props=schema['properties']
    report['excludedInputFields']=sorted(set(base)-set(props)) if schema.get('additionalProperties') is False else []
    report['originalInputContract']=F if report['excludedInputFields'] else U
    for case in cfg['cases']:
        msg=slit(cfg['bladePositions'],case['unit'])
        s=edge(msg,case['factor'])
        row={**case,'slit':msg,'edge':s}
        states=[general,s]
        if general==P and (s==P or (s==F and '--diagnostic' in sys.argv)):
            inp=load(ROOT/'input.json')
            bounds=[x*case['factor'] for x in msg['range']]
            inp['equipment']['source']['horizontal_range']=bounds
            row['sent']=bounds
            # Explicit experimental bypass only for a failing link.
            row['diagnosticOnly']=s==F
            result=execute(case['id'],inp)
            row['total']=result.get('total')
            row['local']=result['status']
            states.append(result['status'])
            if s==P and bounds==base['equipment']['source']['horizontal_range']:
                row['reference']=P if result.get('imageHash')==a.get('imageHash') else F
                states.append(row['reference'])
        row['decision']=decide(states)
        report['cases'].append(row)
    ok=(general==P and neg['status']==F and 'invalid std' in str(neg.get('error'))
        and all(x['expected']==x['decision'] for x in report['cases']))
    report['demoTestsPassed']=ok
    save(folder/'report.json',report)
    render(folder,report)
    print('Проверка демонстрации:',ok,folder/'report.html')
    return 0 if ok else 1

def render(folder,r):
    def e(v):return escape(str(v)) if v is not None else '—'
    def badge(s):
        return f'<b class="{s}">'+{P:'Пройдена',F:'Не пройдена',U:'Недостаточно данных',None:'—'}[s]+'</b>'
    note='S2 выполняется принудительно для измерения последствий ошибки.' if any(x.get('diagnosticOnly') for x in r['cases']) else 'S2 заблокирован до запуска C++.'
    rows=''.join(f"""<tr><td>{e(x['id'])} · {e(x['label'])}</td><td>{e(x.get('sent'))}</td><td>{badge(x.get('local'))}</td><td>{e(x.get('total'))}</td><td>{badge(x['edge'])}</td><td>{badge(x['decision'])}</td></tr>""" for x in r['cases'])
    runs=''.join(f"""<tr><td>{e(x['id'])}</td><td>{e(x.get('exit'))}</td><td>{e(x.get('error'))}</td><td>{e(x.get('pixels'))}</td><td>{e(x.get('total'))}</td><td>{e(x.get('timestamp'))}</td><td>{badge(x['status'])}</td></tr>""" for x in r['runs'])
    html=f"""<!doctype html><html lang="ru"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>СКИФ · Протокол проверки</title>
<style>body{{margin:4% auto;max-width:1070px;padding:0 3%;font:16px/1.5 system-ui;color:#142d46}}h1{{line-height:1.15}}h2{{margin:1.6em 0 .4em}}header{{border-top:5px solid #08786d;padding-top:1em;font-weight:700;color:#08786d}}table{{border-collapse:collapse;width:100%;font-size:14px}}td,th{{text-align:left;padding:10px;border-bottom:1px solid #d5e0e6}}th{{background:#eaf1f6}}.PASS{{color:#006950}}.FAIL{{color:#ab3028}}.UNKNOWN{{color:#905600}}aside{{padding:14px;background:#edf7f5}}footer{{font-size:12px;overflow-wrap:anywhere;border-top:1px solid #bbb;padding-top:1em}}div{{overflow:auto}}@media print{{body{{font-size:12px}}td,th{{font-size:11px;padding:5px}}}}</style>
<header>СКИФ &nbsp; / &nbsp; СТАНЦИЯ 1–7 &nbsp; / &nbsp; MODEL_06</header>
<h1>Проверка передачи положения щелей в модель дифрактометра</h1>
<p>Python имитирует две створки. C++ рассчитывает отклик детектора Pilatus3R1M. Профиль integration-demo-v1, один поток, 10 000 фотонов на штатный запуск. Входные данные синтетические.</p>
<h2>1 &nbsp; Проверка сценария</h2><div><table><tr><th>Сценарий</th><th>Вход C++, мм</th><th>Проверка C++</th><th>Сумма</th><th>Связь</th><th>Итог</th></tr>{rows}</table></div>
<p>{note} В обычном режиме отказ по связи блокирует расчёт. В S3 неизвестна единица источника, поэтому передача остановлена.</p>
<h2>2 &nbsp; Проверка вычислений</h2>
<aside>Повторяемость A1 и A2 &nbsp; {badge(r['repeatability'])} · Сравнивается полное содержимое image_CSR без времени исполнения.</aside>
<div><table><tr><th>Запуск</th><th>Код</th><th>Ошибка JSON</th><th>Пиксели ≠ 0</th><th>Сумма</th><th>timestamp</th><th>Проверка</th></tr>{runs}</table></div>
<p>A1 и A2 — одинаковый вход, seed 42. N1 — нулевое стандартное отклонение энергии. D1 — seed 84 при прежней экспозиции. Зависимость времени от seed требует предметной проверки.</p>
<h2>3 &nbsp; Границы решения</h2>
<p>Проверка разрешённых полей исходной входной схемы &nbsp; {badge(r['originalInputContract'])}. Поля вне перечня &nbsp; <code>{e(r['excludedInputFields'])}</code>. Результат S1 относится только к демонстрационному контракту CLI. Нет допуска по исходной схеме и подтверждения физической точности.</p>
<footer>Проверка {r['validationId']} · {r['recordedAt']}<br>SHA-256 программы &nbsp; {r['artifactDigest']}<br>SHA-256 конфигурации &nbsp; {r['configurationHash']}</footer></html>"""
    (folder/'report.html').write_text(html)
if __name__=='__main__':sys.exit(main())
