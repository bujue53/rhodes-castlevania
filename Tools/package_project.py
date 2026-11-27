"""Package the reviewable Unity project without editor caches or research dumps."""
from pathlib import Path
import hashlib, json, zipfile, shutil
root=Path(__file__).resolve().parents[1]
dest=root/'Deliverables';dest.mkdir(exist_ok=True)
files=[]
for directory in ['Assets','Packages','ProjectSettings']:
    files.extend(p for p in (root/directory).rglob('*') if p.is_file())
files.extend(p for p in (root/'Tools').iterdir() if p.is_file())
files += [root/'README.md', root/'DESIGN-V2.md', root/'DESIGN-V3.md', root/'DESIGN-V4.md', root/'DESIGN-V5.md', root/'DESIGN-V5.1.md', root/'DESIGN-V6.md', root/'DESIGN-V7.md', root/'docs/PLAYING.md', root/'docs/releases/v0.7.0.md', root/'Research/roster-v7-data.json', root/'Research/model-animations-v7.json', root/'Research/provenance-v7.json', root/'Research/voice-provenance-v7.json', root/'Research/Bilibili/地图与操作研究.md', root/'.gitignore', root/'Research/provenance.json',root/'Research/voice-provenance.json',root/'Research/art-provenance-v4.json']
files += [root/'QA'/name for name in ['offline-results.txt','compile-results.txt','unity-status.txt','models-operators.png','models-enemies.png']]
for name in ['runtime-result.txt','runtime-checks.txt','level-checks.txt','01-selection.png','02-combat.png','03-codex.png','04-route-map.png','05-reservoir.png','06-belfry.png']:
    if (root/'QA'/name).exists():files.append(root/'QA'/name)
files += [root/'QA/generation-results.txt',root/'QA/generated-seed-314159.json']
files.extend((root/'QA').glob('generated-room-*.json'))
for pattern in ['07-*.png','08-*.png','09-*.png','10-*.png','11-*.png','13-*.png','14-*.png','15-*.png','16-*.png','17-*.png','18-*.png','19-*.png','20-*.png','21-*.png','22-*.png','23-*.png','24-*.png','25-*.png','26-*.png']:files.extend((root/'QA').glob(pattern))
if (root/'QA/traversal-result.txt').exists():files.append(root/'QA/traversal-result.txt')
if (root/'QA/art-metrics.txt').exists():files.append(root/'QA/art-metrics.txt')
files.extend((root/"docs/superpowers").rglob("*.md"))
files=sorted(set(files))
runtime_ok=(root/'QA/runtime-result.txt').exists() and (root/'QA/runtime-result.txt').read_text('utf-8').startswith('PASS:')
windows_ok=(root/'Builds/Windows/RhodesCastlevania.exe').exists()
if windows_ok:
    build_time=max(p.stat().st_mtime for p in (root/'Builds/Windows/RhodesCastlevania_Data').rglob('*') if p.is_file())
    if any(p.stat().st_mtime > build_time for p in (root/'Assets').rglob('*') if p.is_file()):
        raise RuntimeError('Source assets changed after the player build. Rebuild and verify before packaging.')
    runtime_ok=runtime_ok and (root/'QA/runtime-result.txt').stat().st_mtime >= build_time
    if not runtime_ok:raise RuntimeError('Run the current Windows build acceptance before packaging; a previous build result is not sufficient.')
