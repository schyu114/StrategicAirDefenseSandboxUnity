# 初始公开资料来源与使用边界

本原型将公开资料用于年代、公开速度/射程/载荷、系统类别和可公开确认的武器兼容关系。真实世界能力会随着批次、出口限制、软件、雷达环境、飞行状态和保密任务数据而变化，因此游戏把下面两层严格区分：

1. **公开基础资料**：目录条目的机型、年代、公开速度/射程/武器名称和系统描述。
2. **游戏模型参数**：HP、目标特征系数、基础命中率、冷却时间和伤害。这些是可见、可编辑的平衡参数，并不声称为现实作战概率。

## 已核对的公开入口

- [CSIS Missile Threat — DF-21](https://missilethreat.csis.org/missile/df-21/)：DF-21 的 MRBM 分类、服役年份、公开射程、尺寸和载荷信息。
- [KONGSBERG — NASAMS brochure](https://www.kongsberg.com/globalassets/kongsberg/1.-what-we-do/1.-defence-and-security/intergrated-air-and-missile-defence/nasams-air-defence-system/nasams_brochure_2026.pdf)：NASAMS 的短中程属性、传感器和 AIM-9X / AMRAAM / AMRAAM-ER 拦截弹兼容说明。
- [Eurofighter — On Mission](https://www.eurofighter.com/the-aircraft/on-mission)：Typhoon 可用的空空、空地武器清单，包括 AMRAAM、ASRAAM、IRIS-T、Meteor、Storm Shadow、Brimstone 等。
- [RTX / Raytheon — Patriot](https://www.rtx.com/raytheon/what-we-do/integrated-air-and-missile-defense/patriot)：Patriot 系统的公开产品说明。
- [Lockheed Martin — THAAD](https://www.lockheedmartin.com/en-us/products/thaad.html)：THAAD 系统公开产品说明。
- [U.S. Missile Defense Agency — Aegis BMD](https://www.mda.mil/system/aegis_bmd.html)：Aegis BMD / Aegis Ashore 的公开系统说明，以及 SM-3 对弹道导弹防御的公开定位。
- [Israel Aerospace Industries — Arrow 3](https://www.iai.co.il/product/arrow-3/)：Arrow 3 系统公开产品说明及其反弹道导弹任务定位。
- [MBDA — Aster family](https://www.mbda-systems.com/products/area-protection/aster-family/aster)：Aster 30 B1/B1NT 的公开防空与弹道导弹防御产品说明。
- [MBDA](https://www.mbda-systems.com/)：Meteor、MICA、SCALP、AASM、IRIS-T 等欧洲导弹产品资料入口。
- [Rosoboronexport — Air Defense Systems](https://roe.ru/eng/catalog/air-defense-systems/)：俄制防空和相关系统的公开目录入口。
- [U.S. Air Force Fact Sheets](https://www.af.mil/About-Us/Fact-Sheets/)：美军飞机与武器的公开资料入口。
- [Lockheed Martin — AN/FPS-117](https://www.lockheedmartin.com/en-us/products/ground-based-air-surveillance-radars/fps-117.html)：中远程到远程对空警戒雷达产品说明；其公开资料列出延伸范围监视和固定站部署特征。
- [Lockheed Martin — AN/TPY-4](https://news.lockheedmartin.com/2022-05-04-Lockheed-Martins-First-TPY-4-Radar-Completes-Production-Bringing-Unmatched-Tracking-Precision-and-Speed-to-the-US-and-its-Allies)：新一代远程防空警戒雷达公开说明。
- [NATO APP-6 联合军事符号（DLA QuickSearch 条目）](https://quicksearch.dla.mil/qsDocDetails.aspx?ident_number=275338)：当前公开 APP-6 文件条目，用于核对 APP-6 是完整的联合军事符号规范，而不是单一图标表。
- [MIL-STD-2525D — Joint Military Symbology](https://www.trngcmd.marines.mil/Portals/207/Docs/TBS/MIL-STD-2525D%20Joint%20Military%20Symbology.pdf)：20 位 SIDC 字段、空中/陆军单位/陆上装备实体层级和图形构成的公开规范版本。本程序的受限子集按该数字 SIDC 布局映射。
- [Esri Joint Military Symbology XML](https://github.com/Esri/joint-military-symbology-xml)：公开发布的 2525D / APP-6D XML 实体表和 DISA SVG 图形组件。用于交叉核对本程序所覆盖类别的实体/类型/子类型及框架几何；未把整个标准资料库打包进程序。
- [ASELSAN — KORAL](https://www.aselsan.com/en/defence/product/312/koral-land-based-transportable-electronic-support-electronic-attack-system)：KORAL 陆基电子支援/电子攻击系统公开产品说明。
- [Rosoboronexport — Electronic Warfare](https://roe.ru/eng/catalog/special-equipment/electronic-warfare/)：俄制电子战装备的公开目录入口，用于 Krasukha 类条目的系统类别参考。

## 模型公式（可在沙盒中观察/调整）

命中率从导弹的游戏基础命中率开始，结合：

- 相对航向 / 导弹进入角；
- 导弹速度相对于目标速度；
- 目标体积/特征系数；
- 目标是否具有 RWR 告警与 ECM 干扰；
- 发射单位的命中率修正。
- 发射单位与目标的高度差，以及三维射程；
- 低空目标的雷达遮蔽和高空目标的可见性；
- 拦截弹与来袭弹高度不匹配导致的交会窗口修正。
- 电子战设施的覆盖范围、公开系统类别与透明的游戏化压制系数；
- 飞行器干扰弹存量、干扰弹生效窗口和规避期间的速度下降。

自动交战还使用两个明确的游戏控制量：单位的“自动并行交战通道”限制其同时分配的不同目标数；“自动每目标导弹数”限制单个目标在自动模式下被同一单位连续分配的导弹数（1–2）。雷达的“并行跟踪数”限制传感器网络可同时维持的不同目标数。它们是公开系统架构与游戏可操作性之间的透明、可编辑折中，并非保密火控参数。

电子战覆盖半径、压制系数、默认干扰弹数量、干扰弹持续时间和规避降速同样属于可见的游戏模型参数，而不是任何平台的真实保密电子战能力或作战预测。保存文件只保存动态战场状态，重新加载时仍以当前 EXE 内置的公开资料目录解释型号与武器标识。

这使同一个平台在不同方向、速度和电子战状态下得到不同结果，同时保留完整的沙盒可调性。它不表示或预测任何现实冲突结果。
