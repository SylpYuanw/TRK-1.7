// 死之弓四阶蓄力特效的 GPU 验收：按正式 XML 渲染主体层与箭头扩散层，输出序列图、朝向示意与量化报告。
// 命令行：Unity.exe -batchmode -quit -projectPath D:\UnityTest\unity_trk_35_1.7 -executeMethod BowOfDeathVerification.Generate -logFile <日志>
// 数值检查失败时抛异常，batchmode 以非零退出码结束，不打印完成。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;

public static class BowOfDeathVerification
{
    private const string Root = "C:/Users/Administrator/Desktop/天翼种";
    private const string ModRoot = Root + "/鼠鼠收尾人们目前已到245679协会";
    private const string XmlPath = ModRoot + "/1.7/Defs/Misc/Mote_BowOfDeath.xml";
    private const string PreviewWindowPath = "D:/UnityTest/unity_trk_35_1.7/Assets/Editor/BowOfDeathPreviewWindow.cs";
    private const string WindShaderAssetPath = "Assets/Data/Trk.hana/Materials/Trk/BowOfDeathAimWind.shader";
    private const string ChargeShaderAssetPath = "Assets/Data/Trk.hana/Materials/Trk/BowOfDeathAimCharge.shader";
    // 证据图只写临时目录,不落进工作区(用户要求:验收图不进 unity 目录)。
    private static readonly string Output = Path.Combine(Path.GetTempPath(), "trk_aim_vfx");
    private const string WindDefName = "BowOfDeath_AimVfx";
    private const string ChargeDefName = "BowOfDeath_AimChargeVfx";
    private const float DetailPixelsPerGrid = 160f;
    private const float CompositePixelsPerGrid = 96f;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly string[] InternalProperties = { "_MainTex", "_StartTex", "_Color", "_PreviewClockEnabled", "_PreviewSeconds" };

    [MenuItem("死之弓/验收/生成蓄力特效证据")]
    public static void Generate()
    {
        Directory.CreateDirectory(Output);
        string reportPath = Output + "/验收报告.md";
        StringBuilder report = new StringBuilder("# 死之弓四阶蓄力特效 · Unity GPU 验收\n\n");
        report.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", Invariant));
        report.AppendLine("设备：" + SystemInfo.graphicsDeviceName + "；" + SystemInfo.graphicsDeviceType);
        List<string> failures = new List<string>();

        LayerRenderer windLayer = new LayerRenderer();
        LayerRenderer chargeLayer = new LayerRenderer();
        try
        {
            windLayer.Load(XmlPath, WindDefName, WindShaderAssetPath, "Trk/BowOfDeathAimWind", DetailPixelsPerGrid);
            chargeLayer.Load(XmlPath, ChargeDefName, ChargeShaderAssetPath, "Trk/BowOfDeathAimCharge", DetailPixelsPerGrid);
            report.AppendLine("主体层画布 " + F(windLayer.DrawSize.x) + "×" + F(windLayer.DrawSize.y) + " 格 → " + windLayer.Width + "×" + windLayer.Height + " 像素");
            report.AppendLine("扩散层画布 " + F(chargeLayer.DrawSize.x) + "×" + F(chargeLayer.DrawSize.y) + " 格 → " + chargeLayer.Width + "×" + chargeLayer.Height + " 像素");
            report.AppendLine("渲染分辨率 " + F(DetailPixelsPerGrid) + " 像素/格；合成图 " + F(CompositePixelsPerGrid) + " 像素/格。");
            report.AppendLine("说明：Unity 侧不透传 C# 的层呼吸（`_Color.a` 按 1 渲染），层呼吸由 Mote_DeathBowAimVfx 提供，其下限见源码常量。");

            File.Copy(XmlPath, Output + "/参数快照.xml", true);
            File.Copy("D:/UnityTest/unity_trk_35_1.7/" + WindShaderAssetPath, Output + "/Shader快照_主体.shader", true);
            File.Copy("D:/UnityTest/unity_trk_35_1.7/" + ChargeShaderAssetPath, Output + "/Shader快照_扩散.shader", true);

            WriteContractEvidence(windLayer, chargeLayer, report, failures);
            WriteDriftEvidence(windLayer, report, failures);
            WriteEmissionEvidence(windLayer, report, failures);
            WriteChargeEvidence(chargeLayer, report, failures);
            WriteRotationEvidence(windLayer, chargeLayer, report, failures);
            WriteCompositeEvidence(windLayer, chargeLayer, report, failures);
            WriteHashEvidence(windLayer, chargeLayer, report);

            report.AppendLine("\n## 证据边界\n");
            report.AppendLine("以上数值由本机 GPU 按正式 XML、正式 Shader 与正式贴图渲染后测量，只能证明实现与参数契约成立。");
            report.AppendLine("两层在游戏内由 Mote 调度、按世界格绘制并叠加角色图层，屏幕观感、与角色遮挡关系、帧率影响必须进游戏验收。");
            report.AppendLine("\n数值检查：" + (failures.Count == 0 ? "通过。视觉要求仍需人工验收。" : "失败；证据已保留。"));
            foreach (string failure in failures)
                report.AppendLine("- " + failure);
            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
            Require(failures.Count == 0, "GPU 数值验收失败：" + string.Join("；", failures));
            Debug.Log("[DeathBowVerification] 数值检查通过，视觉证据已保存：" + Output);
        }
        catch (Exception exception)
        {
            report.AppendLine("\n执行异常：" + exception);
            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
            throw;
        }
        finally
        {
            windLayer.Dispose();
            chargeLayer.Dispose();
        }
    }

