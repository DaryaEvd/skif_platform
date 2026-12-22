"""One-shot integration bench: BeamModel port + relative Phi -> C++."""
from validate import run, load, save, digest, ROOT, BIN, now, decide, P,F,U
import math, json, time, uuid, argparse, urllib.request, html

def require(test,reason):
    if not test: raise ValueError(reason)

def beam(lower,upper,left,right):
    # BeamModel.SetSides and RecalculateDerivedValues, double precision
    l,u,a,b=[max(0,x)/1000 for x in (lower,upper,left,right)]
    return dict(lower=l,upper=u,left=a,right=b,width=a+b,height=l+u,
                centerOffsetX=(b-a)/2,centerOffsetZ=(u-l)/2)

def check_result(req,status,meta,raw):
    require(req['runId']==status['runId']==meta['runId'],'runId')
    require(status['status']=='SUCCEEDED' and status['resultAvailable'] is True,'status')
    require(meta['schema']=='unity-phi-result/v1' and meta['units']['angles']=='degree','units/schema')
    require(meta['sha256']==digest(raw) and meta['sizeBytes']==len(raw),'bytes')
    d=json.loads(raw)
    for k in ('angleDeg','speedDegPerSec','accumulatedRotationDeg','remainingAngleDeg','orientationErrorDeg','toleranceDeg'):
        require(type(d[k]) in (float,int) and math.isfinite(d[k]),k)
    require(all(d[k]==v for k,v in req['parameters'].items()),'parameters')
    a=d['accumulatedRotationDeg']
    require(a>0 and d['toleranceDeg']==0.01 and abs(a-d['angleDeg'])<=0.01 and
            abs(d['remainingAngleDeg']+a-d['angleDeg'])<1e-6 and 0<=d['orientationErrorDeg']<=0.01,'Phi')
    return a

def live(url,folder):
    def call(path,body=None):
        data=json.dumps(body).encode() if body else None
        r=urllib.request.Request(url.rstrip('/')+'/api/v1/'+path,data,{'Content-Type':'application/json'})
        with urllib.request.urlopen(r,timeout=5) as f:return f.read()
    ready=json.loads(call('readiness'))
    save(folder/'readiness.json',ready)
    require(ready['modelId']=='model_05' and ready['ready'] is True,'modelId / ready')
    rid=uuid.uuid4().hex
    req=dict(runId=rid,experimentId=folder.name,parameters=dict(angleDeg=45,speedDegPerSec=15))
    save(folder/'request.json',req)
    state=json.loads(call('runs',req))
    end=time.monotonic()+60
    path='runs/'+rid
    while True:
        save(folder/'status.json',state)
        require(state['runId']==rid and state['status'] in ['ACCEPTED','RUNNING','FINALIZING','SUCCEEDED'],'runId/status')
        if state['status']=='SUCCEEDED': break
        require(time.monotonic()<end,'timeout')
        time.sleep(.2)
        state=json.loads(call(path))
    meta=json.loads(call(path+'/result/metadata'))
    save(folder/'metadata.json',meta)
    raw=call(path+'/result')
    (folder/'result.json').write_bytes(raw)
    return check_result(req,state,meta,raw)

