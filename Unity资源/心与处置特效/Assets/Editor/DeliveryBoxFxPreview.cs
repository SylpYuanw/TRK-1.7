using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using XIYUNTE;

// 按归档网格与贴图渲染左、中、右三栏，使用 60 ticks/s 的游戏时间。
public static class DeliveryBoxFxPreview
{
    private static readonly string Source = Path.Combine(Application.dataPath, "../SourceAssets");
    private static readonly string Output = Path.Combine(Path.GetTempPath(), "TRK_ShinChargeEnd");
    private const int Size = 480;

    [MenuItem("派送箱/导出高功率三栏预览")]
    public static void Export()
    {
        bool sample = Array.IndexOf(Environment.GetCommandLineArgs(), "-trkSample") >= 0;
        Directory.CreateDirectory(Output);
        var cleanup = new List<UnityEngine.Object>();
        var cache = new Dictionary<string, Texture2D>();
        Texture2D Texture(string name)
        {
            if (cache.TryGetValue(name, out var found)) return found;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            cleanup.Add(tex);
            if (!tex.LoadImage(File.ReadAllBytes(Path.Combine(Source, "Textures", name + ".png"))))
                throw new InvalidDataException(name);
            tex.wrapMode = name.ToLowerInvariant().Contains("noise") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            cache.Add(name, tex);
            return tex;
        }
        Material Load(string name)
        {
            var path = "Assets/Data/Trk.deliverybox/" + name + ".shader";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader != null) foreach (var m in ShaderUtil.GetShaderMessages(shader)) Debug.LogWarning($"{m.severity} {m.line} {m.message}");
            if (shader == null || !shader.isSupported || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException(path);
            var mat = new Material(shader);
            cleanup.Add(mat);
            return mat;
        }
        var previous = RenderTexture.active;
        var rt = RenderTexture.GetTemporary(Size * 3, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        try
        {
            var image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            cleanup.Add(image);
            var shin = Load("DeliveryBoxShin");
            var red = Load("DeliveryBoxChargeEnd");
            DeliveryBoxFxGeometry.BindShin(shin, Texture);
            DeliveryBoxFxGeometry.BindChargeEnd(red, Texture);
            var goldMesh = DeliveryBoxFxGeometry.CreateShin();
            cleanup.Add(goldMesh);
            var redMesh = DeliveryBoxFxGeometry.CreateChargeEnd(File.OpenRead(Path.Combine(Source, "ChargeEnd.meshbytes")));
            cleanup.Add(redMesh);
            Debug.Log($"TRK preview GPU={SystemInfo.graphicsDeviceName} vertices={goldMesh.vertexCount}/{redMesh.vertexCount} textures={cache.Count}");
            if (goldMesh.vertexCount != 56 || redMesh.vertexCount != 5938 || cache.Count != 12)
                throw new InvalidDataException("Mesh or texture count mismatch");
            for (int f = 0; f < 180; f += sample ? 30 : 1)
            {
                var fx = new Vector4(f / 30f, 0.375f, 1, 0);
                shin.SetVector("_Fx", fx);
                red.SetVector("_Fx", fx);
                RenderTexture.active = rt;
                GL.PushMatrix();
                try
                {
                    GL.LoadOrtho();
                    GL.Clear(true, true, new Color(0.048f, 0.052f, 0.068f, 1));
                    for (int column = 0; column < 3; ++column)
                    {
                        var matrix = Matrix4x4.TRS(new Vector3((column + 0.5f) / 3f, 0.425f, 0),
                            Quaternion.identity, new Vector3(1f / (3 * 3.12f), 1f / 3.12f, 1f)) *
                            Matrix4x4.Rotate(Quaternion.AngleAxis(-90f, Vector3.right));
                        if (column != 1)
                        {
                            if (!shin.SetPass(0)) throw new InvalidOperationException(shin.shader.name);
                            Graphics.DrawMeshNow(goldMesh, matrix);
                        }
                        if (column != 0)
                        {
                            if (!red.SetPass(0)) throw new InvalidOperationException(red.shader.name);
                            Graphics.DrawMeshNow(redMesh, matrix);
                        }
                    }
                }
                finally { GL.PopMatrix(); }
                image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(Output, $"{f:D4}.png"), image.EncodeToPNG());
            }
            Debug.Log("TRK preview saved " + Output);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            foreach (var item in cleanup) UnityEngine.Object.DestroyImmediate(item);
        }
    }
}