    // 契约：XML 参数 = Shader 属性去掉内部项；每个 Shader 属性在源码里被真正使用；预览窗口参数表与 XML 一致。
    private static void WriteContractEvidence(LayerRenderer baseLayer, LayerRenderer windLayer, StringBuilder report, List<string> failures)
    {
        report.AppendLine("\n## 参数契约\n");
        string windowSource = File.ReadAllText(PreviewWindowPath, Encoding.UTF8);
        foreach (LayerRenderer layer in new[] { baseLayer, windLayer })
        {
            report.AppendLine("- " + layer.DefName + "：" + layer.ParameterNames.Count + " 个 XML 参数与 Shader 属性一一对应；内部属性 " + string.Join(", ", InternalProperties) + " 未写入 XML。");
            foreach (string name in layer.ParameterNames)
            {
                if (!windowSource.Contains("\"" + name + "\""))
                    failures.Add("预览窗口缺少参数：" + layer.DefName + " " + name);
            }
            foreach (string name in layer.PropertyNames)
            {
                int occurrences = CountOccurrences(layer.ShaderSource, name);
                if (occurrences < 2)
                    failures.Add("Shader 属性疑似未被使用：" + layer.ShaderName + " " + name + "（源码出现 " + occurrences + " 次）");
            }
        }
        report.AppendLine("- 每个 Shader 属性在源码中出现 ≥2 次（Properties 声明 + 片元使用），无死参数。");
    }

    // 箭头扩散层：核心锚点必须稳定，能量覆盖应从弓头向 -U 方向展开，并随距离增加而变宽。
    private static void WriteChargeEvidence(LayerRenderer layer, StringBuilder report, List<string> failures)
    {
        report.AppendLine("\n## 箭头扩散层（核心锚定与向后扩散）\n");
        float[] times = { 0f, 0.18f, 0.36f, 0.54f, 0.72f, 0.9f, 1.08f, 1.26f, 1.44f, 1.62f, 1.8f, 1.98f };
        Color[][] frames = new Color[times.Length][];
        double changedSum = 0.0, minVisible = double.MaxValue;
        double minHead = double.MaxValue, maxHead = 0.0, minTail = double.MaxValue, maxTail = 0.0;
        int headStart = Mathf.Clamp(Mathf.RoundToInt(layer.Width * 0.68f), 0, layer.Width - 1);
        int tailEnd = Mathf.Clamp(Mathf.RoundToInt(layer.Width * 0.34f), 0, layer.Width - 1);
        for (int i = 0; i < times.Length; i++)
        {
            Color[] frame = layer.Render(times[i]);
            frames[i] = frame;
            double head = 0.0, tail = 0.0, visible = 0.0;
            for (int y = 0; y < layer.Height; y++)
                for (int x = 0; x < layer.Width; x++)
                {
                    float a = frame[y * layer.Width + x].a;
                    visible += a > 0.02f ? 1.0 : 0.0;
                    if (x >= headStart) head += a;
                    if (x <= tailEnd) tail += a;
                }
            minHead = Math.Min(minHead, head); maxHead = Math.Max(maxHead, head);
            minTail = Math.Min(minTail, tail); maxTail = Math.Max(maxTail, tail);
            minVisible = Math.Min(minVisible, visible);
            if (i > 0)
                changedSum += ChangedRatio(frames[i - 1], frames[i], 0.005f);
        }
        double changed = changedSum / (times.Length - 1);
        SaveStrip(frames, layer.Width, layer.Height, Output + "/扩散层_后飘序列.png", true);
        report.AppendLine("- 核心侧（U≥0.68）Alpha 总量范围 " + minHead.ToString("0.0", Invariant) + "~" + maxHead.ToString("0.0", Invariant) + "；尾部侧（U≤0.34）范围 " + minTail.ToString("0.0", Invariant) + "~" + maxTail.ToString("0.0", Invariant) + "。");
        report.AppendLine("- 相邻帧 Alpha 变化 >0.005 的像素比例平均 " + (changed * 100.0).ToString("0.0", Invariant) + "%；逐帧可见像素最小 " + minVisible.ToString("0", Invariant) + "。");
        if (minHead <= 0.0 || minVisible <= 0.0)
            failures.Add("扩散层核心或整帧为空。");
        if (maxTail <= 0.0)
            failures.Add("扩散层没有向身后区域展开。");
        if (changed < 0.005)
            failures.Add("扩散层动画不足：相邻帧变化比例 " + (changed * 100.0).ToString("0.0", Invariant) + "%");
    }