manifest=dict(files=[dict(path=p.relative_to(root).as_posix(),bytes=p.stat().st_size,sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for p in files],runtimeVerified=runtime_ok,windowsExecutableBuilt=windows_ok)
(dest/'source-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
output=dest/'终末回廊_Unity原型工程.zip'
with zipfile.ZipFile(output,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as archive:
    for p in files:archive.write(p,'RhodesCastlevania/'+p.relative_to(root).as_posix())
    archive.write(dest/'source-manifest.json','RhodesCastlevania/source-manifest.json')
with zipfile.ZipFile(output) as archive:
    assert archive.testzip() is None
    assert len([n for n in archive.namelist() if n.endswith('.skel.bytes')])==15
    assert len([n for n in archive.namelist() if '/Voices/' in n and n.endswith('.mp3')])==63
print(f'Packaged {len(files)} files, {output.stat().st_size / 1048576:.2f} MiB, 15 original Spine models. ZIP integrity verified.')
if windows_ok and runtime_ok:
    player=root/'Builds/Windows'
    (player/'SpineRuntime-LICENSE.txt').write_bytes((root/'Assets/ThirdParty/Spine/LICENSE.txt').read_bytes())
    (player/'README-试玩.txt').write_text('终末回廊 0.7 / 工业行动\n\n完整解压后双击 RhodesCastlevania.exe。请保留同目录下全部文件。无需安装 Unity；游戏运行不联网。\n\n本版新增煌、黑、刻俄柏，总计七名可玩干员；鼠标翻页或1—7直接选择。地图改为原创工业设施：钢制模块、检修栈道、机柜、管线、医疗终端和闸门，三个区域为维护舱、能源管线与装卸控制。保留八类随机房型、上下中路、攀墙翻沿和封闭地基。\n煌为电锯群攻与持续切割，黑为重弩破甲与直线狙击，刻俄柏为武器投掷、束缚和物法切换；技能细节与横版适配可按Tab查看。\n重甲的盾牌没有正面免伤；双方朝向均按防御计算，未破防时显示攻击与防御数值。\n\n1—7 选角，Enter 开始；A/D 移动，W/S 攀梯，贴墙+W 攀墙并自动翻沿；空格跳跃/二段跳（长按更高）或蹬墙；空中 S+空格 下砸，Shift 闪避，Ctrl 蹲下，Ctrl+S 平台下落。\n梯上松开上下停留，只按左右脱离，空格跳离，Shift 闪避脱离。\nJ/鼠标左键攻击，Q/E 手动技能，R 血瓶，F 温蒂蓄水炮，M 路线图，Tab 图鉴，Esc 暂停。\n\n每局为三个区域重新选择立体房间，随机敌人种类和站位。主路守卫控制封锁，支路补给和敌人自由取舍。\n清除前两区主路后走近封锁门，按 1/2/3 或点击获得一项本局刻印，随后开门。击败终区守卫，抵达最右端出口通关。\n刻印可叠加；死亡、重开后清空，并生成新地图。种子显示在界面，便于反馈问题。\n地图有实体底板与岩壁，正常下落不会掉出世界。\n\n七名干员有不同的普攻、技能发动、持续效果和弹道。PRTS 日语作战语音已内置；暂停菜单可调音量。\n支路补给恢复生命、血瓶和技力；三个恢复终端每局各恢复一次。攻击源石爆桶造成范围真实伤害，可用于对付重甲。\n\n本版本为三区域、八类立体房间池的肉鸽原型，暂无装备库与永久成长。通过 1,000 种子生成检查、战斗与模型检查、Windows 播放器实机验收。\n\n非官方明日方舟同人原型。角色、敌人、动画和语音来源于 PRTS，权利归原权利人。\nSpine Runtime 许可见同目录 SpineRuntime-LICENSE.txt；正式使用及分发须遵守其许可条件。\n',encoding='utf-8-sig')
    winzip=dest/'终末回廊_Windows试玩版.zip'
    with zipfile.ZipFile(winzip,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as archive:
        for p in sorted(player.rglob('*')):
            if p.is_file():archive.write(p,'RhodesCastlevania/'+p.relative_to(player).as_posix())
    with zipfile.ZipFile(winzip) as archive:
        assert archive.testzip() is None
        for required in ['RhodesCastlevania.exe','UnityPlayer.dll','RhodesCastlevania_Data/globalgamemanagers']:
            assert 'RhodesCastlevania/'+required in archive.namelist()
    print(f'Windows playtest: {winzip.stat().st_size / 1048576:.2f} MiB. ZIP integrity and player dependencies verified.')
    shutil.copy2(winzip,dest/'终末回廊_v0.7_Windows试玩版.zip')
