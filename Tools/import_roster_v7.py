"""Add the three approved PRTS operators without reimporting existing resources.

Uses cached original game tables for the fixed E2/L90/P1/trust0/no-module/M3
baseline and saves the actual PRTS detail pages, model metadata and JP hashes.
Never downloads or changes a vendor runtime.
"""
import concurrent.futures
import hashlib
import html
import json
import pathlib
import re
import urllib.parse
import urllib.request

from import_prts import fetch, model
from import_voices import fetch as fetch_voice, WANTED, WIDGET

ROOT = pathlib.Path(__file__).resolve().parents[1]
RESEARCH = ROOT / 'Research'
ROSTER = [('char_017_huang', '煌', '近卫', '强攻手', '#ED9B63'),
          ('char_340_shwaz', '黑', '狙击', '重射手', '#9FA7C2'),
          ('char_2013_cerber', '刻俄柏', '术士', '中坚术师', '#E7C56E')]
NOTES = {
    'char_017_huang': [
        'PRTS E2/P1/no-module talents match the cached game tables: emergency trigger25%, heal50%, lock50% for6sec once; resistance after15sec.',
        'S2 auto recovery/auto activation,70SP,0initial,infinite; attack+100%,defense+35%; supplied extended range rather than a literal range+1.',
        'S3 maintained animation: first8seconds update ATK/DEF once per second then one physical cut to ALL forward ground enemies; at9seconds stats reach maximum then HP loss then 400% currentATK burst in front3x3; total skill clock10sec.',
        'S3 HP loss cannot kill (floor1). Raw blackboard hp_ratio=.25. Interpreting this as maxHP is inferred from PRTS floor1 note and corroborated by https://www.bilibili.com/opus/337602876354905305; PRTS operator page does not explicitly say current/max.',
        'S3 special cuts replace normal attack behavior; S1 attack-recovery during S3 is not explicitly specified on the PRTS page and must be documented as an adaptation rather than a verified original mechanic.',
        'Model Skill_1 family represents S2; Skill_2 family represents S3. No original locomotion animation exists.',
    ],
    'char_340_shwaz': [
        'PRTS E2/P1/no-module talent:20% chance,160% attack scale,20% defense reduction5sec. Second talent8% sniperATK requires another sniper on field; inactive in solo adaptation.',
        'M3 S1:3attackSP,220%ATK,talent chance80%. S2:30timeSP initial20 duration40 ATK+130% talent chance50%. S3:25timeSP initial12 duration25 ATK+180% talent chance100%,straight4tiles.',
        'S3 base_attack_time=.4 is additive +0.4seconds, so base interval1.6 becomes2.0seconds before ASPD.',
        'The detail page does not specify whether the triggering crit benefits from its own DEF debuff. Applying the debuff before that hit is an implementation inference, not an explicitly verified page statement.',
    ],
    'char_2013_cerber': [
        'PRTS E2/P1/no-module talent extra arts damage is40% of targetDEF, including during physical S3. Isolated talent ATK+8% ASPD+8 with no allied unit in surrounding4tiles.',
        'M3 S1:6timeSP,3charges,210%ATK,bind3sec,prioritize unblocked. Raw skill duration=-1 is a next-attack skill and is normalized to0 in catalog,not a permanent skill.',
        'M3 S2:40timeSP initial25 duration40; base_attack_time=.33 is multiplicative (PRTS explicitly *0.33),prioritize highestDEF.',
        'M3 S3:80timeSP initial55 duration60 ATK+210%; basic damage physical; prioritize lowestDEF; silence5sec. Silence does not remove ordinary arts/ranged basic attacks.',
    ],
}


def plain(text):
    return html.unescape(re.sub('<[^>]*>', '', text))


