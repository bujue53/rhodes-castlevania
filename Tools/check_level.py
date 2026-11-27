"""Check meaningful traversal constraints of the actual authored level data."""
from pathlib import Path
import json
root=Path(__file__).resolve().parents[1]
data=json.loads((root/'Assets/Resources/Data/level.json').read_text('utf-8'))
platforms=data['platforms'];lines=[]
def check(value,name):
    lines.append(('PASS ' if value else 'FAIL ')+name)
    if not value:raise AssertionError(name)
def spans(p,x):return p['x']-p['width']/2-.02<=x<=p['x']+p['width']/2+.02
def gap(a,b):return max(0,abs(a['x']-b['x'])-(a['width']+b['width'])/2)
try:
    check(len(platforms)==len({p['id'] for p in platforms}),'unique named surfaces')
    for i,l in enumerate(data['ladders']):
        lower=[p for p in platforms if spans(p,l['x']) and abs(p['y']-l['bottom'])<.03]
        upper=[p for p in platforms if spans(p,l['x']) and abs(p['y']-l['top'])<.03]
        check(bool(lower),f'ladder {i} starts on a real landing')
        check(any(p.get('drop') for p in upper),f'ladder {i} ends on a one-way landing')
        obstructed=[p for p in platforms if not p.get('drop') and spans(p,l['x']) and p['y']>l['bottom']+.05 and p['y']-p['depth']<l['top']-.05]
        check(not obstructed,f'ladder {i} shaft has no solid obstruction')
    for p in platforms:
        if not p.get('drop'):continue
        blocked=[q for q in platforms if not q.get('drop') and abs(q['y']-p['y'])<.03 and min(p['x']+p['width']/2,q['x']+q['width']/2)-max(p['x']-p['width']/2,q['x']-q['width']/2)>.02]
        check(not blocked,p['id']+' is not covered by a solid floor at the same height')
    # Conservative movement graph: the normal jump can rise ~3.2 units;
    # longer ascents are explicitly connected by the five tested ladders.
    graph={p['id']:set() for p in platforms}
    for a in platforms:
        for b in platforms:
            if a is b:continue
            rise=b['y']-a['y'];distance=gap(a,b)
            if -8<=rise<=3.25 and distance<=5.5:graph[a['id']].add(b['id'])
    for l in data['ladders']:
        ends=[[p for p in platforms if spans(p,l['x']) and abs(p['y']-l[key])<.03] for key in ['bottom','top']]
        for a in ends[0]:
            for b in ends[1]:graph[a['id']].add(b['id']);graph[b['id']].add(a['id'])
    reached={'foyer'};pending=['foyer']
    while pending:
        for target in graph[pending.pop()]-reached:reached.add(target);pending.append(target)
    for p in platforms:check(p['id'] in reached,p['id']+' has a route from the entrance')
    for cache in data['caches']:
        support=[p for p in platforms if spans(p,cache['x']) and abs(cache['y']-p['y']-.75)<.03]
        check(bool(support),cache['label']+' has a reachable supporting surface')
    check(next(p for p in platforms if p['id']=='maintenance_tunnel')['y']-next(p for p in platforms if p['id']=='maintenance_tunnel')['depth']>.85,'maintenance tunnel clears the crouched collider')
    lines.append('ALL PASSED: '+str(len(lines))+' layout checks. Runtime traversal tests provide the physics verification.')
finally:
    (root/'QA/level-checks.txt').write_text('\n'.join(lines),encoding='utf-8')
print(lines[-1])
