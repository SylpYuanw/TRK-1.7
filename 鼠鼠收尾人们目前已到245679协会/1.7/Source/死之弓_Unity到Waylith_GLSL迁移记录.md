# 死之弓 Shader：Unity → Waylith GLSL 迁移记录

通用方法见 `D:\UnityTest\unity_trk_35_1.7_glsl\Docs\Unity到Waylith特效迁移手册.md`。
## 1.7 当前实现与脚下红弧排查

四阶瞄准的弓侧、箭心、身体三个 Mote 共用 `Trk_BowOfDeathShi`。当前入口为 [ShaderDef](../Defs/ShaderTypeDefs/BowOfDeath_Shaders.xml) 和 [Mote 定义](../Defs/Misc/Mote_BowOfDeath.xml)。旧版 AimBase、AimCharge、AimWind、AimStreak 四组 GLSL 和注册均已移除。切换阶段时的 `BowOfDeath_StageVfx` 仍独立使用 MoteGlow。

### 成因与修复

弓侧 `Arrow/m_wave` 和身体 `pivot/m_wave (1)` 的半球都使用点形遮罩 `Fx_T_Shape_Dot_01_hw`。遮罩中央亮、边缘黑，着色器会把一部分采样坐标推到 0～1 以外。预览显式指定了 Clamp，游戏端最初漏写了 `_MainTex` 的覆盖项，随 Mod 贴图按 Repeat 取样。横坐标 1.5 因此回到 0.5 的亮心，在半球上多显出一段红弧。身体的贴地波纹与斜风叠在一起，向左下瞄准时弓侧红弧也会靠近脚下。

| ShaderDef 中的纹理 | 边界模式 | 用途 |
|---|---|---|
| `_MainTex`、`_Slash` | Clamp | 点形遮罩和箭心取边缘值，防止图案重复 |
| `_Motion` | Clamp | 运动表按纹素中心查表，过滤方式由 C# 设置为 Point |
| `_Flow`、`_Erode`、`_Warp`、`_Trail` | Repeat | 噪声和流光滚动时连续平铺 |

### 复测方法

离屏对照须读取实际发布的 `textureWrapOverrides`。固定同一帧和瞄准方向，每次只切换一张纹理的模式。第 212、513 帧单独切换 `_MainTex` 均能复现弓侧和身体多出的红弧，单独切换 `_Slash` 对这两组均无影响。固定向左，仅绘制身体组，在 10 秒循环中每 5 帧取样一次，共 120 次。脚下区域的平均像素不透明度总和下降约 32%。该数值仅用于同机位离屏比较。

本机可查 [对照视频](D:/UnityTest/边狱巴士案例/东部四协会浮士德-弓闪/Preview/ShiBow-Wrap.mp4) 和 [复测脚本](D:/UnityTest/边狱巴士案例/东部四协会浮士德-弓闪/RuntimeCheck/verify_wrap.py)。通过 RimSage 核对的 1.7 加载路径为 `ModContentLoader.LoadTextureViaImageConversion` → `Texture2D.LoadFromFile`，渲染时由 `MeshBatchRenderer.WriteMaterialBindingToSet` 应用着色器指定的纹理边界模式。

---

## 1. 历史记录 · 初版四组着色器迁移

四个 Unity ShaderLab 着色器转成 GLSL，接入 `ShaderDef` / `ShaderTypeDef`，**1.7 不再依赖 RimUnity**。

---

## 2. 为什么能脱离 RimUnity

本模组对 RimUnity 的使用只有一处：

```
DeathBowRimUnityShaders.cs
    AssetLoader.Load<RimUnity.Shader>(contentMod, definition.shaderPath)
    → HostAssets.ToHost(resource)
DeathBowRimUnityShaderPatch.cs
    Harmony Prefix 接管 ShaderTypeDef.Shader getter
```

只当"Shader 加载器"用，没有用任何对象图能力。Waylith 有原生 GLSL 加载路径，这一层可以去掉。

其余死之弓代码（`Graphic_DeathBowWindMote`、`Mote_DeathBowAimVfx`、`Verb_DeathBowShot` 等）是普通 C#，与 RimUnity 无关。

---

## 3. 转换

用 RimUnity Exporter 0.1.28 的编辑器导出（`PrefabExporter.Export`），产物：

| 着色器 | vert | frag | 材质字段 | 采样器 |
|---|---|---|---|---|
| BowOfDeathAimBase | 2121 B | 7203 B | 19 | `_MainTex` |
| BowOfDeathAimCharge | 2686 B | 17908 B | 31 | `_StartTex`, `_MainTex` |
| BowOfDeathAimStreak | 1323 B | 1162 B | 1 | `_MainTex` |
| BowOfDeathAimWind | 2653 B | 16753 B | 30 | `_StartTex`, `_MainTex` |

全部 `布局检查通过`。顶点/片元材质字段数一一对应（19/19、31/31、1/1、30/30）。

**与纯 CLI 产物逐字节相同**（8 文件 SHA-256 全一致），因为编辑器内部调的就是同一条 CLI。

---

## 4. 状态映射

原 ShaderLab（四个一致）：

```shaderlab
Tags { "Queue"="Transparent" "RenderType"="Transparent" }
Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
ZWrite Off
Cull Off
Lighting Off
```

