import json,pathlib
rows=json.loads((pathlib.Path(__file__).parents[1]/'backend/course.json').read_text(encoding='utf8'))
assert len(rows)==136 and len(set(t['unit'] for t in rows))==12
assert len(set((t['unit'],t['chapter']) for t in rows))==36
for i,t in enumerate(rows,1):
    assert t['id']==i and t['walk'] and t['concept'] and t['solution']
    assert len(t['tests'])==3 and len(t['quiz'])==7
    assert len(set(j['output'] for j in t['tests']))>1,(i,t['name'])
    for q in t['quiz']:
        assert q['answer'] and (not q['options'] or q['answer'] in q['options'])
print('136 lessons, 408 test cases, 952 question records')
