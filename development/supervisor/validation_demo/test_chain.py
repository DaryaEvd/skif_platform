import unittest, tempfile, threading, json
from pathlib import Path
from http.server import BaseHTTPRequestHandler,HTTPServer
import chain

class Stub(BaseHTTPRequestHandler):
    def log_message(self,*args):pass
    def reply(self,obj):
        buf=json.dumps(obj).encode()
        self.send_response(200)
        self.send_header('Content-Length',str(len(buf)))
        self.end_headers()
        self.wfile.write(buf)
    def do_POST(self):
        self.server.req=json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        self.reply(dict(runId=self.server.req['runId'],status='ACCEPTED'))
    def do_GET(self):
        if self.path.endswith('/readiness'):
            return self.reply(dict(ready=True,modelId='model_05'))
        rid=self.server.req['runId']
        out=dict(angleDeg=45,speedDegPerSec=15,accumulatedRotationDeg=44.995,remainingAngleDeg=.005,toleranceDeg=.01,orientationErrorDeg=.005)
        buf=json.dumps(out).encode()
        if self.path.endswith('/metadata'):
            return self.reply(dict(runId=rid,schema='unity-phi-result/v1',units=dict(angles='degree'),sha256=chain.digest(buf),sizeBytes=len(buf)))
        if self.path.endswith('/result'):return self.reply(out)
        self.reply(dict(runId=rid,status='SUCCEEDED',resultAvailable=True))

class TestChain(unittest.TestCase):
    def test_api(self):
        with HTTPServer(('127.0.0.1',0),Stub) as srv,tempfile.TemporaryDirectory() as tmp:
            t=threading.Thread(target=srv.serve_forever,daemon=True)
            t.start()
            try:
                p=Path(tmp)
                self.assertEqual(chain.live('http://127.0.0.1:'+str(srv.server_port),p),44.995)
                req,state,meta=[chain.load(p/(n+'.json')) for n in ('request','status','metadata')]
                raw=(p/'result.json').read_bytes()
                for bad in [dict(meta,runId='old'),dict(meta,sha256='wrong')]:
                    with self.assertRaises(ValueError):chain.check_result(req,state,bad,raw)
            finally:srv.shutdown();t.join()
    def test_mapping(self):
        self.assertEqual(chain.link('Z','rad',True),'FAIL')
        self.assertEqual(chain.link('X','deg',True),'FAIL')
        self.assertEqual(chain.link('X','rad',False),'UNKNOWN')
        self.assertAlmostEqual(chain.beam(1,1,1,3)['centerOffsetX'],.001)
