Shader "Trk/DeliveryBoxShin"
{
    Properties
    {
        _MainTex ("Blur", 2D) = "black" {}
        _DissolveTex ("Noise 41", 2D) = "gray" {}
        _NoiseTex ("Noise 03", 2D) = "gray" {}
        _DotTex ("Dust", 2D) = "black" {}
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

            sampler2D _MainTex, _DissolveTex, _NoiseTex, _DotTex;
            float4 _Fx;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 slot : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 state : TEXCOORD1; };

            float hash(float n)
            {
                float k = frac(n * 0.1031);
                k *= k + 33.33;
                return frac(k * (k + k));
            }

            v2f vert(appdata v)
            {
                // 固定槽循环发射。初始相位包含已生成的粒子，读档时直接按技能时间定位。
                float dust = v.slot.x;
                float rate = lerp(0.8, 5.0, dust);
                float slots = lerp(4.0, 10.0, dust);
                float frame = ((_Fx.x + 5.0) * rate - v.slot.y) / slots;
                float age = frac(frame) * slots / rate;
                float id = floor(frame) * slots + v.slot.y + _Fx.y * 107.0;
                float seed = hash(id + 0.41);
                float t = saturate(age / lerp(4.0 + 0.5 * seed, 1.0 + seed, dust));
                float2 p;
                if (dust < 0.5)
                {
                    float grow = lerp(0.66, 1.0, t + t * t * (1.0 - t));
                    p = v.vertex.xy * float2(2.10, 4.16 * grow);
                    p.y += 0.37 * 4.16 * grow - 0.72;
                }
                else
                {
                    float x = hash(id + 4.13) * 2.0 - 1.0;
                    float h = hash(id + 7.49);
                    float rise = t * (1.0 - 0.4085 * t);
                    float radius = lerp(0.047, 0.083, h) * min(t / 0.34, (1.0 - t) / 0.66);
                    p = float2(x * (0.32 + 0.36 * t), -0.42 + (1.4 + h * 1.25) * rise);
                    p.x += 0.07 * sin(6.28 * (h + t)) + 0.035 * sin(13.0 * age + id);
                    p += v.vertex.xy * radius;
                }
                v2f o;
                o.pos = UnityObjectToClipPos(float4(p.x, dust * 0.12, p.y, 1));
                o.uv = v.uv;
                o.state = float4(dust, t, seed, hash(id + 1.33));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float t = i.state.y;
                if (i.state.x > 0.5)
                {
                    float dust = tex2D(_DotTex, uv).r;
                    return float4(1.0, 0.90, 0.34, saturate(dust * 2.0 * _Fx.z));
                }

                // 旋转后的长轴对应 U。两个纹理坐标共享粒子在出生时生成的稳定偏移。
                float2 st = float2(uv.y, 1.0 - uv.x);
                float2 offset = i.state.zw;
                float2 flow = st * float2(1.0, 1.5) + offset + frac(_Fx.x * float2(-0.2, 0.005));
                float2 noise = (tex2D(_NoiseTex, flow).rg - 0.5) * 0.8;
                float2 warp = (st - 0.5) * noise;
                float body = tex2D(_MainTex, st + warp * 0.587).r;
                float2 dissolve = st + warp + offset + _Fx.x * float2(-0.1, -0.005);
                float field = tex2D(_DissolveTex, dissolve * float2(1.0, 1.5)).r;

                // Custom1.y 的两端切线为零。颜色透明度与溶解量分别采样。
                float threshold = lerp(0.5974, -0.5, smoothstep(0.0, 1.0, t));
                float fade = 0.208 * saturate(t / 0.448) + 0.792 * saturate((t - 0.448) / 0.552);
                float alpha = body * smoothstep(0.358, 1.0, body * field + threshold) * fade;
                // 将原材质的高动态范围强度分配给颜色和覆盖率，供普通透明管线混合。
                float energy = 10.5 * body * alpha * (1.0 - smoothstep(0.88, 1.0, t));
                float peak = smoothstep(0.68, 2.35, energy);
                float coverage = energy / (1.05 + 0.69 * energy);
                return float4(1.0, 0.754 + 0.17 * peak, 0.25 + 0.125 * peak, saturate(coverage * _Fx.z));
            }
            ENDCG
        }
    }
    Fallback Off
}