def main():
    chars = json.loads((RESEARCH / 'character_table.json').read_text(encoding='utf-8'))
    skill_table = json.loads((RESEARCH / 'skill_table.json').read_text(encoding='utf-8'))
    catalog_path = ROOT / 'Assets/Resources/Data/catalog.json'
    original_bytes = catalog_path.read_bytes()
    catalog = json.loads(original_bytes)
    original_four = catalog['operators'][:4]
    original_enemies = catalog['enemies']
    jobs, voice_jobs, operators, reports = [], [], [], []
    for key, name, job, branch, color in ROSTER:
        c = chars[key]
        assert c['name'] == name, (key, name, c['name'])
        page_url = 'https://m.prts.wiki/w/' + urllib.parse.quote(name)
        page_file = RESEARCH / f'{key}.html'
        page = fetch(page_url, page_file).decode('utf-8')
        meta_url = f'https://torappu.prts.wiki/assets/char_spine/{key}/meta.json'
        meta_path = RESEARCH / f'{key}_meta.json'
        meta = json.loads(fetch(meta_url, meta_path))
        front = meta['skin']['默认']['正面']['file']
        jobs.append((key, meta['prefix'], front))
        frame = c['phases'][2]['attributesKeyFrames'][-1]
        assert frame['level'] == 90
        stats = frame['data']
        talents = [next(t for t in reversed(talent['candidates'])
                        if t['requiredPotentialRank'] == 0) for talent in c['talents']]
        raw_skills = [skill_table[s['skillId']]['levels'][-1] for s in c['skills']]
        skills = []
        for source in raw_skills:
            sp = source['spData']
            skills.append(dict(name=source['name'], cost=sp['spCost'], initial=sp['initSp'],
                duration=max(0, source['duration']), rawDuration=source['duration'],
                attackRecovery=sp['spType'] == 'INCREASE_WHEN_ATTACK',
                automatic=source['skillType'] == 'AUTO', charges=sp['maxChargeTime'],
                description=plain(source['description']),
                values=[dict(key=b['key'], value=b['value']) for b in source['blackboard']]))
        operators.append(dict(id=key, name=name, job=job, branch=branch, color=color,
            hp=stats['maxHp'], attack=stats['atk'], defense=stats['def'],
            resistance=stats['magicResistance'], interval=stats['baseAttackTime'],
            talents=[dict(name=t['name'], description=plain(t['description']),
                          values=[dict(key=b['key'], value=b['value']) for b in t['blackboard']]) for t in talents],
            skills=skills, source=page_url))
        base = re.search(r'data-voice-base="([^"]+)"', page)[1]
        jp = next(x.split(':', 1)[1] for x in base.split(',') if x.startswith('日语:'))
        assert jp == f'voice/{key}', base
        for item in re.findall(r'<div class="voice-data-item"([^>]+)>', page):
            attrs = dict(re.findall(r'([\w-]+)="([^"]*)"', item))
            if attrs['data-place-type'] not in WANTED:
                continue
            filename = attrs['data-voice-filename'].replace('.wav', '.mp3')
            url = f'https://torappu.prts.wiki/assets/audio/{jp}/{filename.lower()}'
            entry = dict(operator=key, language='日语', event=attrs['data-place-type'],
                         title=html.unescape(attrs['data-title']), url=url, widget=WIDGET)
            voice_jobs.append((url, ROOT / 'Assets/Resources/Voices' / key / filename, entry))
        reports.append(dict(id=key, name=name, detailPage=page_url, modelMetadata=meta_url,
            modelPrefix=meta['prefix'], modelFile=front, phase=2, level=90,
            potential=1, trust=0, module=None, mastery=3,
            attributes=frame, talents=talents, skills=raw_skills, crossCheckNotes=NOTES[key]))
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        models = list(pool.map(lambda args: model(*args), jobs))
    with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool:
        voices = list(pool.map(fetch_voice, voice_jobs))
    # Preserve the original four objects and every enemy exactly, including existing fields.
    catalog['operators'] = original_four + operators
    assert catalog['operators'][:4] == original_four and catalog['enemies'] == original_enemies
    catalog_path.write_text(json.dumps(catalog, ensure_ascii=False, indent=2), encoding='utf-8')
    (RESEARCH / 'roster-v7-data.json').write_text(json.dumps(reports, ensure_ascii=False, indent=2), encoding='utf-8')
    (RESEARCH / 'voice-provenance-v7.json').write_text(json.dumps(voices, ensure_ascii=False, indent=2), encoding='utf-8')
    provenance_path = RESEARCH / 'provenance-v7.json'
    previous_hash = (json.loads(provenance_path.read_text(encoding='utf-8'))['previousCatalogSHA256']
                     if provenance_path.exists() else hashlib.sha256(original_bytes).hexdigest())
    provenance = dict(date='2026-11-27', baseline='E2 Lv90 / potential1 / trust0 / no module / M3',
        models=models, pages=[r['detailPage'] for r in reports],
        tableCrossCheck='https://github.com/Kengxxiao/ArknightsGameData',
        preservedOriginalFour=True, preservedOriginalEnemies=True,
        previousCatalogSHA256=previous_hash,
        sourceHashes={name: hashlib.sha256((RESEARCH / name).read_bytes()).hexdigest()
                      for name in ['character_table.json', 'skill_table.json']},
        files=[dict(file=f.relative_to(ROOT).as_posix(), bytes=f.stat().st_size,
                    sha256=hashlib.sha256(f.read_bytes()).hexdigest())
               for key, *_ in ROSTER for f in sorted((ROOT / 'Assets/Resources/Models' / key).iterdir())
               if f.is_file() and not f.name.endswith('.meta')])
    provenance_path.write_text(json.dumps(provenance, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f'Added {len(operators)} original PRTS models and {len(voices)} Japanese clips; kept existing four entries.')


if __name__ == '__main__':
    main()