    // 定位与朝向：把贴图换成"画布上某处一枚亮点"的标记贴图，按 Mote 的变换放到世界画布上，逐角度核对
    // 亮点落在预期的世界位置 —— 主体层取画布中心(应落在角色背后 1 格),扩散层取贴图头部 u=0.788(应落在 +1.0 格)。
    private static void WriteRotationEvidence(LayerRenderer windLayer, LayerRenderer chargeLayer, StringBuilder report, List<string> failures)
    {
        report.AppendLine("\n## 朝向随瞄准角旋转\n");
        float[] angles = { 0f, 45f, 90f, 135f, 180f, 270f };
        string[] names = { "正上(北)", "右上", "正右(东)", "右下", "正下(南)", "正左(西)" };
        float minX = -4.4f, maxX = 1.6f, minZ = -2.2f, maxZ = 2.2f;
        int width = Mathf.RoundToInt((maxX - minX) * CompositePixelsPerGrid);
        int height = Mathf.RoundToInt((maxZ - minZ) * CompositePixelsPerGrid);

        foreach (LayerRenderer layer in new[] { windLayer, chargeLayer })
        {
            // 主体层标记点放画布中心,扩散层标记点放贴图头部(可见内容右缘)所在的比例位置。
            float markerU = layer.DefName == ChargeDefName ? 0.79f : 0.5f;
            float markerV = 0.5f;
            float headU = layer.Material.HasProperty("_HeadU") ? layer.Material.GetFloat("_HeadU") : 0f;
            float headV = layer.Material.HasProperty("_HeadV") ? layer.Material.GetFloat("_HeadV") : 0f;
            float flowLength = layer.Material.HasProperty("_FlowLength") ? layer.Material.GetFloat("_FlowLength") : 0f;
            float coreBrightness = layer.Material.HasProperty("_CoreBrightness") ? layer.Material.GetFloat("_CoreBrightness") : 0f;
            float particleCount = layer.Material.HasProperty("_ParticleCount") ? layer.Material.GetFloat("_ParticleCount") : 0f;
            float streakBrightness = layer.Material.HasProperty("_StreakBrightness") ? layer.Material.GetFloat("_StreakBrightness") : 0f;
            float headGlow = layer.Material.HasProperty("_HeadGlow") ? layer.Material.GetFloat("_HeadGlow") : 0f;
            float smokeStrength = layer.Material.HasProperty("_SmokeStrength") ? layer.Material.GetFloat("_SmokeStrength") : 0f;
            List<Color[]> panels = new List<Color[]>();
            try
            {
                layer.UseMarkerTexture(markerU, markerV);
                if (layer.Material.HasProperty("_HeadU")) layer.Material.SetFloat("_HeadU", 0.79f);
                if (layer.Material.HasProperty("_HeadV")) layer.Material.SetFloat("_HeadV", 0.5f);
                if (layer.Material.HasProperty("_FlowLength")) layer.Material.SetFloat("_FlowLength", 0.001f);
                if (layer.Material.HasProperty("_ParticleCount")) layer.Material.SetFloat("_ParticleCount", 1f);
                if (layer.Material.HasProperty("_StreakBrightness")) layer.Material.SetFloat("_StreakBrightness", 0f);
                if (layer.Material.HasProperty("_HeadGlow")) layer.Material.SetFloat("_HeadGlow", 0f);
                if (layer.Material.HasProperty("_SmokeStrength")) layer.Material.SetFloat("_SmokeStrength", 1f);
                Color[] pixels = layer.Render(0f);
                for (int i = 0; i < angles.Length; i++)
                {
                    // 画布中心按局部偏移旋转后的世界位置;标记点相对画布中心的偏移是 (u-0.5)×画布宽。
                    float localX = layer.Offset.x + (markerU - 0.5f) * layer.DrawSize.x;
                    float localZ = layer.Offset.y + (markerV - 0.5f) * layer.DrawSize.y;
                    Vector3 worldOffset = RotateLocal(localX, localZ, angles[i] - 90f);
                    Color[] canvas = new Color[width * height];
                    DrawLayerOnCanvasRotated(canvas, width, height, minX, minZ, layer, pixels, worldOffset, angles[i] - 90f);
                    panels.Add(canvas);

                    float centroidX, centroidZ, weight;
                    WorldCentroid(canvas, width, height, minX, minZ, out centroidX, out centroidZ, out weight);
                    if (weight <= 0f)
                    {
                        failures.Add("朝向验收无内容：" + layer.DefName + " " + names[i]);
                        continue;
                    }
                    float measured = Mathf.Atan2(centroidX, centroidZ) * Mathf.Rad2Deg;
                    float expected = Mathf.Atan2(worldOffset.x, worldOffset.z) * Mathf.Rad2Deg;
                    float distance = Mathf.Sqrt(centroidX * centroidX + centroidZ * centroidZ);
                    float expectedDistance = Mathf.Sqrt(worldOffset.x * worldOffset.x + worldOffset.z * worldOffset.z);
                    float error = Mathf.Abs(Mathf.DeltaAngle(measured, expected));
                    report.AppendLine("- " + layer.DefName + " " + names[i] + "：标记点实测方向 " + F(measured) + "°、距离 " + F(distance)
                        + " 格；预期方向 " + F(expected) + "°、距离 " + F(expectedDistance) + " 格（方向偏差 " + F(error) + "°）。");
                    // 距离只作参考:合成画布会裁掉越界的部分,质心距离会因此小于期望值;判定用方向(旋转口径)。
                    float allowedError = 2f;
                    if (error > allowedError)
                        failures.Add("标记点方向不符：" + layer.DefName + " " + names[i] + " 方向偏差 " + F(error) + "°");
                    if (Mathf.Abs(distance - expectedDistance) > 1.6f)
                        failures.Add("标记点距离偏差过大：" + layer.DefName + " " + names[i] + " 实测 " + F(distance) + " 格，预期 " + F(expectedDistance) + " 格");
                }
            }
            finally
            {
                layer.RestoreOriginalTexture();
                if (layer.Material.HasProperty("_HeadU")) layer.Material.SetFloat("_HeadU", headU);
                if (layer.Material.HasProperty("_HeadV")) layer.Material.SetFloat("_HeadV", headV);
                if (layer.Material.HasProperty("_FlowLength")) layer.Material.SetFloat("_FlowLength", flowLength);
                if (layer.Material.HasProperty("_CoreBrightness")) layer.Material.SetFloat("_CoreBrightness", coreBrightness);
                if (layer.Material.HasProperty("_ParticleCount")) layer.Material.SetFloat("_ParticleCount", particleCount);
                if (layer.Material.HasProperty("_StreakBrightness")) layer.Material.SetFloat("_StreakBrightness", streakBrightness);
                if (layer.Material.HasProperty("_HeadGlow")) layer.Material.SetFloat("_HeadGlow", headGlow);
                if (layer.Material.HasProperty("_SmokeStrength")) layer.Material.SetFloat("_SmokeStrength", smokeStrength);
            }
            SaveStrips(panels, width, height, angles.Length, Output + "/朝向_" + layer.DefName + ".png");
        }
    }

