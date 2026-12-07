// 死之弓四阶蓄力特效的中文调参预览窗口。
// 读取 MOD 内 Mote_BowOfDeath.xml 的两个蓄力层定义，直接在编辑器里合成预览，保存时把参数写回 XML。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

public sealed class BowOfDeathPreviewWindow : EditorWindow
{
    private const string ModRoot = "C:/Users/Administrator/Desktop/天翼种/鼠鼠收尾人们目前已到245679协会";
    private const string XmlPath = ModRoot + "/1.7/Defs/Misc/Mote_BowOfDeath.xml";
    private const string WindDefName = "BowOfDeath_AimVfx";
    private const string ChargeDefName = "BowOfDeath_AimChargeVfx";
    private const string WindShaderAssetPath = "Assets/Data/Trk.hana/Materials/Trk/BowOfDeathAimWind.shader";
    private const string ChargeShaderAssetPath = "Assets/Data/Trk.hana/Materials/Trk/BowOfDeathAimCharge.shader";
    private const int PreviewHeight = 420;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    private sealed class Parameter
    {
        public readonly string Name;
        public readonly string Label;
        public readonly string Help;
        public readonly string Group;
        public readonly float Min;
        public readonly float Max;
        public readonly bool Toggle;

        public Parameter(string name, string label, string help, float min, float max, string group, bool toggle = false)
        {
            Name = name;
            Label = label;
            Help = help;
            Min = min;
            Max = max;
            Group = group;
            Toggle = toggle;
        }
    }

    private sealed class ColorField
    {
        public readonly string Name;
        public readonly string Label;
        public readonly string Help;

        public ColorField(string name, string label, string help)
        {
            Name = name;
            Label = label;
            Help = help;
        }
    }

    private sealed class Layer
    {
        public string DefName;
        public string Title;
        public string ShaderName;
        public string ShaderAssetPath;
        public Parameter[] Parameters;
        public ColorField[] Colors;
        public float[] Values;
        public Color[] ColorValues;
        public Vector2 DrawSize;
        public Vector2 Offset;
        public Material Material;
        public Texture2D Texture;
        // 扩散层的第二张贴图(开始态):运行时由 Mote_DeathBowAimChargeVfx 补进材质,预览窗口同样要补。
        public Texture2D ExtraTexture;
        public string TexturePath;

        public Color RectColor;
    }

    private static readonly Parameter[] ChargeParameters =
    {
        new Parameter("_HeadU", "弓头锚点 U", "固定发射核心的横向位置；U 增大方向是弓头。", 0.6f, 0.95f, "发射核心"),
        new Parameter("_HeadV", "弓头锚点 V", "固定发射核心的纵向位置。", 0.15f, 0.85f, "发射核心"),
        new Parameter("_FlowLength", "向后扩散长度", "流线从弓头向角色身后延伸的画布比例。", 0.2f, 0.95f, "流场形状"),
        new Parameter("_Divergence", "向后发散宽度", "距离弓头越远，流线展开得越宽。", 0.05f, 0.8f, "流场形状"),
        new Parameter("_FlowSpeed", "流线变化速度", "只改变下游弯曲和断裂形态，弓头核心保持定位。", 0f, 3f, "流场动画"),
        new Parameter("_NoiseScale", "扰动尺度", "低频弯曲与高频断裂的空间尺度。", 0.5f, 8f, "流场动画"),
        new Parameter("_NoiseStrength", "弯曲强度", "下游流线受低频噪声弯曲的幅度。", 0f, 0.5f, "流场动画"),
        new Parameter("_NoiseSpeed", "噪声速度", "边缘扰动随时间变化的速度。", 0f, 3f, "流场动画"),
        new Parameter("_Erosion", "边缘侵蚀", "流线边缘的断续和破碎程度。", 0f, 1f, "流场形状"),
        new Parameter("_CoreRadius", "核心半径", "弓头稳定红色核心的范围。", 0.02f, 0.25f, "发射核心"),
        new Parameter("_CoreBrightness", "核心亮度", "弓头核心相对流线的亮度。", 0f, 3f, "发射核心"),
        new Parameter("_Brightness", "整体亮度", "整层亮度倍率，不改变流场位置。", 0f, 3f, "整体"),
        new Parameter("_UseRealTime", "游戏暂停仍播放", "1 用真实时间（暂停时特效继续动），0 冻结画面。", 0f, 1f, "时间规则", true)
    };

