using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// 在独立的临时项目中直接加载原版 Windows AssetBundle。只模拟原生粒子，不运行战斗逻辑。
public static class LimbusFxReplay
{
    const string LabelList = "Assets/Prefab/Effect/ScriptableObject/EffectList_a1c9p2.asset";
    const string RedAsset = "Assets/Prefab/Effect/PC/2_Rodion/Thumb_Up/FX_PC_2_Rodion_Thumb_Up_ChargeEnd.prefab";
    const int Tile = 512;
    const int LayerHeight = 312;
    const int FrameCount = 180;
    static readonly string[] Names = { "Wind_Main1", "Fire1 (1)", "Fire1 (2)", "Trail_Smoke1", "Trail_Smoke1 (1)", "Star1", "Spark1" };
    static readonly string[][] Layers = {
        new[] { Names[0] }, new[] { Names[1] }, new[] { Names[2] },
        new[] { Names[3], Names[4] }, new[] { Names[5], Names[6] }, Names
    };
    static readonly List<AssetBundle> Bundles = new List<AssetBundle>();
    static Camera camera;
    static RenderTexture rt;
    static string output;
    static ParticleSystem[] red, gold;
    static ParticleSystemRenderer[] rr, gr;

    static AssetBundle Load(string path)
    {
        var bundle = AssetBundle.LoadFromFile(path);
        if (bundle == null) throw new InvalidDataException("AssetBundle load failed: " + path);
        Bundles.Add(bundle);
        return bundle;
    }

    static ParticleSystem[] Make(GameObject prefab)
    {
        if (prefab == null) throw new InvalidDataException("Missing prefab");
        var instance = Object.Instantiate(prefab);
        instance.SetActive(true);
        var systems = instance.GetComponentsInChildren<ParticleSystem>();
        uint seed = 23;
        foreach (var ps in systems)
        {
            ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed = false;
            ps.randomSeed = ++seed;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (!r.enabled || !ps.emission.enabled) continue;
            var m = r.sharedMaterial;
            if (!m || !m.shader || !m.shader.isSupported || m.GetTag("RenderPipeline", false) != "UniversalPipeline")
                throw new InvalidDataException("Material or shader unavailable for " + ps.name);
            Debug.Log($"REPLAY {ps.name}, {r.renderMode}, {m.name}, {m.shader.name}, {ps.emission.rateOverTime.constant}/s");
        }
        return systems;
    }

