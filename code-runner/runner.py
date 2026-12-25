"""Private controller. Only the disposable child container runs learner Python."""
from http.server import BaseHTTPRequestHandler, HTTPServer
import hmac,json,os,subprocess,uuid
KEY=os.environ['RUNNER_KEY']
IMAGE='python:3.12-alpine'
def run(code,value):
    name='academy-job-'+uuid.uuid4().hex
    command=['docker','run','--rm','-i','--name',name,'--pull=never','--network=none',
             '--read-only','--cap-drop=ALL','--security-opt=no-new-privileges',
             '--user=65534:65534','--pids-limit=12','--memory=128m','--memory-swap=128m',
             '--cpus=0.5','--ulimit','cpu=3:4','--ulimit','nofile=32:32','--log-driver=none']
    if os.getenv('SANDBOX_RUNTIME'):
        command+=['--runtime',os.environ['SANDBOX_RUNTIME']]
    # Limit the stream inside the container. No host directory, secrets or answer key.
    command+=[IMAGE,'sh','-c','set -o pipefail; timeout -s KILL 5 python -I -B - 2>&1 | head -c 8193']
    try:
        p=subprocess.run(command,input=('x = '+value+'\n'+code+'\n').encode(),capture_output=True,timeout=14)
        if p.returncode==125:
            raise RuntimeError('Docker failed to launch')
        text=p.stdout.decode('utf8','replace').strip()
        if len(p.stdout)>8192:
            return dict(ok=False,output='',error='Output exceeds 8 KB. Check your loop.')
        if p.returncode:
            return dict(ok=False,output='',error=text or 'Execution stopped. Check loops and memory usage.')
        return dict(ok=True,output=text,error='')
    except subprocess.TimeoutExpired:
        return dict(ok=False,output='',error='Time limit reached. Check the loop condition.')
    finally:
        subprocess.run(['docker','rm','-f',name],capture_output=True,timeout=8)

class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        if not hmac.compare_digest(self.headers.get('X-Runner-Key',''),KEY):
            return self.send_error(403)
        n=int(self.headers.get('Content-Length','0'))
        if not 0<n<=65536:
            return self.send_error(400)
        try:
            req=json.loads(self.rfile.read(n))
            assert 1<=len(req['inputs'])<=3
            result=json.dumps([run(req['code'],v) for v in req['inputs']]).encode()
        except Exception:
            return self.send_error(503)
        self.send_response(200)
        self.send_header('Content-Type','application/json')
        self.end_headers()
        self.wfile.write(result)
if __name__=='__main__':
    HTTPServer(('0.0.0.0',9000),Handler).serve_forever()