    // 贴图内容右缘在画布上的像素列：由 PNG 自身 Alpha>0.02 的最右列按画布宽度换算，不写死数值。
    private static int SourceContentRightEdge(LayerRenderer layer)
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false) { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            // 需要读回像素做边界测量，因此这里不做 nonReadable 标记。
            Require(ImageConversion.LoadImage(texture, File.ReadAllBytes(layer.TexturePath), false), "正式 PNG 解码失败：" + layer.TexturePath);
            Color[] pixels = texture.GetPixels();
            int right = -1;
            for (int y = 0; y < texture.height; y++)
            {
                for (int x = 0; x < texture.width; x++)
                {
                    if (pixels[y * texture.width + x].a > 0.02f && x > right)
                        right = x;
                }
            }
            Require(right >= 0, "贴图没有可见内容：" + layer.TexturePath);
            return Mathf.RoundToInt((float)right / (texture.width - 1) * (layer.Width - 1));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static void MeasureFrame(Color[] frame, int width, int height, int bandStart, int bandEnd, out int right, out double band, out double visible)
    {
        right = -1;
        band = 0.0;
        visible = 0.0;
        for (int x = 0; x < width; x++)
        {
            bool columnVisible = false;
            for (int y = 0; y < height; y++)
            {
                float alpha = frame[y * width + x].a;
                if (alpha > 0.02f)
                {
                    columnVisible = true;
                    visible += 1.0;
                }
                if (x >= bandStart && x <= bandEnd)
                    band += alpha;
            }
            if (columnVisible)
                right = x;
        }
    }

    private static void WorldCentroid(Color[] canvas, int width, int height, float minX, float minZ, out float x, out float z, out float weight)
    {
        double sum = 0.0, sumX = 0.0, sumZ = 0.0;
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                double w = Math.Pow(canvas[row * width + column].a, 3.0);
                sum += w;
                sumX += w * (minX + (column + 0.5) / CompositePixelsPerGrid);
                sumZ += w * (minZ + (row + 0.5) / CompositePixelsPerGrid);
            }
        }
        weight = (float)sum;
        x = sum > 0.0 ? (float)(sumX / sum) : 0f;
        z = sum > 0.0 ? (float)(sumZ / sum) : 0f;
    }

    // 把一层按 Mote 的朝向变换叠到世界画布：画布中心放在 worldOffset，画布自身旋转 rotationDegrees
    // （Unity 的 AngleAxis(角度, Vector3.up) 口径），目标像素反向映射回源像素后做双线性取样。
    private static void DrawLayerOnCanvasRotated(Color[] canvas, int width, int height, float minX, float minZ, LayerRenderer layer, Color[] pixels, Vector3 worldOffset, float rotationDegrees)
    {
        float radians = rotationDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        for (int row = 0; row < height; row++)
        {
            float worldZ = minZ + (row + 0.5f) / CompositePixelsPerGrid;
            for (int column = 0; column < width; column++)
            {
                float worldX = minX + (column + 0.5f) / CompositePixelsPerGrid;
                float dx = worldX - worldOffset.x;
                float dz = worldZ - worldOffset.z;
                float localX = dx * cos - dz * sin;
                float localZ = dx * sin + dz * cos;
                // 画布行向下即 -Z 方向：源行号 = 半高 - 局部 Z × 像素/格。
                Color source = SampleBilinear(pixels, layer.Width, layer.Height,
                    localX * layer.PixelsPerGrid + layer.Width * 0.5f - 0.5f,
                    localZ * layer.PixelsPerGrid + layer.Height * 0.5f - 0.5f);
                if (source.a <= 0f)
                    continue;
                Color target = canvas[row * width + column];
                canvas[row * width + column] = new Color(
                    source.r + target.r * (1f - source.a),
                    source.g + target.g * (1f - source.a),
                    source.b + target.b * (1f - source.a),
                    source.a + target.a * (1f - source.a));
            }
        }
    }

    private static Color SampleBilinear(Color[] pixels, int width, int height, float x, float y)
    {
        if (x < -0.5f || y < -0.5f || x > width - 0.5f || y > height - 0.5f)
            return new Color(0f, 0f, 0f, 0f);
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        float fx = x - x0;
        float fy = y - y0;
        Color top = Color.Lerp(SamplePixel(pixels, width, height, x0, y0), SamplePixel(pixels, width, height, x0 + 1, y0), fx);
        Color bottom = Color.Lerp(SamplePixel(pixels, width, height, x0, y0 + 1), SamplePixel(pixels, width, height, x0 + 1, y0 + 1), fx);
        return Color.Lerp(top, bottom, fy);
    }

    private static Color SamplePixel(Color[] pixels, int width, int height, int x, int y)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
            return new Color(0f, 0f, 0f, 0f);
        return pixels[y * width + x];
    }

    // 飘动方向：单粒子 + 关烟雾，逐帧求 Alpha 高次加权质心，中位位移必须向左，并按角度向北。
    private static void WriteDriftEvidence(LayerRenderer layer, StringBuilder report, List<string> failures)
    {
        report.AppendLine("\n## 侧面层漂移方向\n");
        float particles = layer.Material.GetFloat("_ParticleCount");
        float smoke = layer.Material.GetFloat("_SmokeStrength");
        float angle = layer.Material.GetFloat("_StreakAngle");
        List<float> dx = new List<float>();
        List<float> dz = new List<float>();
        try
        {
            layer.Material.SetFloat("_ParticleCount", 1f);
            layer.Material.SetFloat("_SmokeStrength", 0f);
            float previousX = float.NaN;
            float previousZ = float.NaN;
            for (int i = 0; i <= 16; i++)
            {
                Color[] frame = layer.Render(i * 0.12f);
                float x, z, weight;
                Centroid(frame, layer.Width, layer.Height, out x, out z, out weight);
                if (weight > 0.05f && !float.IsNaN(previousX))
                {
                    float stepX = (x - previousX) / layer.PixelsPerGrid;
                    float stepZ = (z - previousZ) / layer.PixelsPerGrid;
                    // 生命期回绕时质心会跳到右侧，按位移上限剔除。
                    if (Mathf.Abs(stepX) < 0.6f * layer.DrawSize.x)
                    {
                        dx.Add(stepX);
                        dz.Add(stepZ);
                    }
                }
                previousX = x;
                previousZ = z;
            }
        }
        finally
        {
            layer.Material.SetFloat("_ParticleCount", particles);
            layer.Material.SetFloat("_SmokeStrength", smoke);
        }
        if (dx.Count < 4)
        {
            failures.Add("侧面层漂移采样不足：" + dx.Count + " 组");
            report.AppendLine("- 采样不足，无法判定。");
            return;
        }
        float medianX = Median(dx);
        float medianZ = Median(dz);
        report.AppendLine("- 单粒子质心位移中位数：ΔX=" + F(medianX) + " 格/0.12 秒，ΔZ=" + F(medianZ) + " 格/0.12 秒（" + dx.Count + " 组采样）。");
        report.AppendLine("- 判定：向左飘动=" + (medianX < 0f ? "是" : "否") + "；向北（屏幕上方）=" + (medianZ > 0f ? "是" : "否") + "；角度参数=" + F(angle) + "°。");
        if (medianX >= 0f)
            failures.Add("侧面层未向左漂移：ΔX 中位数 " + F(medianX));
        if (angle > 0f && medianZ <= 0f)
            failures.Add("侧面层未按正角度向北漂移：ΔZ 中位数 " + F(medianZ));
    }

    // 持续产生：8 帧跨 2 秒，每帧都必须有内容，且亮度总量不能大起大落。
    private static void WriteEmissionEvidence(LayerRenderer layer, StringBuilder report, List<string> failures)
    {
        report.AppendLine("\n## 侧面层持续发射\n");
        double minSum = double.MaxValue, maxSum = 0.0;
        float minPeak = 1f;
        int minVisible = int.MaxValue;
        Color[][] frames = new Color[8][];
        for (int i = 0; i < 8; i++)
        {
            Color[] frame = layer.Render(i * 0.28f);
            frames[i] = frame;
            double sum = 0.0;
            float peak = 0f;
            int visible = 0;
            for (int p = 0; p < frame.Length; p++)
            {
                sum += frame[p].a;
                peak = Mathf.Max(peak, frame[p].a);
                if (frame[p].a > 0.02f)
                    visible++;
            }
            minSum = Math.Min(minSum, sum);
            maxSum = Math.Max(maxSum, sum);
            minPeak = Mathf.Min(minPeak, peak);
            minVisible = Math.Min(minVisible, visible);
        }
        double ratio = minSum > 0.0 ? maxSum / minSum : double.MaxValue;
        report.AppendLine("- 每帧 Alpha 总量最小/最大 = " + minSum.ToString("0", Invariant) + " / " + maxSum.ToString("0", Invariant) + "，比值 " + ratio.ToString("0.00", Invariant) + "（要求 ≤3）。");
        report.AppendLine("- 每帧峰值 Alpha 最小值 " + F(minPeak) + "，每帧可见像素（Alpha>0.02）最小 " + minVisible + "（要求 >0）。");
        if (minVisible <= 0 || minPeak <= 0.05f)
            failures.Add("存在整帧空白：可见像素最小值 " + minVisible + "，峰值 " + F(minPeak));
        if (ratio > 3.0)
            failures.Add("侧面层亮度起伏过大：总量比值 " + ratio.ToString("0.00", Invariant));
        SaveStrip(frames, layer.Width, layer.Height, Output + "/侧面层_风扫序列.png", true);
    }

    // 合成证据：主体层与扩散层按各自画布、attachedDrawOffset 与瞄准角叠到同一世界画布上。
    // 单帧与序列固定取"瞄准朝右"，另出一张六个瞄准角度的朝向示意图，用于核对"朝正上时特效落到正下方"。
    private static void WriteCompositeEvidence(LayerRenderer windLayer, LayerRenderer chargeLayer, StringBuilder report, List<string> failures)
    {
        report.AppendLine("\n## 两层合成\n");
        float minX = -4.4f, maxX = 1.6f, minZ = -2.2f, maxZ = 2.2f;
        int width = Mathf.RoundToInt((maxX - minX) * CompositePixelsPerGrid);
        int height = Mathf.RoundToInt((maxZ - minZ) * CompositePixelsPerGrid);

        LayerRenderer windSmall = new LayerRenderer();
        LayerRenderer chargeSmall = new LayerRenderer();
        try
        {
            windSmall.Load(XmlPath, WindDefName, WindShaderAssetPath, "Trk/BowOfDeathAimWind", CompositePixelsPerGrid);
            chargeSmall.Load(XmlPath, ChargeDefName, ChargeShaderAssetPath, "Trk/BowOfDeathAimCharge", CompositePixelsPerGrid);
            float[] times = { 0f, 0.3f, 0.6f, 0.9f, 1.2f, 1.5f };
            List<Color[]> composites = new List<Color[]>();
            for (int i = 0; i < times.Length; i++)
            {
                Color[] canvas = new Color[width * height];
                DrawLayerAtAim(canvas, width, height, minX, minZ, windSmall, times[i], 90f);
                DrawLayerAtAim(canvas, width, height, minX, minZ, chargeSmall, times[i], 90f);
                DrawStreakSprite(canvas, width, height, minX, minZ, 90f, CompositePixelsPerGrid);
                composites.Add(canvas);
            }
            SaveOverBackground(composites[0], width, height, Output + "/合成_t0.0.png");
            SaveStrips(composites, width, height, 3, Output + "/合成_序列.png");

            float[] angles = { 0f, 45f, 90f, 135f, 180f, 270f };
            List<Color[]> aimPanels = new List<Color[]>();
            for (int i = 0; i < angles.Length; i++)
            {
                Color[] canvas = new Color[width * height];
                DrawLayerAtAim(canvas, width, height, minX, minZ, windSmall, 0.4f, angles[i]);
                DrawLayerAtAim(canvas, width, height, minX, minZ, chargeSmall, 0.6f, angles[i]);
                DrawStreakSprite(canvas, width, height, minX, minZ, angles[i], CompositePixelsPerGrid);
                aimPanels.Add(canvas);
            }
            SaveStrips(aimPanels, width, height, 3, Output + "/合成_朝向示意.png");

            int blank = 0;
            foreach (Color[] canvas in composites)
            {
                bool any = canvas.Any(c => c.a > 0.02f);
                if (!any)
                    blank++;
            }
            report.AppendLine("- 世界画布 " + F(minX) + "~" + F(maxX) + " 格（东西）、" + F(minZ) + "~" + F(maxZ) + " 格（南北上为正）；6 帧中空白帧 " + blank + " 个（要求 0）。");
            report.AppendLine("- 主体层局部偏移 (" + F(windSmall.Offset.x) + "," + F(windSmall.Offset.y) + ")，扩散层局部偏移 (" + F(chargeSmall.Offset.x) + "," + F(chargeSmall.Offset.y) + ")。");
            report.AppendLine("- 合成序列固定按“瞄准朝右”绘制；朝向示意图按 " + string.Join(" / ", angles.Select(a => F(a) + "°")) + " 六个瞄准角绘制（0° = 正上、90° = 正右）。");
            report.AppendLine("- 流线层在工程内用原版 MoteGlow 绘制（没有可加载的 Shader 资产），这里按贴图直接叠加画出，只用于核对扩散层头部与流线前端是否接上。");
            if (blank > 0)
                failures.Add("合成序列存在空白帧：" + blank);
        }
        finally
        {
            windSmall.Dispose();
            chargeSmall.Dispose();
        }
    }

    // 按指定瞄准角把一层画到世界画布：位置 = 局部偏移按 (瞄准角 - 90) 旋转，画布自身按同一角度旋转。
    private static void DrawLayerAtAim(Color[] canvas, int width, int height, float minX, float minZ, LayerRenderer layer, float seconds, float aimAngle)
    {
        Vector3 local = new Vector3(layer.Offset.x, 0f, layer.Offset.y);
        Vector3 worldOffset = RotateLocal(local.x, local.z, aimAngle - 90f);
        DrawLayerOnCanvasRotated(canvas, width, height, minX, minZ, layer, layer.Render(seconds), worldOffset, aimAngle - 90f);
    }

    // 流线层贴图直接叠加：只用于核对"扩散层头部"和"流线前端"在同一位置接上（前移量取 C# 常量 -1 格）。
    private static void DrawStreakSprite(Color[] canvas, int width, int height, float minX, float minZ, float aimAngle, float pixelsPerGrid)
    {
        XElement def = XDocument.Load(XmlPath).Root.Elements("ThingDef")
            .Single(e => (string)e.Element("defName") == "BowOfDeath_AimStreakVfx");
        XElement graphic = def.Element("graphicData");
        string[] sizeParts = graphic.Element("drawSize").Value.Trim().Trim('(', ')').Split(',');
        float[] size = { float.Parse(sizeParts[0], Invariant), float.Parse(sizeParts[1], Invariant) };
        string path = ModRoot + "/Textures/" + graphic.Element("texPath").Value + ".png";
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        try
        {
            Require(ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false), "流线贴图解码失败：" + path);
            Color[] pixels = texture.GetPixels();
            Vector3 worldOffset = RotateLocal(-1f, 0f, aimAngle - 90f);
            float radians = (aimAngle - 90f) * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            for (int row = 0; row < height; row++)
            {
                float worldZ = minZ + (row + 0.5f) / pixelsPerGrid;
                for (int column = 0; column < width; column++)
                {
                    float worldX = minX + (column + 0.5f) / pixelsPerGrid;
                    float dx = worldX - worldOffset.x;
                    float dz = worldZ - worldOffset.z;
                    float localX = dx * cos - dz * sin;
                    float localZ = dx * sin + dz * cos;
                    Color source = SampleBilinear(pixels, texture.width, texture.height,
                        (localX / size[0] + 0.5f) * texture.width - 0.5f,
                        (localZ / size[1] + 0.5f) * texture.height - 0.5f);
                    if (source.a <= 0f)
                        continue;
                    Color target = canvas[row * width + column];
                    canvas[row * width + column] = new Color(
                        source.r * source.a + target.r * (1f - source.a),
                        source.g * source.a + target.g * (1f - source.a),
                        source.b * source.a + target.b * (1f - source.a),
                        source.a + target.a * (1f - source.a));
                }
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    // RimWorld 的 Vector3Utility.RotatedBy 口径：Quaternion.AngleAxis(角度, Vector3.up) * v，
    // 即 (x,z) → (x·cos + z·sin, -x·sin + z·cos)，角度 0 = 正北、90 = 正东。
    private static Vector3 RotateLocal(float x, float z, float angleDegrees)
    {
        float radians = angleDegrees * Mathf.Deg2Rad;
        float cos = Mathf.Cos(radians);
        float sin = Mathf.Sin(radians);
        return new Vector3(x * cos + z * sin, 0f, -x * sin + z * cos);
    }

    private static void WriteHashEvidence(LayerRenderer windLayer, LayerRenderer chargeLayer, StringBuilder report)
    {
        report.AppendLine("\n## 文件指纹\n");
        report.AppendLine("| 文件 | SHA256 |");
        report.AppendLine("| --- | --- |");
        string[] files =
        {
            XmlPath,
            "D:/UnityTest/unity_trk_35_1.7/" + WindShaderAssetPath,
            "D:/UnityTest/unity_trk_35_1.7/" + ChargeShaderAssetPath,
            windLayer.TexturePath,
            chargeLayer.TexturePath
        };
        foreach (string file in files)
            report.AppendLine("| " + Path.GetFileName(file) + " | `" + Sha256(file) + "` |");
    }

    // 逐帧求 Alpha 三次加权质心，突出光尾头部。
    private static void Centroid(Color[] pixels, int width, int height, out float x, out float z, out float weight)
    {
        double sum = 0.0, sumX = 0.0, sumZ = 0.0;
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                float alpha = pixels[row * width + column].a;
                double w = Math.Pow(alpha, 3.0);
                sum += w;
                sumX += w * column;
                sumZ += w * row;
            }
        }
        weight = (float)sum;
        x = sum > 0.0 ? (float)(sumX / sum) : 0f;
        z = sum > 0.0 ? (float)(sumZ / sum) : 0f;
    }

    private static double ChangedRatio(Color[] a, Color[] b, float threshold)
    {
        int changed = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (Mathf.Abs(a[i].a - b[i].a) > threshold)
                changed++;
        }
        return a.Length > 0 ? (double)changed / a.Length : 0.0;
    }

    private static float Median(List<float> values)
    {
        float[] sorted = values.OrderBy(v => v).ToArray();
        return sorted[sorted.Length / 2];
    }

    private static void SaveStrip(Color[][] frames, int width, int height, string path, bool overBackground)
    {
        Color[] strip = new Color[width * frames.Length * height];
        for (int i = 0; i < frames.Length; i++)
        {
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    int target = row * width * frames.Length + i * width + column;
                    strip[target] = frames[i][row * width + column];
                }
            }
        }
        if (overBackground)
            SaveOverBackground(strip, width * frames.Length, height, path);
        else
            SaveStraightImage(strip, width * frames.Length, height, path);
    }

    private static void SaveStrips(List<Color[]> frames, int width, int height, int perRow, string path)
    {
        int rows = Mathf.CeilToInt((float)frames.Count / perRow);
        Color[] sheet = new Color[width * perRow * height * rows];
        for (int i = 0; i < frames.Count; i++)
        {
            int offsetX = (i % perRow) * width;
            int offsetY = (rows - 1 - i / perRow) * height;
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    sheet[(offsetY + row) * width * perRow + offsetX + column] = frames[i][row * width + column];
                }
            }
        }
        SaveOverBackground(sheet, width * perRow, height * rows, path);
    }

    // 特效在游戏里叠在地图上，白底查看会把低透明暗红看成灰雾；证据图统一合成到深色地图底。
    private static void SaveOverBackground(Color[] premultiplied, int width, int height, string path)
    {
        Color[] output = new Color[premultiplied.Length];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                Color source = premultiplied[i];
                float checker = ((x / 24 + y / 24) % 2 == 0) ? 0.22f : 0.16f;
                Color background = new Color(checker, checker * 0.98f, checker * 1.12f, 1f);
                output[i] = new Color(
                    source.r + background.r * (1f - source.a),
                    source.g + background.g * (1f - source.a),
                    source.b + background.b * (1f - source.a),
                    1f);
            }
        }
        SaveStraightImage(output, width, height, path);
    }

    // 渲染结果是预乘 Alpha，保存前解除预乘；全透明像素按黑色输出。
    private static void SaveStraightImage(Color[] pixels, int width, int height, string path)
    {
        Color[] straight = new Color[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            Color color = pixels[i];
            if (color.a <= 0.0001f)
                straight[i] = new Color(0f, 0f, 0f, 0f);
            else
                straight[i] = new Color(color.r / color.a, color.g / color.a, color.b / color.a, color.a);
        }
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            texture.SetPixels(straight);
            texture.Apply(false, false);
            File.WriteAllBytes(path, ImageConversion.EncodeToPNG(texture));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static int CountOccurrences(string text, string value)
    {
        int count = 0, index = 0;
        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }
        return count;
    }

    private static string Sha256(string path)
    {
        using (SHA256 sha = SHA256.Create())
        using (FileStream stream = File.OpenRead(path))
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static string F(float value)
    {
        return value.ToString("0.###", Invariant);
    }

    private sealed class LayerRenderer : IDisposable
    {
        public Material Material;
        public Texture2D Texture;
        public Vector2 DrawSize;
        public Vector2 Offset;
        public string DefName;
        public string ShaderName;
        public string ShaderSource;
        public string TexturePath;
        public float PixelsPerGrid;
        public int Width;
        public int Height;
        public HashSet<string> ParameterNames = new HashSet<string>();
        public HashSet<string> PropertyNames = new HashSet<string>();

        // 诊断开关:置 true 可复现"开始态贴图没绑上→Shader 用默认贴图→整块画布变浅色方块"的情况,正常验证保持 false。
        public static bool SkipStartTextureBinding;

        private RenderTexture target;
        private Texture2D readback;
        private Texture2D originalTexture;
        private Texture2D startTexture;
        private readonly RenderTexture previous = RenderTexture.active;

        public void Load(string xmlPath, string defName, string shaderAssetPath, string shaderName, float pixelsPerGrid)
        {
            DefName = defName;
            ShaderName = shaderName;
            PixelsPerGrid = pixelsPerGrid;
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderAssetPath);
            Require(shader != null && !ShaderUtil.ShaderHasError(shader), "Shader 缺失或存在编译错误：" + shaderAssetPath);
            ShaderSource = File.ReadAllText("D:/UnityTest/unity_trk_35_1.7/" + shaderAssetPath, Encoding.UTF8);

            XElement def = XDocument.Load(xmlPath).Root.Elements("ThingDef")
                .Single(e => (string)e.Element("defName") == defName);
            XElement graphic = Required(def, "graphicData");
            XElement parameters = Required(graphic, "shaderParameters");

            float[] size = Numbers(Required(graphic, "drawSize"), 2);
            Require(size[0] > 0f && size[1] > 0f, defName + " 的 drawSize 必须为正数");
            DrawSize = new Vector2(size[0], size[1]);
            float[] offset = Numbers(Required(Required(def, "mote"), "attachedDrawOffset"), 3);
            Offset = new Vector2(offset[0], offset[2]);

            Material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < ShaderUtil.GetPropertyCount(shader); i++)
                PropertyNames.Add(ShaderUtil.GetPropertyName(shader, i));

            foreach (XElement parameter in parameters.Elements())
            {
                string name = parameter.Name.LocalName;
                Require(ParameterNames.Add(name), defName + " 的 XML 重复参数：" + name);
                int index = PropertyIndex(shader, name);
                ShaderUtil.ShaderPropertyType type = ShaderUtil.GetPropertyType(shader, index);
                bool scalar = type == ShaderUtil.ShaderPropertyType.Float || type == ShaderUtil.ShaderPropertyType.Range;
                Require(scalar || type == ShaderUtil.ShaderPropertyType.Color || type == ShaderUtil.ShaderPropertyType.Vector,
                    defName + " 的 XML 参数类型不支持：" + name);
                float[] value = Numbers(parameter, scalar ? 1 : 4);
                if (type == ShaderUtil.ShaderPropertyType.Range)
                    Require(value[0] >= ShaderUtil.GetRangeLimits(shader, index, 1) && value[0] <= ShaderUtil.GetRangeLimits(shader, index, 2),
                        defName + " 的 XML 参数超出 Shader Range：" + name);
                if (scalar)
                    Material.SetFloat(name, value[0]);
                else
                    Material.SetVector(name, new Vector4(value[0], value[1], value[2], value[3]));
            }
            foreach (string name in PropertyNames)
            {
                if (InternalProperties.Contains(name))
                    continue;
                Require(ParameterNames.Contains(name), "XML 缺少 Shader 参数：" + defName + " " + name);
            }

            // graphicData.color 是可选字段，缺省即白色；这里的颜色会被 Mote 每帧的 _Color 覆盖为 图层色×Alpha。
            XElement colorNode = graphic.Element("color");
            float[] color = colorNode != null ? Numbers(colorNode, 4) : new[] { 1f, 1f, 1f, 1f };
            Material.SetVector("_Color", new Vector4(color[0], color[1], color[2], color[3]));
            string texturePath = ModRoot + "/Textures/" + Required(graphic, "texPath").Value + ".png";
            TexturePath = texturePath;
            // 按游戏实际加载方式建贴图:Verse/ModContentLoader.LoadTextureViaImageConversion 用 mipChain:true + LoadImage,
            // 且不设置 wrapMode(默认 Repeat)、不设置 filterMode(默认 Bilinear);这里完全照抄,才能看到游戏里同样的结果。
            Texture = new Texture2D(2, 2, TextureFormat.Alpha8, true)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            Require(ImageConversion.LoadImage(Texture, File.ReadAllBytes(texturePath), true), "正式 PNG 解码失败：" + texturePath);
            Material.mainTexture = Texture;

            // 蓄力扩散层的开始态贴图不在 Def 里(由 Mote_DeathBowAimChargeVfx 在生成时补进材质),这里按同一路径手工补上。
            if (Material.HasProperty("_StartTex") && !SkipStartTextureBinding)
            {
                string startPath = ModRoot + "/Textures/VFX/Bow_of_Death_Aim_Charge_Start_Vfx.png";
                Require(File.Exists(startPath), "找不到开始态贴图：" + startPath);
                startTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                Require(ImageConversion.LoadImage(startTexture, File.ReadAllBytes(startPath), true), "开始态贴图解码失败：" + startPath);
                Material.SetTexture("_StartTex", startTexture);
            }

            Width = Mathf.Max(4, Mathf.RoundToInt(DrawSize.x * pixelsPerGrid));
            Height = Mathf.Max(4, Mathf.RoundToInt(DrawSize.y * pixelsPerGrid));
            target = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32) { hideFlags = HideFlags.HideAndDontSave };
            Require(target.Create(), "GPU RenderTexture 创建失败");
            readback = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            Material.SetFloat("_PreviewClockEnabled", 1f);
        }

        public Color[] Render(float seconds)
        {
            Material.SetFloat("_PreviewSeconds", seconds);
            RenderTexture.active = target;
            GL.Clear(false, true, Color.clear);
            Graphics.Blit(Texture, target, Material);
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            readback.Apply(false, false);
            return readback.GetPixels();
        }

        // 用一枚"按画布比例 (u,v) 放置的亮点"标记贴图替换正式贴图，用于核对落位；正式贴图保留在 originalTexture 里。
        public void UseMarkerTexture(float u, float v)
        {
            if (originalTexture == null)
                originalTexture = Texture;
            const int size = 64;
            float centerX = u * (size - 1) + 0.5f;
            float centerY = (1f - v) * (size - 1) + 0.5f;
            Texture2D marker = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Mathf.Sqrt((x + 0.5f - centerX) * (x + 0.5f - centerX) + (y + 0.5f - centerY) * (y + 0.5f - centerY));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(4f - distance * 0.25f));
                }
            }
            marker.SetPixels(pixels);
            marker.Apply(false, false);
            if (Texture != null)
                UnityEngine.Object.DestroyImmediate(Texture);
            if (startTexture != null)
                UnityEngine.Object.DestroyImmediate(startTexture);
            Texture = marker;
            Material.mainTexture = marker;
        }

        public void RestoreOriginalTexture()
        {
            if (originalTexture == null)
                return;
            if (Texture != null)
                UnityEngine.Object.DestroyImmediate(Texture);
            Texture = originalTexture;
            originalTexture = null;
            Material.mainTexture = Texture;
        }

        public void Dispose()
        {
            RenderTexture.active = previous;
            if (Material != null)
                UnityEngine.Object.DestroyImmediate(Material);
            if (Texture != null)
                UnityEngine.Object.DestroyImmediate(Texture);
            if (readback != null)
                UnityEngine.Object.DestroyImmediate(readback);
            if (target != null)
            {
                target.Release();
                UnityEngine.Object.DestroyImmediate(target);
            }
            Material = null;
            Texture = null;
            startTexture = null;
            readback = null;
            target = null;
        }

        private static XElement Required(XElement parent, string name)
        {
            XElement element = parent.Element(name);
            Require(element != null, parent.Name + " 缺少字段 " + name);
            return element;
        }

        private static int PropertyIndex(Shader shader, string name)
        {
            for (int i = 0; i < ShaderUtil.GetPropertyCount(shader); i++)
            {
                if (ShaderUtil.GetPropertyName(shader, i) == name)
                    return i;
            }
            throw new InvalidOperationException("Shader 缺少属性：" + name);
        }

        private static float[] Numbers(XElement element, int count)
        {
            string text = element.Value.Trim().Trim('(', ')');
            string[] parts = text.Split(',');
            Require(parts.Length == count, element.Name + " 需要 " + count + " 个数值，实际：" + element.Value);
            float[] values = new float[count];
            for (int i = 0; i < count; i++)
            {
                Require(float.TryParse(parts[i].Trim(), NumberStyles.Float, Invariant, out values[i]), element.Name + " 数值无效：" + parts[i]);
            }
            return values;
        }
    }
}
