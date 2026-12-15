# 心与处置气场

[转到 RimWorld 1.7 接入、脚本和对比预览](https://github.com/SylpYuanw/Rimworld-Flugel/blob/513dfa041a47075c3afba6d288ebf581d3d94dc7/边狱巴士-心特效/README.md)

TRK 仅保留独立 Unity 工程。派送箱试挂已撤下。[当前三栏预览](https://github.com/SylpYuanw/Rimworld-Flugel/blob/513dfa041a47075c3afba6d288ebf581d3d94dc7/边狱巴士-心特效/预览/Shin-ChargeEnd.mp4) · [独立绘制入口与 Shader 构建脚本](https://github.com/SylpYuanw/Rimworld-Flugel/tree/513dfa041a47075c3afba6d288ebf581d3d94dc7/边狱巴士-心特效)。本工程的贴图、网格、ShaderLab 和预览脚本与该版本一致。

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

## 处置气场的校准方法

[第一版工程](https://github.com/SylpYuanw/TRK-1.7/commit/dd307e118e11b81349837eeedfb0e9b6e1312268) 保留了校准前的效果。比较版本时，用金色「心」当标尺，固定相机和种子，分别看七路粒子。先核对脚底位置、亮面宽度和环片厚度，再比较旋风速度与星光消失的时间。

- 贴地亮面由 `Fire1 (2)` 生成，使用水平面上的 Smoke_06。原包回放的相机俯角是 5.5°，水平圆盘投到画面时纵深约缩至 9.6%。`Fire1 (1)` 的环片还需要单独应用局部 Z 缩放 0.1。两项混淆会把地面火环画成一团竖起的火。
- `Wind_Main1` 让切痕贴着螺旋网格移动。将速度曲线 `(1-t)²` 积分成位移，随粒子年龄逐渐减速。星光和火星也使用快速收缩的曲线。侧烟在脚底以下淡出。
- 实际接入时，红层以角色脚底为锚点，绘制高度介于金色主体与人物之间。独立预览没有人物，需要在地图里检查遮挡。
- 移植版分别计算火焰、烟、星和火星的色调。`_Fx.z` 控制整体强度。若要统一换色，可先把各层亮度映射到同一组暗部、主色和高光，再用时间在多组颜色之间插值。单纯将纯红像素乘以紫色无法增加蓝通道。