    static void SetCamera()
    {
        camera = new GameObject("Particle reference camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.041f, 0.038f, 0.050f, 1f);
        camera.allowHDR = true;
        camera.allowMSAA = false;
        rt = new RenderTexture(Tile, Tile, 24, RenderTextureFormat.ARGBHalf);
        if (!rt.Create()) throw new InvalidOperationException("Cannot create HDR render target");
        camera.targetTexture = rt;
        camera.transform.rotation = Quaternion.Euler(5.5f, 0, 0);
    }

    static void DrawTile(Texture2D page, int column, int row, bool showGold, string[] showRed, bool detail)
    {
        foreach (var r in gr) r.enabled = showGold;
        foreach (var r in rr) r.enabled = showRed != null && Array.IndexOf(showRed, r.name) >= 0;
        camera.orthographicSize = detail ? 2.96f : 3.34f;
        camera.transform.position = new Vector3(0, detail ? 0.55f : 1.44f, 0) - camera.transform.forward * 16f;
        var prev = RenderTexture.active;
        try
        {
            camera.Render();
            RenderTexture.active = rt;
            int height = detail ? LayerHeight : Tile;
            page.ReadPixels(new Rect(0, (Tile - height) / 2, Tile, height), column * Tile, page.height - height * (row + 1), false);
        }
        finally { RenderTexture.active = prev; }
    }

    static void Save(Texture2D page, string name)
    {
        page.Apply(false);
        File.WriteAllBytes(Path.Combine(output, name + ".png"), page.EncodeToPNG());
    }

    static void Step(ParticleSystem[] all, bool restart)
    {
        foreach (var p in all) p.Simulate(1f / 60f, false, restart, false);
    }

    public static void Export()
    {
        string project = Directory.GetParent(Application.dataPath).FullName;
        var cfg = File.ReadAllLines(Path.Combine(project,"replay.txt"));
        output = cfg[3];
        Directory.CreateDirectory(Path.Combine(output,"Frames"));
        var original = GraphicsSettings.defaultRenderPipeline;
        string pipeline = Shader.globalRenderPipeline;
        try
        {
            GraphicsSettings.defaultRenderPipeline = ScriptableObject.CreateInstance<PreviewPipelineAsset>();
            Shader.globalRenderPipeline = "UniversalPipeline";
            Load(cfg[0]); // 共用材质和 Shader
            var personal = Load(cfg[1]);
            red = Make(personal.LoadAsset<GameObject>(RedAsset));
            var common = Load(cfg[2]);
            // EffectList 会预加载所引用的对象。标签 Shin 对应的根没有单独的容器地址。
            common.LoadAsset(LabelList);
            var prefab = Resources.FindObjectsOfTypeAll<GameObject>()
                .Single(o => o.name == "Fx_BaseFx_Buff_Sin" && !o.scene.IsValid());
            gold = Make(prefab);
            Func<ParticleSystem[], ParticleSystemRenderer[]> active = a => a.Where(p => p.emission.enabled)
                .Select(p => p.GetComponent<ParticleSystemRenderer>()).Where(r => r.enabled).ToArray();
            rr = active(red);
            gr = active(gold);
            if (rr.Length != 7 || Names.Except(rr.Select(r => r.name)).Any() ||
                gr.Length != 2 || !gr.Any(r => r.name == "Move_Shaodw1") || !gr.Any(r => r.name == "Particle"))
                throw new InvalidDataException("Emitter set changed. Check bundle versions and effect labels.");
            SetCamera();
            var page = new Texture2D(Tile * 3, Tile, TextureFormat.RGB24, false);
            var layers = new Texture2D(Tile * 3, LayerHeight * 2, TextureFormat.RGB24, false);
            var all = gold.Concat(red).ToArray();
            // 连续模拟 60 Hz，预览从第 2 秒开始，每两个模拟步输出一帧。
            for (int tick = 1; tick < 120 + FrameCount * 2; tick++)
            {
                Step(all, tick == 1);
                if (tick < 120 || tick % 2 != 0) continue;
                int n = (tick - 120) / 2;
                PreviewPipeline.Seconds = tick / 60f;
                DrawTile(page, 0, 0, true, null, false);
                DrawTile(page, 1, 0, false, Names, false);
                DrawTile(page, 2, 0, true, Names, false);
                Save(page, "Frames/" + n.ToString("D4"));
                for (int i = 0; i < Layers.Length; i++) DrawTile(layers, i % 3, i / 3, false, Layers[i], true);
                Save(layers, "Layers-" + n.ToString("D4"));
            }
            Debug.Log($"REPLAY completed {FrameCount} frames with {gr.Length} gold and {rr.Length} red emitters");
        }
        finally
        {
            if (camera) camera.targetTexture = null;
            if (rt) rt.Release();
            GraphicsSettings.defaultRenderPipeline = original;
            Shader.globalRenderPipeline = pipeline;
            for (int i = Bundles.Count - 1; i >= 0; i--) Bundles[i].Unload(true);
            Bundles.Clear();
        }
    }
}

// 供原包的 UniversalPipeline 材质选择前向通道，传入固定时钟和相机矩阵。
public sealed class PreviewPipelineAsset : RenderPipelineAsset
{
    public override string renderPipelineShaderTag => "UniversalPipeline";
    protected override RenderPipeline CreatePipeline() => new PreviewPipeline();
}

public sealed class PreviewPipeline : RenderPipeline
{
    public static float Seconds;
    protected override void Render(ScriptableRenderContext ctx, Camera[] cameras)
    {
        foreach (var c in cameras)
        {
            if (!c.TryGetCullingParameters(out var ps)) throw new InvalidOperationException("Missing culling parameters");
            var results = ctx.Cull(ref ps);
            ctx.SetupCameraProperties(c);
            var cmd = new CommandBuffer();
            cmd.SetRenderTarget(c.targetTexture);
            cmd.ClearRenderTarget(true, true, c.backgroundColor);
            cmd.SetGlobalVector("_TimeParameters", new Vector4(Seconds, Mathf.Sin(Seconds), Mathf.Cos(Seconds), 0));
            cmd.SetGlobalVector("_GlobalMipBias", new Vector4(0,1,0,0));
            ctx.ExecuteCommandBuffer(cmd);
            cmd.Release();
            var sorting = new SortingSettings(c) { criteria = SortingCriteria.CommonTransparent };
            var draw = new DrawingSettings(new ShaderTagId("UniversalForward"), sorting);
            draw.SetShaderPassName(1, new ShaderTagId("SRPDefaultUnlit"));
            draw.SetShaderPassName(2, new ShaderTagId("UniversalForwardOnly"));
            var filter = FilteringSettings.defaultValue;
            ctx.DrawRenderers(results, ref draw, ref filter);
            ctx.Submit();
        }
    }
}
