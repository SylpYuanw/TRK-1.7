# 心与处置气场

用 Unity 2022.3.35f1 打开本目录。菜单「派送箱 → 导出高功率三栏预览」将 180 帧写入 `%TEMP%/TRK_ShinChargeEnd`。从左到右依次为心、处置气场和合成。独立预览读取本目录的相对路径，无须安装 RimWorld 或启动游戏。

## 文件分工

- `Assets/Data/Trk.deliverybox/DeliveryBoxShin.shader` 处理金色流纹和小金点。03 号噪声扰动中心采样，41 号噪声控制模糊图的溶解边缘。
- `Assets/Data/Trk.deliverybox/DeliveryBoxChargeEnd.shader` 处理贴地亮面、左右烟雾、螺旋风带、弯曲火环、四角星和火星。
- `Assets/Editor/DeliveryBoxFxGeometry.cs` 创建两份网格并绑定贴图。UV0 采样贴图，UV1 传入粒子类型和序号。材质向量 `_Fx` 的四项为秒数、角色种子、整体强度、预留值。其他技能可以独立传入自己的计时和种子。
- `SourceAssets` 保存本例使用的 12 张 PNG 和一份包含两块网格的二进制数据。网格顺序为 Helix、Torus。每块依次为小端 int32 顶点数和索引数、逐顶点 float32 XYZ/UV、uint16 三角形索引。素材源自 Project Moon《Limbus Company》Windows 版，原素材权利归各自权利人。

## 从原包到移植版

1. 先区分状态开关、持续气场和攻击演出。以玩家 10916 为例，共用 `ShinEffect` 经 `EffectList_a1c9p2` 的 `Shin` 标签找到 `Fx_BaseFx_Buff_Sin`。单位可行动且技能面板有处置（1091607）时，回合开始请求 `ThumbRoidionPreyAuraEffect`，对应 `FX_PC_2_Rodion_Thumb_Up_ChargeEnd`。人格动作内的 `ChargeEnd1` 则是短效。
2. 本机有匹配的原游戏缓存时，可另行运行 `ReferenceReplay/Replay.ps1`。它将共享材质、角色效果、公共效果三个包加载到临时 Unity 工程，使用原生 ParticleSystem 和编译版 Shader 逐帧输出。可传入 `-Unity`、`-Cache`、`-OutputRoot`、`-FFmpeg`。缓存版本变化时先核对脚本中的哈希和资源名。此步骤独立于上述移植版预览。
3. 拆层时固定种子和相机，在同一模拟帧切换 Renderer。重点检查粒子渲染模式、局部变换、速度与透明度曲线、材质关键字和 UVModule 的 Sprite。贴地亮面和侧烟共用 Smoke_06，分别使用 AuraFire 和烟雾材质。只查图名会漏掉这种差别。
4. 移植到 Waylith 时，保持 ShaderLab 和网格绑定一致。对每个 Shader 分别用 RimUnity ShaderTool 的 `shaderlab` 命令选择 `world`，确认生成 `shader.json`，再用 `verify` 检查顶点和片元 GLSL。注册 ShaderDef 时把滚动噪声设为 Repeat，保留 TexCoord1。原生粒子、技能开关与相机投影需要单独实现。
5. 分开比较原包回放、移植版 Unity 预览、GLSL 输出，最后进入游戏检查角色遮挡和缩放。对照同一时间段的宽高、亮度、轨迹及边缘变化。粒子随机数、场景光效和相机不同，无法据此保证逐帧相同。

本目录仅提供视觉资源和验证工具。游戏中的技能触发、存档、状态与装备逻辑由调用方负责。
