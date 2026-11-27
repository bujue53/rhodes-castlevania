"""Fetch the exact model files exposed by PRTS detail-page model viewers.

Run from the project root. Raw game tables are used only to cross-check facts.
Downloads are cached; no network is required by the finished game.
"""
import concurrent.futures, html, json, pathlib, re, urllib.request, zipfile

ROOT = pathlib.Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources'
RESEARCH = ROOT / 'Research'
def fetch(url, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists() or not path.stat().st_size:
        req = urllib.request.Request(url, headers={'User-Agent': 'Mozilla/5.0'})
        path.write_bytes(urllib.request.urlopen(req, timeout=60).read())
    return path.read_bytes()

def model(key, prefix, file):
    target = OUT / 'Models' / key
    atlas = fetch(prefix + file + '.atlas', target / 'model.atlas.txt').decode()
    fetch(prefix + file + '.skel', target / 'model.skel.bytes')
    pages = re.findall(r'(?:^|\n\n)([^\n]+\.png)\s*\n', atlas)
    if not pages: pages = [atlas.strip().splitlines()[0]]
    for page in pages:
        fetch(prefix + file.rsplit('/', 1)[0] + '/' + page if '/' in file else prefix + page, target / page)
    return dict(key=key, prefix=prefix, file=file, pages=pages)

def main():
    RESEARCH.mkdir(exist_ok=True)
    tables = {}
    for name, folder in [('character_table','excel'), ('skill_table','excel'), ('enemy_database','levels/enemydata')]:
        url=f'https://raw.githubusercontent.com/Kengxxiao/ArknightsGameData/master/zh_CN/gamedata/{folder}/{name}.json'
        tables[name]=json.loads(fetch(url, RESEARCH / (name+'.json')))
    chars=tables['character_table']; skills=tables['skill_table']
    operators=[]; jobs=[]; pages=[]
    for key, job, branch, color in [('char_172_svrash','近卫','领主','#92D5F0'),('char_103_angel','狙击','速射手','#EEA76D'),('char_180_amgoat','术士','中坚术师','#E78592'),('char_400_weedy','特种','推击手','#7BDFBF')]:
        c=chars[key]; name=c['name']
        pageurl='https://m.prts.wiki/w/'+urllib.parse.quote(name)
        fetch(pageurl, RESEARCH/(key+'.html'))
        meta=json.loads(fetch(f'https://torappu.prts.wiki/assets/char_spine/{key}/meta.json', RESEARCH/(key+'_meta.json')))
        f=meta['skin']['默认']['正面']['file']
        jobs.append((key,meta['prefix'],f))
        stats=c['phases'][2]['attributesKeyFrames'][-1]['data']
        ts=[next(t for t in reversed(talent['candidates']) if t['requiredPotentialRank']==0) for talent in c['talents']]
        ss=[]
        for x in c['skills']:
            s=skills[x['skillId']]['levels'][-1]; sp=s['spData']
            ss.append(dict(name=s['name'],cost=sp['spCost'],initial=sp['initSp'],duration=max(0,s['duration']),attackRecovery=sp['spType']=='INCREASE_WHEN_ATTACK',automatic=s['skillType']=='AUTO',charges=sp['maxChargeTime'],values=[dict(key=b['key'],value=b['value']) for b in s['blackboard']]))
        operators.append(dict(id=key,name=name,job=job,branch=branch,color=color,hp=stats['maxHp'],attack=stats['atk'],defense=stats['def'],resistance=stats['magicResistance'],interval=stats['baseAttackTime'],talents=[dict(name=t['name'],description=re.sub('<[^>]*>','',t['description'])) for t in ts],skills=ss,source=pageurl))
        pages.append(pageurl)
    enemies=[]
    db={e['Key']:e['Value'] for e in tables['enemy_database']['enemies']}
    for name in ['士兵','弩手','术师','重装防御者','伐木机','隐形弩手','重装防御组长']:
        url='https://m.prts.wiki/w/'+urllib.parse.quote(name)
        raw=fetch(url,RESEARCH/(name+'.html')).decode()
        # JSON is embedded in the model viewer's SPINEDATA element.
        match=re.search(r'id="SPINEDATA"[^>]*>(.*?)</span>',raw,re.S)
        if not match: raise RuntimeError('No model config for '+name)
        conf=json.loads(html.unescape(re.sub('<[^>]*>','',match.group(1))))
        entry=next(iter(next(iter(conf['skin'].values())).values()))
        f=entry['file']; key=f.split('/')[-1]
        jobs.append((key,conf['prefix'],f))
        data=db[key][0]['enemyData']; attrs=data['attributes']
        val=lambda k: attrs[k]['m_value']
        enemies.append(dict(id=key,name=name,hp=val('maxHp'),attack=val('atk'),defense=val('def'),resistance=val('magicResistance'),interval=val('baseAttackTime'),speed=val('moveSpeed'),weight=val('massLevel'),ranged=name in ['弩手','术师','隐形弩手'],arts=name=='术师',invisible=name=='隐形弩手',source=url))
        pages.append(url)
    # Weedy's talent uses the actual summon model and its own base attributes.
    token='token_10009_weedy_cannon'
    tokenmeta=json.loads(fetch(f'https://torappu.prts.wiki/assets/char_spine/{token}/meta.json',RESEARCH/(token+'_meta.json')))
    tokenfile=next(iter(next(iter(tokenmeta['skin'].values())).values()))['file']
    jobs.append((token,tokenmeta['prefix'],tokenfile))
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        assets=list(pool.map(lambda j:model(*j),jobs))
    (OUT/'Data').mkdir(parents=True,exist_ok=True)
    (OUT/'Data/catalog.json').write_text(json.dumps(dict(operators=operators,enemies=enemies),ensure_ascii=False,indent=2),encoding='utf-8')
    (RESEARCH/'provenance.json').write_text(json.dumps(dict(date='2026-10-23',baseline='E2 Lv90 / potential 1 / trust 0 / no module / skill M3',pages=pages,models=assets,tableCrossCheck='https://github.com/Kengxxiao/ArknightsGameData'),ensure_ascii=False,indent=2),encoding='utf-8')
    # The viewer uses Spine 3.8. The upstream license is preserved verbatim.
    zpath=RESEARCH/'spine.zip'
    fetch('https://codeload.github.com/EsotericSoftware/spine-runtimes/zip/refs/heads/3.8',zpath)
    with zipfile.ZipFile(zpath) as z:
        for n in z.namelist():
            marker='/spine-csharp/src/'
            if marker in n and n.endswith('.cs'):
                dest=ROOT/'Assets/ThirdParty/Spine'/n.split(marker)[1]
                dest.parent.mkdir(parents=True,exist_ok=True); dest.write_bytes(z.read(n))
        license_name=next(n for n in z.namelist() if n.endswith('/spine-csharp/LICENSE'))
        (ROOT/'Assets/ThirdParty/Spine/LICENSE.txt').write_bytes(z.read(license_name))
    print('Imported',len(operators),'operators,',len(enemies),'enemies and',len(assets),'Spine models.')

if __name__=='__main__': main()