    private static readonly ColorField[] ChargeColors = new ColorField[0];

    private static readonly Parameter[] WindParameters =
    {
        new Parameter("_ParticleCount", "粒子数量", "同时存在的风扫粒子数；相位均匀分布，保证任意时刻都有粒子在飞。", 1f, 12f, "粒子发射"),
        new Parameter("_EmitPeriod", "单粒子生命周期", "每个粒子从右侧产生到完全淡出的秒数。", 0.3f, 4f, "粒子发射"),
        new Parameter("_TravelDistance", "漂移距离", "粒子一个生命周期内沿漂移方向移动的画布比例。", 0.2f, 2f, "粒子发射"),
        new Parameter("_SpeedCurve", "起步速度曲线", "0 匀速；1 起步快、末段慢。", 0f, 1f, "粒子发射"),
        new Parameter("_StreakAngle", "漂移角度", "0 为纯向左；正值向北偏，屏幕上表现为向左上飘。", -80f, 80f, "粒子发射"),
        new Parameter("_StreakLength", "拖尾长度", "单条光尾沿运动方向的长度。", 0.05f, 1f, "光尾形状"),
        new Parameter("_StreakWidth", "拖尾截面宽度", "光尾横向的高斯宽度；决定线条粗细与柔化程度。", 0.005f, 0.2f, "光尾形状"),
        new Parameter("_StreakBrightness", "拖尾亮度", "光尾主体亮度。", 0f, 4f, "光尾形状"),
        new Parameter("_HeadGlow", "头部亮核亮度", "光尾前端亮点的亮度。", 0f, 4f, "光尾形状"),
        new Parameter("_Turbulence", "风向扰动幅度", "粒子受噪声影响产生的上下偏移，体现风感。", 0f, 0.3f, "风感与烟雾"),
        new Parameter("_TurbulenceSpeed", "风向扰动速度", "风噪声流动速度。", 0f, 3f, "风感与烟雾"),
        new Parameter("_SmokeStrength", "烟雾软层强度", "现用烟雾贴图的软底强度；0 时为纯程序化粒子。", 0f, 2f, "风感与烟雾"),
        new Parameter("_SmokeScroll", "烟雾循环卷动速率", "烟雾贴图向左循环卷动的快慢（每秒循环次数）；贴图不可平铺，用两相位交叉淡化避免接缝。", 0f, 1f, "风感与烟雾"),
        new Parameter("_SmokeCut", "烟雾底噪剔除", "剔除烟雾贴图 1~7/255 的低透明度底噪。", 0f, 0.4f, "风感与烟雾"),
        new Parameter("_SmokeSoft", "烟雾剔除过渡", "烟雾剔除阈值附近的过渡宽度。", 0.01f, 0.4f, "风感与烟雾"),
        new Parameter("_SmokeWarp", "烟雾噪声扭曲", "烟雾贴图的噪声扭曲幅度。", 0f, 0.3f, "风感与烟雾"),
        new Parameter("_UseRealTime", "游戏暂停仍播放", "1 用真实时间（暂停时特效继续动），0 冻结画面。", 0f, 1f, "时间规则", true)
    };

    private static readonly ColorField[] WindColors =
    {
        new ColorField("_StreakColor", "拖尾颜色", "光尾主体颜色。"),
        new ColorField("_HeadColor", "头部亮核颜色", "光尾前端亮点颜色，通常更亮更白。")
    };

