# Adaptive Kontainers / 自适应集装箱

## v0.3.0

Drag the bottom-right grip to scale the panel. Double-click to reset. Per-resource input and output permissions, caps, protected stock and reserved volume are saved per hold. Flight dumping requires a preview and confirmation. Third-party direct writes and unloaded background simulation may bypass these rules.

右键自适应箱打开「管理货物」。拖动右下角点阵等比缩放，双击恢复。拖动标题左侧移动窗口。位置与缩放在本次游戏中共享。

- 选择货种，打开「收发规则」，设置收货、出货、上限、保底、预留，再点「保存规则」。上限留空不限，填 0 禁止新增。上限和保底按单位，预留按升，包含已装部分。降低上限保留已有货物。原版锁定优先于收发规则。
- 「一键禁止新货种」立即禁止当前库存为零的货种收货。「全部货种允许收货」重开所有输入，保留上限、保底和流通锁。
- 飞行中进入「库存 / 排放」，输入数量或选「仅超出上限」，点「预览排放」，核对货名和数量后确认。排放只影响本箱可出货量，无法撤销。请先退出时间加速。
- 例如将 Ore 上限设为 500，保底 0，允许收发并保存。将 Fertilizer 预留设为 2000 L，可在有空位时为肥料留下空间。预留不会挤掉已有货物。
- 规则覆盖常规 Part.TransferResource 路径。EL 适配和实际游戏内界面待验证。直接改写库存的第三方工具及后台模拟可能绕过限制。

## English

Mix dry resources in one shared volume across 15 USI and Karibou cargo parts. Released volume becomes available to any supported cargo. An editor slider sets a target quantity or budget. The UI is in Simplified Chinese.

Install the release ZIP by merging GameData into KSP 1.12.5. Requires ModuleManager, Harmony, Firespitter and the corresponding USI parts. In the editor, right-click an empty container, choose 启用自适应货箱 and open 管理货物. Keep the default scale. Flight transfers, background logistics and persistence across all mod combinations need further testing. Back up your save and try a sandbox first.

## 简体中文

依赖 KSP 1.12.5、ModuleManager、Harmony、Firespitter 和对应的 USI 零件。请下载下方安装包，源码归档不含 DLL。


面向本机 KSP 1.12.5、ModuleManager、Harmony、Firespitter 与 USI。将 GameData 里的 AdaptiveKontainers 目录放入游戏 GameData。无需更换原版模型或修改载具文件。

## 新增支持

除标准箱和车载箱外，本版还支持下列十种零件。每个型号仅共享干货容积。纯液罐和充气式储物舱保持原有配置。

| 货舱 | 容积 L |
|---|---:|
| 扁平集装货罐 1.25 / 2.5 / 3.75 / 5 m | 600 / 4,500 / 15,000 / 37,500 |
| Karibou 2.5 m 转接底盘 | 2,500 |
| Karibou 重型 / 短型车轮储物舱 | 10,000 / 5,000 |
| SK-62 / MK-V 径向补给包 / Stow-Pak | 550 / 1,250 / 250 |

Karibou 底盘和车轮舱可能默认装有推进剂，先在编辑器切到空的材料套件模式，或排空原有燃料再启用。独立电池无需清空。切换不转换推进剂。预算模式仅对有单价的货物开放。新版已离线检查预算换算和电池隔离，窗口布局、实际切换与飞行操作待游戏内验证。

## 使用方法

1. 在 SPH 或 VAB 右键空的 Karibou 货箱或 USI 标准干货集装箱，点「启用自适应货箱」。支持 2,500 L 的车载箱和 2,000、16,000、54,000、128,000 L 的标准箱。使用默认尺寸，勿缩放。
2. 「管理货物」中按名称搜索，点击货种，选择「数量」或「预算」。预算是选中货种的目标总货值，例如单价 2.5、预算 600，对应 240 单位。滑块、百分比和装满按该货种当前可达到的总量计算。预览后点「应用」或在输入框按回车。清空此项立即生效。每个箱子单独设置。切回固定模式前请先清空所有货物。
3. 可以空箱发射。可用货种来自原有 FSfuelSwitch 列表，单位体积取自本机资源定义。生产或外部转运送货时无需预选，箱子不会主动从其他载具吸货。
4. 飞行中点「显示」将指定货种加入原版右键菜单。原版资源列表、KAS 和 EL 可能显示大量空货种。各行上限都包含同一份剩余空间，请勿相加。
5. 旧载具默认固定模式。卸载前请卸空已启用的箱子，回收在飞载具，在编辑器将已存设计恢复固定并另存。保留存档备份后退出游戏，移走 GameData/AdaptiveKontainers。

## 首飞验收

用沙盒中的龟背兽号副本测试。检查 KSP.log 中 [AdaptiveKontainers] 的 stock and FS hooks ready 和 EL hook ready。出现 hook failed 时保留日志。

- 装入 1,500 MaterialKits 和 200 Ore。应正好满仓。保存设计后重载再发射，检查资源与质量。
- 取走 100 Ore，接入 RTS-1，尝试转入 600 SpecializedParts。预期接收 500，来源保留 100。再尝试反向转运。
- 检查 Pioneer 工坊扣料、钻机送矿、转化炉取矿、快存快读和切船。首次测试请使用独立存档。
- 满仓拒收新货。外部模块若跳过原版流量检查直接超额写入，箱子保留库存并限制后续接收，无法替第三方撤销已发生的扣料。

## 验证范围

已验证离线容量算法和使用本机 KSP、EL 托管类型的手动刷新。游戏内 Harmony 回调、界面、成本结算、对称复制、在轨存取、KAS、EL、ISRU 和 MKS 后台生产尚待实测。暂勿作为唯一生命支持仓。首版仅编辑器空箱可切换，TweakScale、专用低温容器、实体物品和后台生产协调不在支持范围。

Source/build.ps1 可重编译。Source/Test.cs 与 Hold.cs 一起编译为独立测试。Source/ManagedTest.ps1 使用 Windows PowerShell 5.1 离线验证编译后的 DLL，不启动游戏。

## Downloads / 下载

| ZIP | SHA-256 |
| --- | --- |
| [v0.3.0](https://github.com/starmatch666-droid/AdaptiveKontainers/releases/download/v0.3.0/AdaptiveKontainers-v0.3.0.zip) | `07e5ccb673f3bdd6140b81db8802156b71064703488f9affe4fadd6d45d1f550` |
| [v0.2.0](https://github.com/starmatch666-droid/AdaptiveKontainers/releases/download/v0.2.0/AdaptiveKontainers-v0.2.0.zip) | `6622f4625dc4858844bf3d74e47d22ff2729c9b11c90424a8e0cf1bdf1241a57` |