| ShaderLab | ShaderDef | 值 |
|---|---|---|
| `Queue=Transparent` | `renderQueue` | 3000 |
| `Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha` | `transparent` | `true`（与 `BlendState.Alpha` 逐项相同，不需要 Custom） |
| `ZWrite Off` | `depthWrite` | `false` |
| `Cull Off` | `cullMode` | `None` |

### 4.1 必须设 Repeat 的两个

Wind / Charge 的噪声采样：

```glsl
_StartTex(shapeUv * _NoiseScale + vec2(seconds * _FlowSpeed * 0.16, seconds * _FlowSpeed * 0.025))
```

滚动噪声的 UV 持续越界，若使用 `Clamp`，边缘色会被拉长。此处为滚动噪声指定 `Repeat`，其他遮罩应逐张核对原材质的边界模式。

`_MainTex` 经 `saturate()` 箝在 [0,1]，保持 `Clamp`。

### 4.2 flipTextureST 无影响

`MaterialBindingResolver.ResolveTextureST` 只对以 `_ST` 结尾的字段翻转。本组四个 shader 无任何 `_ST` 字段，故 `flipTextureST` 取默认值无影响。

转换器已在 `RU_tex2D_*` 里写了 `vec2(uv.x, 1.0 - uv.y)`，那是 Slang 对 `tex2D` 的固定展开，与 `flipTextureST` 无关，不存在双重翻转。

---

## 5. 材质参数

两条通道都已在用，名称与转换产物一致，**无需改动**：

1. `Mote_BowOfDeath.xml` 的 `shaderParameters`（Wind / Charge 各一份）
2. `Graphic_DeathBowWindMote.FillProperties()` 设的 `_Color`、`_FlowSeed`、`_BodyAimSide`

`_Time` 在材质块内无 `@default`，从引擎全局取（vanilla 6 个 shader 同样写法）。`_Time` 与 `_GameSeconds` 并存且语义不同，**不可互换**。

---

## 6. 文件更改

### 新增

| 路径 |
|---|
| `1.7/Shaders/Trk_BowOfDeathAim{Base,Charge,Streak,Wind}.vert.glsl` |
| `1.7/Shaders/Trk_BowOfDeathAim{Base,Charge,Streak,Wind}.frag.glsl` |
| `1.7/Source/死之弓_Unity到Waylith_GLSL迁移记录.md`（本文） |

### 修改

| 路径 | 改动 |
|---|---|
| `1.7/Defs/ShaderTypeDefs/BowOfDeath_Shaders.xml` | 2 个 ShaderTypeDef（bundle 路径）→ 4 个 `ShaderDef` + 4 个 `ShaderTypeDef`；`shaderPath` 改纯 defName；Wind/Charge 加 `_StartTex → Repeat` |
| `1.7/Source/ClassLibrary1/ClassLibrary1.csproj` | 删 `RimUnityDir` 属性、2 条 `RimUnity.*` Reference、1 条 Error 校验 |
| `About/About.xml` | 1.7 段删 `Chezhou.RimUnity` 依赖与 `loadAfter` |
| `1.7/Assemblies/RatkinFixerAssociation.{dll,pdb,deps.json}` | 重编译（130048 B） |

### 删除

| 路径 | 原因 |
|---|---|
| `1.7/Source/.../DeathBowRimUnityShaderPatch.cs` | 纯 GLSL 下引擎原生解析 shaderPath |
| `1.7/Source/.../DeathBowRimUnityShaders.cs` | 唯一 AssetLoader 调用点 |
| `1.7/Data/RimUnity/` | 清单无消费方 |

### 不变

`1.6/` 全部（含 `AssetBundles/trk_bowofdeath_win` 与 1.6 版 bundle 路径写法）、`Mote_BowOfDeath.xml`、`Graphic_DeathBowWindMote.cs`、`Textures/`、`Sounds/`、`Languages/`、`Patches/`。

### 工程侧（不随 mod 分发）

- `D:\UnityTest\RimUnity_0.1.28_Exporter\` — 工具包
- `D:\UnityTest\unity_trk_35_1.7_glsl\` — 独立 GLSL 工程
  - `Docs/Unity到Waylith特效迁移手册.md` — 通用方法
  - `Assets/Editor/DeathBowShaderExport.cs` — batchmode 导出脚本
  - `Generated/` — 转换产物

---

## 7. 执行记录

### 编译

```
dotnet build -c Release
→ 0 错误，1 警告（CS0618 Harmony.PatchAll 过时，改造前已有）
→ RatkinFixerAssociation.dll 130048 B
```

### DLL 依赖

`RimUnity` / `DeathBowRimUnity` / `HostAssets` / `AssetLoader` 出现次数均为 **0**。`deps.json` 仅含自身条目。

### GLSL 校验

装入 `1.7/Shaders/` 的最终文件复跑 `verify`，四个全部 `布局检查通过`。

### Def 一致性

- `ShaderDef.defName` = vert/frag 文件名前缀 ✅
- `ShaderTypeDef.shaderPath` 末段 = `ShaderDef.defName` ✅
- `Mote_BowOfDeath.xml` 的 `shaderType` 在 `ShaderTypeDef` 中存在 ✅
- XML 可解析 ✅
- 全 mod 无 `Bundles/` 残留 ✅

---

## 8. 证据边界

以上所有结论来自代码或字节级比对。**画面与 Unity 原版是否一致，无法从代码证明**，需实机确认。

`ShaderTool verify` 只检查 SPIR-V 编译与描述符布局，不检查画面。