    private readonly List<Layer> layers = new List<Layer>();
    private string loadedXml;
    private string error;
    private string status;
    private Vector2 scroll;
    private float baseSeconds;
    private float realSeconds;
    private bool animate = true;
    private bool ready;
    private bool dirty;
    private int previewMode;
    private double previous;

    [MenuItem("死之弓/蓄力特效预览与调参")]
    public static void Open()
    {
        BowOfDeathPreviewWindow window = GetWindow<BowOfDeathPreviewWindow>("死之弓蓄力特效");
        window.minSize = new Vector2(980f, 820f);
        window.Show();
    }

    private void OnEnable()
    {
        previous = EditorApplication.timeSinceStartup;
        EditorApplication.update += Tick;
        ReloadXml();
    }

    private void OnDisable()
    {
        EditorApplication.update -= Tick;
        Release();
    }

    private void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (!ready || !animate)
        {
            previous = now;
            return;
        }

        float delta = (float)(now - previous);
        if (delta < 1f / 30f)
            return;

        previous = now;
        baseSeconds += delta;
        realSeconds += delta;
        ApplyClock();
        Repaint();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("死之弓 · 四阶蓄力特效" + (dirty ? "（未保存）" : ""), EditorStyles.boldLabel);
        EditorGUILayout.LabelField(XmlPath, EditorStyles.wordWrappedMiniLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("重新读取 XML"))
            ReloadXml();
        using (new EditorGUI.DisabledScope(!ready))
        {
            if (GUILayout.Button("保存参数到 XML"))
                SaveXml();
            if (GUILayout.Button("打包并复制进 MOD"))
                BuildBundle();
        }
        animate = GUILayout.Toggle(animate, "播放", GUILayout.Width(60f));
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(error))
            EditorGUILayout.HelpBox(error, MessageType.Error);
        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.Info);

        DrawPreview();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        for (int i = 0; i < layers.Count; i++)
            DrawLayer(layers[i]);
        EditorGUILayout.EndScrollView();
    }

    private void DrawPreview()
    {
        previewMode = GUILayout.Toolbar(previewMode, new[] { "两层次合成（瞄准朝右）", "主体层放大", "扩散层放大" });
        EditorGUILayout.BeginHorizontal();
        float shown = EditorGUILayout.FloatField(new GUIContent("预览时刻(秒)", "暂停后拖动可定位到任意时刻；只影响这里的预览，不写入 XML。"), baseSeconds);
        if (!Mathf.Approximately(shown, baseSeconds))
        {
            baseSeconds = Mathf.Max(0f, shown);
            realSeconds = baseSeconds;
            previous = EditorApplication.timeSinceStartup;
            ApplyClock();
        }
        if (GUILayout.Button("回到 0 秒", GUILayout.Width(90f)))
        {
            baseSeconds = 0f;
            realSeconds = 0f;
            ApplyClock();
        }
        EditorGUILayout.EndHorizontal();

        Rect area = GUILayoutUtility.GetRect(10f, PreviewHeight, GUILayout.ExpandWidth(true));
        if (!ready)
            return;

        if (previewMode == 0)
            DrawComposite(area);
        else
            DrawSingle(area, layers[previewMode - 1]);
    }

    private void DrawComposite(Rect area)
    {
        // 世界画布：南北向 4.4 格、东西向 5.8 格，北在上、西在左，与游戏相机一致。
        float minX = -4.4f, maxX = 1.6f, minZ = -2.2f, maxZ = 2.2f;
        float pixelsPerGrid = Mathf.Min(area.width / (maxX - minX), area.height / (maxZ - minZ));
        Rect canvas = new Rect(
            area.x + (area.width - (maxX - minX) * pixelsPerGrid) * 0.5f,
            area.y + (area.height - (maxZ - minZ) * pixelsPerGrid) * 0.5f,
            (maxX - minX) * pixelsPerGrid,
            (maxZ - minZ) * pixelsPerGrid);
        DrawChecker(canvas);
        EditorGUI.DrawRect(canvas, new Color(0f, 0f, 0f, 0.35f));

        for (int i = 0; i < layers.Count; i++)
        {
            Layer layer = layers[i];
            Rect rect = WorldRect(canvas, pixelsPerGrid, minX, maxZ, layer);
            EditorGUI.DrawPreviewTexture(rect, layer.Texture, layer.Material, ScaleMode.StretchToFill, 0f);
            DrawOutline(rect, layer.RectColor);
            GUI.Label(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f),
                layer.Title + "  " + F(layer.DrawSize.x) + "×" + F(layer.DrawSize.y) + " 格  偏移(" + F(layer.Offset.x) + "," + F(layer.Offset.y) + ")",
                EditorStyles.whiteMiniLabel);
        }

        // 站位标记：1 格方块表示角色所在格，便于判断特效相对角色的位置。
        float pawn = pixelsPerGrid;
        float pawnX = canvas.x + (0f - minX) * pixelsPerGrid;
        float pawnY = canvas.yMax - (0f - minZ) * pixelsPerGrid;
        EditorGUI.DrawRect(new Rect(pawnX - pawn * 0.5f, pawnY - pawn, pawn, pawn), new Color(0.25f, 0.9f, 1f, 0.35f));
        GUI.Label(new Rect(pawnX - 40f, pawnY - pawn - 18f, 80f, 18f), "角色格", EditorStyles.whiteMiniLabel);
        GUI.Label(new Rect(canvas.x + 4f, canvas.y + 2f, canvas.width - 8f, 18f), "↑ 屏幕上方 = 北(+Z)　→ 瞄准方向 = 右(+X)　此合成图固定按\"瞄准朝右\"绘制，游戏中整块画布随瞄准角旋转", EditorStyles.whiteMiniLabel);
    }

    private void DrawSingle(Rect area, Layer layer)
    {
        float aspect = layer.DrawSize.y / Mathf.Max(layer.DrawSize.x, 0.001f);
        float width = Mathf.Min(area.width, PreviewHeight / Mathf.Max(aspect, 0.001f));
        float height = width * aspect;
        Rect rect = new Rect(area.x + (area.width - width) * 0.5f, area.y + (area.height - height) * 0.5f, width, height);
        DrawChecker(rect);
        EditorGUI.DrawPreviewTexture(rect, layer.Texture, layer.Material, ScaleMode.StretchToFill, 0f);
        DrawOutline(rect, layer.RectColor);
        GUI.Label(new Rect(rect.x + 4f, rect.yMax - 18f, rect.width - 8f, 18f),
            layer.Title + " 画布 " + F(layer.DrawSize.x) + "×" + F(layer.DrawSize.y) + " 格（北在上，左为 -X）", EditorStyles.whiteMiniLabel);
    }

    private static Rect WorldRect(Rect canvas, float pixelsPerGrid, float minX, float maxZ, Layer layer)
    {
        float left = layer.Offset.x - layer.DrawSize.x * 0.5f;
        float top = layer.Offset.y + layer.DrawSize.y * 0.5f;
        return new Rect(
            canvas.x + (left - minX) * pixelsPerGrid,
            canvas.y + (maxZ - top) * pixelsPerGrid,
            layer.DrawSize.x * pixelsPerGrid,
            layer.DrawSize.y * pixelsPerGrid);
    }

    private void DrawLayer(Layer layer)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(layer.Title + "（" + layer.DefName + " → " + layer.ShaderName + "）", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        Vector2 size = EditorGUILayout.Vector2Field(new GUIContent("画布格数(横×纵)", "Mote 的 drawSize：东西方向 × 南北方向，单位为格。"), layer.DrawSize);
        Vector2 offset = EditorGUILayout.Vector2Field(new GUIContent("局部偏移(瞄准方向, 纵向)", "attachedDrawOffset：X 为瞄准方向偏移（正值为角色前方），Z 为画布纵向偏移；游戏中由 Mote 按瞄准角旋转，本图固定按\"瞄准朝右\"显示。"), layer.Offset);
        EditorGUILayout.EndHorizontal();
        if (size != layer.DrawSize || offset != layer.Offset)
        {
            layer.DrawSize = new Vector2(Mathf.Max(0.1f, size.x), Mathf.Max(0.1f, size.y));
            layer.Offset = offset;
            dirty = true;
        }

        for (int i = 0; i < layer.Colors.Length; i++)
        {
            ColorField field = layer.Colors[i];
            Color value = EditorGUILayout.ColorField(new GUIContent(field.Label, field.Help), layer.ColorValues[i]);
            if (value != layer.ColorValues[i])
            {
                layer.ColorValues[i] = value;
                dirty = true;
            }
        }

        string group = null;
        for (int i = 0; i < layer.Parameters.Length; i++)
        {
            Parameter parameter = layer.Parameters[i];
            if (parameter.Group != group)
            {
                group = parameter.Group;
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(group, EditorStyles.miniBoldLabel);
            }

            float value;
            if (parameter.Toggle)
                value = EditorGUILayout.Toggle(new GUIContent(parameter.Label, parameter.Help), layer.Values[i] > 0.5f) ? 1f : 0f;
            else
                value = EditorGUILayout.Slider(new GUIContent(parameter.Label, parameter.Help), layer.Values[i], parameter.Min, parameter.Max);
            if (!Mathf.Approximately(value, layer.Values[i]))
            {
                layer.Values[i] = value;
                dirty = true;
            }
        }
        ApplyLayer(layer);
    }

    private void ReloadXml()
    {
        ready = false;
        dirty = false;
        error = null;
        status = null;
        Release();
        try
        {
            loadedXml = File.ReadAllText(XmlPath, Encoding.UTF8);
            XDocument document = XDocument.Parse(loadedXml, LoadOptions.PreserveWhitespace);
            layers.Clear();
            layers.Add(ReadLayer(document, WindDefName, "主体层（风扫烟雾，随瞄准方向定向）", WindShaderAssetPath, "Trk/BowOfDeathAimWind", WindParameters, WindColors, new Color(1f, 0.85f, 0.35f, 0.9f)));
            layers.Add(ReadLayer(document, ChargeDefName, "扩散层（弓头向身后发散）", ChargeShaderAssetPath, "Trk/BowOfDeathAimCharge", ChargeParameters, ChargeColors, new Color(1f, 0.45f, 0.35f, 0.9f)));
            baseSeconds = 0f;
            realSeconds = 0f;
            previous = EditorApplication.timeSinceStartup;
            ApplyClock();
            ready = true;
            status = "已按 XML 读取两层参数与画布；保存只写 shaderParameters、drawSize 和 attachedDrawOffset。";
        }
        catch (Exception exception)
        {
            Release();
            error = "读取失败：" + exception.Message;
        }
        Repaint();
    }

    private static Layer ReadLayer(XDocument document, string defName, string title, string shaderAssetPath, string shaderName,
        Parameter[] parameters, ColorField[] colors, Color rectColor)
    {
        Layer layer = new Layer
        {
            DefName = defName,
            Title = title,
            ShaderAssetPath = shaderAssetPath,
            ShaderName = shaderName,
            Parameters = parameters,
            Colors = colors,
            RectColor = rectColor
        };

        XElement def = FindDef(document, "ThingDef", defName);
        XElement graphic = Required(def, "graphicData");
        XElement shaderType = Required(graphic, "shaderType");
        XElement parametersNode = Required(graphic, "shaderParameters");
        string texturePath = Required(graphic, "texPath").Value;
        layer.TexturePath = ModRoot + "/Textures/" + texturePath + ".png";
        layer.DrawSize = ParsePair(Required(graphic, "drawSize").Value, defName + " drawSize");
        layer.Offset = ParseOffset(Required(Required(def, "mote"), "attachedDrawOffset").Value, defName + " attachedDrawOffset");

        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderAssetPath);
        if (shader == null || shader.name != shaderName || ShaderUtil.ShaderHasError(shader))
            throw new InvalidDataException("Shader 缺失、名称不匹配或存在编译错误：" + shaderAssetPath);
        ValidateShaderContract(shader, parameters, colors);
        ValidateXmlParameterNames(parametersNode, parameters, colors, shaderType.Value);

        layer.Values = parameters.Select(p => Parse(Required(parametersNode, p.Name).Value, p.Name)).ToArray();
        layer.ColorValues = colors.Select(c => ParseColor(Required(parametersNode, c.Name).Value)).ToArray();
        for (int i = 0; i < layer.Values.Length; i++)
        {
            Parameter parameter = parameters[i];
            if (layer.Values[i] < parameter.Min || layer.Values[i] > parameter.Max)
                throw new InvalidDataException(parameter.Name + " 超出允许范围 [" + F(parameter.Min) + "," + F(parameter.Max) + "]。");
        }

        layer.Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        layer.Texture = LoadTexture(layer.TexturePath);
        layer.Material.mainTexture = layer.Texture;
        if (layer.Material.HasProperty("_StartTex"))
        {
            string startPath = ModRoot + "/Textures/VFX/Bow_of_Death_Aim_Charge_Start_Vfx.png";
            if (!File.Exists(startPath))
                throw new FileNotFoundException("找不到开始态贴图：" + startPath);
            Texture2D startTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            if (!ImageConversion.LoadImage(startTexture, File.ReadAllBytes(startPath), true))
                throw new InvalidDataException("开始态贴图解码失败：" + startPath);
            layer.ExtraTexture = startTexture;
            layer.Material.SetTexture("_StartTex", startTexture);
        }
        ApplyLayer(layer);
        return layer;
    }

    private void ApplyClock()
    {
        for (int i = 0; i < layers.Count; i++)
        {
            Layer layer = layers[i];
            if (layer.Material == null)
                continue;
            layer.Material.SetFloat("_PreviewClockEnabled", 1f);
            layer.Material.SetFloat("_PreviewSeconds", baseSeconds);
        }
    }

    private static void ApplyLayer(Layer layer)
    {
        if (layer.Material == null)
            return;
        for (int i = 0; i < layer.Colors.Length; i++)
            layer.Material.SetVector(layer.Colors[i].Name, layer.ColorValues[i]);
        for (int i = 0; i < layer.Parameters.Length; i++)
            layer.Material.SetFloat(layer.Parameters[i].Name, layer.Values[i]);
    }

    private void SaveXml()
    {
        try
        {
            for (int i = 0; i < layers.Count; i++)
                ValidateLayer(layers[i]);
            EnsureXmlUnchanged();

            XDocument document = XDocument.Parse(loadedXml, LoadOptions.PreserveWhitespace);
            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                XElement def = FindDef(document, "ThingDef", layer.DefName);
                XElement graphic = Required(def, "graphicData");
                XElement parameters = Required(graphic, "shaderParameters");
                ValidateXmlParameterNames(parameters, layer.Parameters, layer.Colors, Required(graphic, "shaderType").Value);
                for (int k = 0; k < layer.Parameters.Length; k++)
                    Required(parameters, layer.Parameters[k].Name).Value = F(layer.Values[k]);
                for (int k = 0; k < layer.Colors.Length; k++)
                    Required(parameters, layer.Colors[k].Name).Value = ColorText(layer.ColorValues[k]);
                Required(graphic, "drawSize").Value = Pair(layer.DrawSize);
                Required(Required(def, "mote"), "attachedDrawOffset").Value = Offset(layer.Offset);
            }

            string result = document.Declaration + Environment.NewLine + document.ToString(SaveOptions.DisableFormatting);
            File.WriteAllText(XmlPath, result, new UTF8Encoding(false));
            loadedXml = result;
            dirty = false;
            error = null;
            status = "已写入两层 shaderParameters、drawSize 与 attachedDrawOffset。";
        }
        catch (Exception exception)
        {
            error = "保存失败：" + exception.Message;
        }
    }

    private void BuildBundle()
    {
        try
        {
            if (dirty)
                throw new InvalidOperationException("存在未保存参数，请先保存 XML。");
            EnsureXmlUnchanged();
            BowOfDeathBundleBuilder.BuildAndDeploy();
            error = null;
            status = "标准包已生成并复制到工作区 MOD。";
        }
        catch (Exception exception)
        {
            error = "打包失败：" + exception.Message;
        }
    }

    private void EnsureXmlUnchanged()
    {
        if (File.ReadAllText(XmlPath, Encoding.UTF8) != loadedXml)
            throw new InvalidOperationException("XML 已被外部修改，请重新读取后再保存或打包。");
    }

    private static void ValidateLayer(Layer layer)
    {
        if (layer.DrawSize.x <= 0f || layer.DrawSize.y <= 0f)
            throw new InvalidDataException(layer.DefName + " 画布必须为正数。");
        for (int i = 0; i < layer.Parameters.Length; i++)
        {
            Parameter parameter = layer.Parameters[i];
            if (float.IsNaN(layer.Values[i]) || float.IsInfinity(layer.Values[i])
                || layer.Values[i] < parameter.Min || layer.Values[i] > parameter.Max
                || (parameter.Toggle && layer.Values[i] != 0f && layer.Values[i] != 1f))
                throw new InvalidDataException(layer.DefName + " 的 " + parameter.Name + " 无效。");
        }
    }

    private static void ValidateShaderContract(Shader shader, Parameter[] parameters, ColorField[] colors)
    {
        HashSet<string> expected = new HashSet<string>(parameters.Select(p => p.Name).Concat(colors.Select(c => c.Name)));
        expected.UnionWith(new[] { "_MainTex", "_Color", "_PreviewClockEnabled", "_PreviewSeconds" });
        HashSet<string> actual = new HashSet<string>();
        for (int i = 0; i < ShaderUtil.GetPropertyCount(shader); i++)
        {
            string name = ShaderUtil.GetPropertyName(shader, i);
            actual.Add(name);
            // 扩散层多一张开始态贴图 _StartTex,只有该层有,不能写进所有层共用的白名单。
            if (name == "_StartTex")
            {
                expected.Add(name);
            }
            Parameter parameter = parameters.FirstOrDefault(p => p.Name == name);
            if (parameter != null && !parameter.Toggle)
            {
                if (ShaderUtil.GetPropertyType(shader, i) != ShaderUtil.ShaderPropertyType.Range
                    || !Mathf.Approximately(ShaderUtil.GetRangeLimits(shader, i, 1), parameter.Min)
                    || !Mathf.Approximately(ShaderUtil.GetRangeLimits(shader, i, 2), parameter.Max))
                    throw new InvalidDataException(name + " 的 Shader 范围与调参窗口不一致。");
            }
        }
        if (!actual.SetEquals(expected))
            throw new InvalidDataException(shader.name + " 属性与调参窗口不一致。缺少：" + string.Join(", ", expected.Except(actual))
                + "；额外：" + string.Join(", ", actual.Except(expected)));
    }

    private static void ValidateXmlParameterNames(XElement parameters, Parameter[] parameterList, ColorField[] colors, string shaderType)
    {
        string[] names = parameters.Elements().Select(e => e.Name.LocalName).ToArray();
        HashSet<string> expected = new HashSet<string>(parameterList.Select(p => p.Name).Concat(colors.Select(c => c.Name)));
        if (names.Length != names.Distinct().Count() || !expected.SetEquals(names))
            throw new InvalidDataException(shaderType + " 的 shaderParameters 存在重复、缺失或未支持的字段。");
    }

    private void Release()
    {
        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i].Material != null)
                DestroyImmediate(layers[i].Material);
            if (layers[i].Texture != null)
                DestroyImmediate(layers[i].Texture);
            if (layers[i].ExtraTexture != null)
                DestroyImmediate(layers[i].ExtraTexture);
            layers[i].Material = null;
            layers[i].Texture = null;
            layers[i].ExtraTexture = null;
        }
    }

    private static Texture2D LoadTexture(string path)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("找不到贴图：" + path);
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            // 与游戏内一致:Verse/ModContentLoader.LoadTextureViaImageConversion 不设置 wrapMode,
            // new Texture2D(...) 的默认值是 Repeat,因此预览也用 Repeat,否则贴图平移时两边表现不同。
            wrapMode = TextureWrapMode.Repeat,
            filterMode = FilterMode.Bilinear
        };
        if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), true))
            throw new InvalidDataException("贴图解码失败：" + path);
        return texture;
    }

    private static void DrawChecker(Rect area)
    {
        const float cell = 12f;
        for (float y = area.y; y < area.yMax; y += cell)
        {
            for (float x = area.x; x < area.xMax; x += cell)
            {
                bool odd = ((int)((x - area.x) / cell) + (int)((y - area.y) / cell)) % 2 == 1;
                EditorGUI.DrawRect(new Rect(x, y, Mathf.Min(cell, area.xMax - x), Mathf.Min(cell, area.yMax - y)),
                    odd ? new Color(0.22f, 0.22f, 0.22f, 1f) : new Color(0.28f, 0.28f, 0.28f, 1f));
            }
        }
    }

    private static void DrawOutline(Rect rect, Color color)
    {
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), color);
        EditorGUI.DrawRect(new Rect(rect.x, rect.y, 1f, rect.height), color);
        EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), color);
    }

    private static XElement FindDef(XDocument document, string kind, string defName)
    {
        XElement def = document.Root.Elements(kind).FirstOrDefault(e => (string)e.Element("defName") == defName);
        if (def == null)
            throw new InvalidDataException("XML 中找不到 " + kind + " " + defName);
        return def;
    }

    private static XElement Required(XElement parent, string name)
    {
        XElement element = parent.Element(name);
        if (element == null)
            throw new InvalidDataException(parent.Name + " 缺少字段 " + name);
        return element;
    }

    private static float Parse(string text, string name)
    {
        float value;
        if (!float.TryParse(text.Trim(), NumberStyles.Float, Invariant, out value) || float.IsNaN(value) || float.IsInfinity(value))
            throw new InvalidDataException(name + " 不是有效数值：" + text);
        return value;
    }

    private static Vector2 ParsePair(string text, string name)
    {
        string[] parts = text.Trim().Trim('(', ')').Split(',');
        if (parts.Length < 2)
            throw new InvalidDataException(name + " 不是二元组：" + text);
        return new Vector2(Parse(parts[0], name), Parse(parts[1], name));
    }

    // attachedDrawOffset 是 (X,0,Z)：X 为瞄准方向偏移，Z 为画布纵向偏移；朝向由 Mote 按瞄准角旋转。
    private static Vector2 ParseOffset(string text, string name)
    {
        string[] parts = text.Trim().Trim('(', ')').Split(',');
        if (parts.Length < 3)
            throw new InvalidDataException(name + " 不是三元组：" + text);
        return new Vector2(Parse(parts[0], name), Parse(parts[2], name));
    }

    private static Color ParseColor(string text)
    {
        string[] parts = text.Trim().Trim('(', ')').Split(',');
        if (parts.Length < 3)
            throw new InvalidDataException("颜色格式错误：" + text);
        float w = parts.Length > 3 ? Parse(parts[3], "alpha") : 1f;
        return new Color(Parse(parts[0], "r"), Parse(parts[1], "g"), Parse(parts[2], "b"), w);
    }

    private static string ColorText(Color color)
    {
        return "(" + F(color.r) + "," + F(color.g) + "," + F(color.b) + "," + F(color.a) + ")";
    }

    private static string Pair(Vector2 value)
    {
        return "(" + F(value.x) + "," + F(value.y) + ")";
    }

    private static string Offset(Vector2 value)
    {
        return "(" + F(value.x) + ",0," + F(value.y) + ")";
    }

    private static string F(float value)
    {
        return value.ToString("0.######", Invariant);
    }
}