def link(axis,unit,calibration):
    if axis!='X' or unit!='rad':return F
    return P if calibration else U

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--url',help='http://127.0.0.1:8080')
    parser.add_argument('--diagnostic',action='store_true')
    args=parser.parse_args()
    require(BIN.exists(),'bash build.sh')
    folder=ROOT/'results'/uuid.uuid4().hex
    folder.mkdir(parents=True)
    print(folder)
    b=beam(1,1,2,2)
    save(folder/'beam.json',b)
    angle=live(args.url,folder) if args.url else 45.
    source='Unity HTTP' if args.url else 'Синтетический угол, без Unity'
    rep=dict(created=now(),source=source,phiDeg=angle,artifactDigest=digest(BIN.read_bytes()),
             profile='relative-X-demo-v1',beam=b,rows=[])
    for name,axis,unit,cal,shape in [
        ('X1','X','rad',True,'cube'),('X2','X','rad',True,'cube'),
        ('Z','Z','rad',True,'cube'),('D','X','deg',True,'cube'),
        ('U','X','rad',False,'cube'),('SX','X','rad',True,'sphere'),('SZ','Z','rad',True,'sphere')]:
        relation=link(axis,unit,cal)
        row=dict(id=name,shape=shape,axis=axis,unit=unit,edge=relation,decision=relation,diagnostic=relation==F and args.diagnostic)
        rep['rows'].append(row)
        if relation==U or (relation==F and not args.diagnostic):continue
        inp=load(ROOT/'input.json')
        src=inp['equipment']['source']
        src['horizontal_range']=[-1000*b['left'],1000*b['right']]
        src['vertical_range']=[-1000*b['lower'],1000*b['upper']]
        target=inp['equipment']['sample']
        if shape=='cube':
            target['geometry']['elements_tree']=dict(type='cube',halfsize=[1.6,0.75,0.1],center=[0,0,0],orientation=dict(precession=0,nutation=0,rotation=0))
        v=math.radians(angle) if unit=='rad' else angle
        target['orientation']=dict(precession=0,nutation=v if axis=='X' else 0,rotation=v if axis=='Z' else 0,convention='ZXZ')
        out=run(folder,name,inp)
        row.update(local=out['status'],total=out.get('total'),imageHash=out.get('imageHash'),decision=decide([relation,out['status']]))
    rows=rep['rows']
    rep['repeat']=P if rows[0].get('imageHash') and rows[0]['imageHash']==rows[1].get('imageHash') else F
    rep['nominal']=decide([rep['repeat'],rows[0]['decision'],rows[1]['decision']])
    save(folder/'chain.json',rep)
    lines=''
    for x in rows:
        print(x['id'],x.get('total'),x['decision'])
        vals=[x['id'],x['shape'],x['axis'],x['unit'],x.get('local','—'),x.get('total','—'),x['decision']]
        lines+='<tr>'+''.join('<td>'+html.escape(str(i))+'</td>' for i in vals)+'</tr>'
    (folder/'chain.html').write_text(f"""<!doctype html><meta charset=utf-8><title>СКИФ | Phi</title>
<style>body{{max-width:950px;margin:5% auto;padding:15px;font:17px/1.5 system-ui;color:#122844}}table{{border-collapse:collapse;width:100%}}td,th{{text-align:left;padding:9px;border-bottom:1px solid #cad7df}}th,p:first-child{{background:#e2f5f0}}small{{overflow-wrap:anywhere}}h1{{line-height:1.2}}</style>
<p>СКИФ &nbsp; / &nbsp; Станция 1–7 &nbsp; / &nbsp; relative-X-demo-v1</p>
<h1>Как выбор оси меняет результат расчёта</h1>
<p>{source} · Φ = {angle:.6f}° · щель 4 × 2 мм · 10 000 фотонов. Геометрия створок перенесена из BeamModel.cs в Python. Расчёт детектора выполняет C++.</p>
<table><tr><th>Опыт</th><th>Образец</th><th>Ось</th><th>Ед.</th><th>C++</th><th>Сумма</th><th>Связь и запуск</th></tr>{lines}</table>
<p>Повторяемость полного изображения X1 и X2 · {rep['repeat']}. Итог штатной пары · {rep['nominal']}.</p>
<p>В стенде начальные оси условно совмещены, знак положительный. В ZXZ вторая ось X. Z и SZ подменяют ось, D передаёт градусы как радианы. При FAIL расчёт разрешён только в диагностическом режиме. В U соответствие координат неизвестно, передача остановлена.</p>
<p>cube — прямоугольный параллелепипед, sphere — сфера. Сумма счётчиков служит наблюдением. Решение о связи определяется контрактом. Физическая точность и калибровка станции не проверены.</p>
<small>SHA-256 C++ · {rep['artifactDigest']}</small>""")
    print(folder/'chain.html')
    return int(rep['nominal']!=P or any(x.get('local')==F for x in rows))
if __name__=='__main__':raise SystemExit(main())
