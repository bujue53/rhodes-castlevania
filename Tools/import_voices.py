"""Cache Japanese combat voices from the PRTS detail page VoiceTable metadata.

The widget converts the legacy CN_*.wav filenames to MP3 irrespective of language;
the voice/ directory, rather than voice_cn/, selects Japanese.
"""
import concurrent.futures, hashlib, html, json, pathlib, re, urllib.request
ROOT=pathlib.Path(__file__).resolve().parents[1]
WIDGET='https://static.prts.wiki/widgets/production/VoiceTable.DHViKfEq.js'
IDS=['char_172_svrash','char_103_angel','char_180_amgoat','char_400_weedy']
WANTED={'BATTLE_START','BATTLE_PLACE','BATTLE_SKILL_1','BATTLE_SKILL_2','BATTLE_SKILL_3','BATTLE_SKILL_4','THREE_STAR','LOSE'}
def fetch(item):
    url,path,entry=item;path.parent.mkdir(parents=True,exist_ok=True)
    if not path.exists():
        path.write_bytes(urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'Mozilla/5.0'}),timeout=60).read())
    assert path.stat().st_size>1000, (url,'empty audio')
    entry.update(file=path.relative_to(ROOT).as_posix(),sha256=hashlib.sha256(path.read_bytes()).hexdigest(),bytes=path.stat().st_size)
    return entry
def main():
    jobs=[]
    for op in IDS:
        page=(ROOT/'Research'/f'{op}.html').read_text(encoding='utf-8')
        base=re.search(r'data-voice-base="([^"]+)"',page)[1]
        jp=next(x.split(':',1)[1] for x in base.split(',') if x.startswith('日语:'))
        assert jp==f'voice/{op}',base
        items=re.findall(r'<div class="voice-data-item"([^>]+)>',page)
        for item in items:
            attrs=dict(re.findall(r'([\w-]+)="([^"]*)"',item));kind=attrs['data-place-type']
            if kind not in WANTED:continue
            filename=attrs['data-voice-filename'].replace('.wav','.mp3')
            url=f'https://torappu.prts.wiki/assets/audio/{jp}/{filename.lower()}'
            entry=dict(operator=op,language='日语',event=kind,title=html.unescape(attrs['data-title']),url=url,widget=WIDGET)
            jobs.append((url,ROOT/'Assets/Resources/Voices'/op/filename,entry))
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool: entries=list(pool.map(fetch,jobs))
    (ROOT/'Research/voice-provenance.json').write_text(json.dumps(entries,ensure_ascii=False,indent=2),encoding='utf-8')
    print(f'Cached {len(entries)} Japanese combat clips; source metadata and hashes saved.')
if __name__=='__main__':main()
