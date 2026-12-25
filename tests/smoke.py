import sys,json,uuid,pathlib,urllib.request as web,urllib.error
base=(sys.argv[1] if len(sys.argv)>1 else 'http://localhost:8080')+'/api/'
token=''
def call(path,data=None,status=200):
 req=web.Request(base+path,None if data is None else json.dumps(data).encode(),{'Content-Type':'application/json','Authorization':'Bearer '+token})
 try:r=web.urlopen(req,timeout=80)
 except urllib.error.HTTPError as e:r=e
 raw=r.read()
 assert r.status==status,(path,r.status,raw[:250])
 return json.loads(raw) if raw and status==200 else {}
call('home',None,401)
account=dict(name='Mira',email=uuid.uuid4().hex+'@example.org',password=uuid.uuid4().hex)
token=call('register',account)['token']
assert len(call('home')['topics'])==136
call('topic/2',None,403)
call('topic/2/open',{},403)
call('topic/1/quiz',{},403)
call('topic/1/open',{})
call('topic/1/finish',{})
assert not call('topic/1/run?submit=true',dict(text='print(0)'))['passed']
call('topic/1/quiz',{},403)
assert call('topic/1/run?submit=true',dict(text='print(x * 2)'))['passed']
bank=json.loads((pathlib.Path(__file__).parents[1]/'backend/course.json').read_text(encoding='utf8'))[0]['quiz']
for n in (2,4,1):
 quiz=call('topic/1/quiz',{})
 answers=[next(q['answer'] for q in bank if q['prompt']==item['prompt']) for item in quiz['questions']]
 payload=dict(attempt=quiz['attempt'],values=answers[:n]+['wrong']*(5-n))
 assert call('topic/1/grade',payload)['score']==n*20
 call('topic/1/grade',payload,409)
 call('topic/2',None,403 if n==2 else 200)
call('logout',{})
call('home',None,401)
token=call('login',account)['token']
h=call('home')
assert h['topics'][0]['best']==80 and h['topics'][0]['latest']==20 and h['topics'][1]['stage']==1 and len(h['history'])==3
print('API smoke test passed')
