Shader "Trk/DeliveryBoxChargeEnd"
{
    Properties
    {
        _MainTex ("Slash 09", 2D) = "black" {}
        _FireTex ("Fire 2x2", 2D) = "black" {}
        _SmokeTex ("Smoke 06", 2D) = "black" {}
        _DissolveTex ("Noise 15", 2D) = "gray" {}
        _NoiseTex ("Noise 08", 2D) = "gray" {}
        _SmokeDissolve ("Noise 12", 2D) = "gray" {}
        _SmokeNoise ("Noise 20", 2D) = "gray" {}
        _StarTex ("Star", 2D) = "black" {}
        _DotTex ("Ember", 2D) = "black" {}
        _Fx ("Seconds, seed, intensity, reserved", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _FireTex, _SmokeTex, _DissolveTex, _NoiseTex;
            sampler2D _SmokeDissolve, _SmokeNoise, _StarTex, _DotTex;
            float4 _Fx;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 slot : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 state : TEXCOORD1; };

            float hash(float n)
            {
                float k = frac(n * 0.1031);
                k *= k + 33.33;
                return frac(k * (k + k));
            }

            float2 spin(float2 p, float angle)
            {
                float s = sin(angle);
                float c = cos(angle);
                return float2(p.x * c - p.y * s, p.x * s + p.y * c);
            }

            v2f vert(appdata v)
            {
                // 槽号对应 Fire1 (2)、两路 Trail_Smoke1、Wind_Main1、Fire1 (1)、Star1、Spark1。
                float kind = v.slot.x;
                float rate = kind < 3.5 ? 2.0 : (kind < 4.5 ? 3.0 : 5.0);
                float slots = kind < 0.5 ? 8.0 : (kind < 2.5 ? 4.0 : (kind < 3.5 ? 5.0 : (kind < 4.5 ? 8.0 : 5.0)));
                float frame = ((_Fx.x + 4.0) * rate - v.slot.y) / slots;
                float age = frac(frame) * slots / rate;
                float id = floor(frame) * slots + v.slot.y + kind * 19.4 + _Fx.y * 83.0;
                float a = hash(id + 0.37);
                float b = hash(id + 5.41);
                float c = hash(id + 9.47);
                float life = kind < 0.5 ? 2.0 + 2.0 * a : (kind < 2.5 ? 1.0 + a : (kind < 4.5 ? 1.5 + a : 0.3 + 0.6 * a));
                float t = saturate(age / life);
                float move = age * (1.0 - 0.5 * t);
                float2 p;
                float2 xy = v.vertex.xy;
                if (kind < 0.5)
                {
                    // 贴地火雾以水平投影向两侧扩张。
                    float2 disk = spin(xy, b * 6.283 + move * 0.4);
                    p = disk * float2(1.0, 0.32) * (2.6 + c) * sqrt(t) + float2(0, -0.45);
                }
                else if (kind < 2.5)
                {
                    float side = kind < 1.5 ? -1.0 : 1.0;
                    float size = (0.8 + b * 0.36) * (0.33 + 0.67 * t);
                    p = spin(xy, c * 6.283 + side * t) * size;
                    p.x += side * (0.22 + 0.20 * b + move * (0.08 + 0.25 * c));
                    p.y += -0.42 + move * (0.45 + c * 0.48);
                }
                else if (kind < 3.5)
                {
                    // Fx_Mesh_Helix_04 沿局部 Z 升高，水平截面按俯视角压缩。
                    float2 helix = spin(xy, b * 6.283 + 1.74533 * move) * (0.46 + c * 0.28) * (0.66 + 0.34 * (t + t * t * (1.0 - t)));
                    p = float2(helix.x, -0.45 + 0.34 * helix.y + v.vertex.z * (0.49 + 0.33 * b));
                }
                else if (kind < 4.5)
                {
                    // Fx_Mesh_Torus_Slice_02_Displace 在脚边旋转，保留原网格的起伏与 UV。
                    float2 ring = spin(xy, 2.356 + 2.356 * b + age * (c - 0.5) * 1.74533);
                    ring *= (0.30 + a * 0.14) * (0.66 + 0.34 * (t + t * t * (1.0 - t)));
                    p = float2(ring.x, -0.39 + 0.46 * ring.y + 0.25 * v.vertex.z + 0.08 * t);
                }
                else
                {
                    float side = b < 0.5 ? -1.0 : 1.0;
                    float2 size = kind < 5.5 ? float2(0.22, 0.22) * (0.65 + a) : float2(0.035, 0.085 + a * 0.18);
                    p = spin(xy * size, kind < 5.5 ? b * 6.283 + age * (a - 0.5) : -side * (0.08 + c * 0.55)) * (1.0 - t);
                    p.x += (b - 0.5) * 1.08 + side * (0.10 + c * 0.52) * move;
                    p.y += -0.46 + c * 0.33 + move * (0.9 + a * 2.1);
                }

                if (t >= 1.0) p = float2(0.0, 0.0);
                v2f o;
                o.pos = UnityObjectToClipPos(float4(p.x, 0, p.y, 1));
                o.uv = v.uv;
                o.state = float4(kind, t, b, age);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float kind = i.state.x;
                float t = i.state.y;
                float seed = i.state.z;
                float2 uv = i.uv;
                float clock = _Fx.x;
                float3 tint;
                float alpha;
                if (kind < 2.5)
                {
                    float low = 1.0 - step(0.5, kind);
                    float peak = lerp(0.17, 0.333, low);
                    float fade = min(t / peak, (1.0 - t) / (1.0 - peak));
                    if (kind < 0.5)
                    {
                        float2 n = tex2D(_NoiseTex, uv * 5.0 + clock * float2(-0.33,-0.15)).rg - 0.5;
                        float2 perturbed = uv + n * (0.033 + 0.297 * t);
                        float d = tex2D(_DissolveTex, perturbed * float2(0.5,0.25)).r;
                        float mask = tex2D(_SmokeTex, uv).r;
                        float limit = lerp(0.8, 0.4, t + t * t * (1.0 - t));
                        alpha = smoothstep(0.0, 0.5, mask * (mask * d + 2.0 * limit - 1.0) + limit - 1.0) * fade * 0.42;
                    }
                    else
                    {
                        float2 offset = float2(seed, frac(seed * 7.83));
                        float2 noiseUV = (uv + offset + float2(0, clock * 0.2)) * 0.5;
                        float2 n = (tex2D(_SmokeNoise, noiseUV).rg - 0.5) * 0.1;
                        float2 st = uv + (uv - 0.5) * n;
                        float erosion = tex2D(_SmokeDissolve, st + offset).r;
                        float mask = tex2D(_SmokeTex, st).r;
                        alpha = mask * smoothstep(0.5, 1.0, erosion * mask + 0.75 - t * t) * fade * 0.588;
                    }
                    tint = lerp(float3(1.0,0.2,0.0), float3(0.5,0.25,0.25), t);
                }
                else if (kind < 4.5)
                {
                    float2 tileUV = uv;
                    if (kind > 3.5)
                    {
                        float tile = floor(seed * 4.0);
                        float2 corner = float2(tile - 2.0 * floor(tile * 0.5), 1.0 - floor(tile * 0.5));
                        tileUV = (clamp(uv, 0.002, 0.998) + corner) * 0.5;
                    }
                    float2 n = tex2D(_NoiseTex, tileUV * 5.0 + float2(-0.33,-0.15) * clock).rg - 0.5;
                    float strength = kind < 3.5 ? 0.5 : 0.1 + 0.9 * t;
                    float d = tex2D(_DissolveTex, (tileUV + n * strength) * float2(0.5,0.25)).r;
                    float mask;
                    float limit;
                    float curve = t + t * t * (1.0 - t);
                    if (kind < 3.5)
                    {
                        mask = tex2D(_MainTex, uv).r;
                        limit = lerp(0.75, 0.37, curve);
                        tint = float3(1.0, 0.10, 0.0);
                        alpha = saturate(t / 0.333);
                    }
                    else
                    {
                        mask = tex2D(_FireTex, tileUV).r;
                        limit = lerp(0.60, 0.35, curve);
                        tint = lerp(float3(1.0, 0.15, 0.0), float3(0.25, 0.1, 0.1), t);
                        alpha = saturate(t / 0.17);
                    }
                    float edge = mask * (mask * d + 2.0 * limit - 1.0) + limit - 1.0;
                    alpha *= smoothstep(0.0, 0.5, edge) * (1.0 - smoothstep(0.90, 1.0, t));
                }
                else
                {
                    float star = tex2D(_StarTex, uv).r;
                    float dotShape = tex2D(_DotTex, uv).r;
                    alpha = (kind < 5.5 ? star : dotShape) * 2.5;
                    tint = lerp(float3(1.0, 0.74, 0.44), float3(1.0, 0.04, 0.0), t);
                }
                return float4(saturate(tint), saturate(alpha * _Fx.z));
            }
            ENDCG
        }
    }
    Fallback Off
}
