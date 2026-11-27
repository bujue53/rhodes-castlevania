# 终末回廊 / Rhodes Castlevania

《明日方舟》非官方同人横版动作游戏，使用 Unity 2022.3 制作。**0.7「工业行动」**提供七名可操作干员、三个工业设施区域，以及从八类房型中组合的随机路线。角色采用 PRTS 详情页提供的原始模型与日语作战语音，环境为原创工业美术。

## 下载试玩

面向 **Windows 64 位**，运行游戏无需安装 Unity，启动后无需联网。

| 下载 | 适合谁 | 启动方式 |
| --- | --- | --- |
| [Windows 安装版](https://github.com/bujue53/rhodes-castlevania/releases/download/v0.7.0/RhodesCastlevania-0.7.0-Windows-Setup.exe) | 希望安装并创建快捷方式 | 运行安装程序，再从开始菜单启动 |
| [Windows 便携版](https://github.com/bujue53/rhodes-castlevania/releases/download/v0.7.0/RhodesCastlevania-0.7.0-Windows-Portable.zip) | 希望解压即玩 | 完整解压，运行 `RhodesCastlevania.exe` |
| [完整 Unity 工程](https://github.com/bujue53/rhodes-castlevania/releases/download/v0.7.0/RhodesCastlevania-0.7.0-UnityProject.zip) | 希望查看或修改工程 | 使用对应 Unity 编辑器打开 |

[0.7.0 发布页](https://github.com/bujue53/rhodes-castlevania/releases/tag/v0.7.0) · [完整游玩指南](docs/PLAYING.md) · [本版设计与适配说明](DESIGN-V7.md)

安装版按当前用户安装，默认位置为 `%LOCALAPPDATA%\Programs\RhodesCastlevania`，无需管理员权限，创建开始菜单入口，可选创建桌面快捷方式。便携版须保留可执行文件旁的 `UnityPlayer.dll`、`RhodesCastlevania_Data`、`MonoBleedingEdge` 等全部文件。程序未做 Windows 代码签名；遇到安全提示时，请核对发布来源与文件，参见[启动问题](docs/PLAYING.md#启动问题)。

选角页可点击翻页，或按 **1—7** 选择干员，按 **Enter** 开始。**A / D** 移动，**Space** 跳跃与二段跳，**J / 鼠标左键** 攻击，**Q / E** 请求二、三技能，**R** 喝药，**Esc** 暂停。贴墙按 **W** 攀爬，**M** 查看地图，**Tab** 查看作战图鉴。

![装卸控制区实机画面](QA/25-v7-zone-111.png)

![七干员选择界面的第二页](QA/26-v7-roster-page2.png)

## 本版内容

| 干员 | 职业 / 分支 | 战斗特点 |
| --- | --- | --- |
| 银灰 | 近卫 / 领主 | 剑气、恢复姿态、真银斩多目标攻击 |
| 能天使 | 狙击 / 速射手 | 高速连射、自动过载 |
| 艾雅法拉 | 术士 / 中坚术师 | 点燃充能、火山多目标法术 |
| 温蒂 | 特种 / 推击手 | 群体推击、工程蓄水炮、移动创伤 |
| 煌 | 近卫 / 强攻手 | 三目标电锯、永久强化、持续切割与收尾爆发 |
| 黑 | 狙击 / 重射手 | 概率破甲、直线重弩射击 |
| 刻俄柏 | 术士 / 中坚术师 | 针对高防目标的额外法伤、不同投掷武器 |

数据统一采用**精二 90 级、潜能 1、信赖 0、无模组、技能专三**。三个技能同时携带并独立充能，一技能自动运转；单人规则、队伍天赋限制及技能细节见[游玩指南](docs/PLAYING.md#干员与单人适配)。

每次出发生成新种子，依次探索维护舱区、能源管线、装卸控制。清除主路守卫，在前两区闸门前完成三选一强化；支路提供额外补给，高处探索可增加本局攻击。死亡或再次探索会清空本局强化并生成新地图；当前没有永久成长或装备库。

伤害规则为：物理 `max(0, 攻击伤害 − 防御)`，法术 `攻击伤害 × (1 − 法抗 / 100)`，真实与元素伤害直接结算。双方使用同一公式，物理攻击可能完全不破防。

## 开发与构建

1. 安装 Unity Hub 与 **Unity 2022.3.62f3c1**，按自身资格激活适用许可证。官方入口：[Unity Personal](https://unity.com/cn/products/unity-personal)、[Hub 许可证管理](https://docs.unity.com/en-us/hub/manage-license)。
2. 将工程根目录添加到 Hub，等待资源导入，打开 `Assets/Scenes/Prologue.unity`，按 Play。
3. 构建可使用编辑器菜单 **Rhodes → Build Windows Playtest**，或在工程根目录运行以下命令。

```powershell
./Tools/Build-Windows.ps1
```

输出为 `Builds/Windows/RhodesCastlevania.exe`。脚本默认使用上述编辑器路径，可用 `-UnityEditor` 指定安装位置。其他 Unity 2022.3 版本需重新导入并验证。

```powershell
# 源码编译、战斗与模型检查、随机地图检查（需要 .NET 7 与 Python）
./Tools/Check-Offline.ps1
# 七干员资源与日语语音完整性
python Tools/test_roster_v7.py
# 当前 Windows 程序的实机验收；-Visual 同时更新实际截图
./Tools/Test-Runtime.ps1 -Visual
# 工程与试玩包整理
python Tools/package_project.py
```

项目结构：`Assets/Scripts` 为移动、战斗、界面与地图逻辑；`Assets/Resources` 为运行资源；`Research` 保存数据和来源；`Tools` 保存导入、生成与验证工具；`QA` 保存报告和截图。运行资源已缓存，玩家不需要 Python、.NET 开发工具或在线下载。

资源工具包括 `Tools/import_prts.py`、`Tools/import_voices.py`，以及只追加本版三名干员的 `Tools/import_roster_v7.py`；当前工业素材生成工具为 `Tools/generate_industrial_art.py`。

## 验证记录

0.7 当前构建的记录如下；自动验收覆盖受控场景，不替代长期平衡性测试。

| 验证 | 结果与报告 |
| --- | --- |
| Unity 程序集源码编译 | 0 错误、0 警告；[编译报告](QA/compile-results.txt) |
| 离线战斗、技力与 15 套模型 | 561 项通过；[逐项报告](QA/offline-results.txt) |
| 干员身份及规则 | 15 项通过；[离线运行记录](QA/v7-offline.log) |
| 七干员数据、模型及语音资源 | 6 项通过；`python Tools/test_roster_v7.py` |
| 随机地图 | 1,000 个种子、649,136 项断言通过；[生成报告](QA/generation-results.txt) |
| Windows 实机 | 259 项断言通过；[验收结论](QA/runtime-result.txt)、[逐项报告](QA/runtime-checks.txt) |

本页两张截图来自当前 Windows 播放器。[更多本版实机图](QA/24-v7-codex-4.png)与 [DESIGN-V7.md](DESIGN-V7.md) 可供复查；`QA/models-operators.png`、`QA/models-enemies.png` 是离线骨骼检查图。

## 资源出处与许可

本项目是非官方同人原型。《明日方舟》角色、敌人、动画、语音及相关名称属于其权利人。PRTS 提供模型、图鉴与日语语音的来源信息，获取文件不代表取得再发行或商业使用授权。本仓库不以统一的 MIT 许可覆盖第三方资源。

模型来源见 [原有资源记录](Research/provenance.json)和 [0.7 追加记录](Research/provenance-v7.json)；语音事件、下载地址与 SHA-256 见 [原有语音记录](Research/voice-provenance.json)和 [新增语音记录](Research/voice-provenance-v7.json)。新增三名干员的完整参数见 [roster-v7-data.json](Research/roster-v7-data.json)。工业环境来源与哈希见 [工业素材记录](Assets/Resources/Art/Industrial/provenance.json)。

Spine C# Runtime 3.8 来自 [EsotericSoftware/spine-runtimes](https://github.com/EsotericSoftware/spine-runtimes/tree/3.8)，原许可保留于 [Assets/ThirdParty/Spine/LICENSE.txt](Assets/ThirdParty/Spine/LICENSE.txt)。集成与再发行须遵守原许可及适用的 Spine Editor 许可要求。Unity 的使用资格不代替第三方资源或 Spine 的授权。
