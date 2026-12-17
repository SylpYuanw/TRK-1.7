Shader "Trk/BowOfDeathShi"
{
    Properties
    {
        _MainTex ("Dot", 2D) = "black" {}
        _Trail ("Trail", 2D) = "black" {}
        _Slash ("Pierce", 2D) = "black" {}
        _Flow ("Noise 03", 2D) = "gray" {}
        _Erode ("Noise 21", 2D) = "gray" {}
        _Warp ("Noise 12", 2D) = "gray" {}
        _Motion ("Particle positions", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Fx ("Frame, scale, pivot X or body slope, pivot Y", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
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
            sampler2D _MainTex, _Trail, _Slash, _Flow, _Erode, _Warp, _Motion;
            float4 _Color, _Fx;
            struct InputData { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 layer:TEXCOORD1; };
            struct OutputData { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 params0:TEXCOORD1; float height:TEXCOORD2; };

            OutputData vert(InputData v)
            {
                float kind = v.layer.x;
                float2 xy = v.vertex.xy;
                float red = v.vertex.z;
                float alpha = v.layer.y;
                float cutoff = 1.0;
                // 两组火星和箭心的每个粒子占五个纹素。前四个存四角的 16 位坐标，最后一个存红色、溶解阈值与可见性。
                if (kind < 0.5 || (kind > 2.5 && kind < 4.5))
                {
                    float row = (_Fx.x + 0.5) / 600.0;
                    float4 bits = tex2Dlod(_Motion, float4(v.vertex.z, row, 0, 0));
                    xy = (bits.rb + bits.ga * 256.0) * (255.0 / 1024.0) - 32.0;
                    // 箭心极薄，纵坐标使用独立的 [2.75,3.75) 区间。
                    if (kind > 2.5 && kind < 3.5) xy.y = (bits.b + bits.a*256.0) * (255.0/65536.0) + 2.75;
                    float4 state = tex2Dlod(_Motion, float4(v.layer.y, row, 0, 0));
                    red = state.r;
                    cutoff = state.g;
                    alpha = state.a;
                    xy *= alpha;
                }
                OutputData o;
                float2 p = (xy - _Fx.zw) * _Fx.y;
                if (kind < 2.5)
                {
                    // 身体网格以素材地面为高度零点。三组可见中线按十秒粒子周期分别拟合，坐标单位为格。
                    float2 raw = xy * _Fx.y;
                    float sourceY = -0.28;
                    if (kind > 1.5)
                    {
                        // 贴地波纹围绕脚源收拢，维持水平。
                        float center = -0.18 - 0.24 * raw.y;
                        p = float2((raw.x - center) * 0.54, sourceY + raw.y * 0.72 - 0.31);
                    }
                    else
                    {
                        // 火星与双风带先消除素材自带斜率，再按瞄准角共同后倾。遮罩仍取原始高度。
                        float center = kind < 0.5 ? 0.05 - 0.62 * raw.y : 0.32 - 0.72 * raw.y;
                        float rise = raw.y * 0.92 - 0.18;
                        p = float2((raw.x - center) * 0.70 - _Fx.z * rise, sourceY + rise);
                    }
                    // 身体层的原始横向枢轴为零，_Fx.z 仅存斜率。各顶点取原始位置和贴身位置的中点。
                    const float bodyFit = 0.5;
                    float2 original = float2(raw.x, (xy.y - _Fx.w) * _Fx.y);
                    p = lerp(original, p, bodyFit);
                }
                o.pos = UnityObjectToClipPos(float4(p.x, 0, p.y, 1));
                o.uv = v.uv;
                o.params0 = float4(kind,red,alpha,cutoff);
                o.height = xy.y;
                return o;
            }

            float4 frag(OutputData i):SV_Target
            {
                float kind = i.params0.x;
                float red = i.params0.y;
                float alpha = i.params0.z;
                float2 uv = i.uv;
                float clock = (_Fx.x + 1.0) / 60.0;
                float3 rgb;
                if (kind < 0.5 || (kind > 3.5 && kind < 4.5))
                {
                    float m = tex2D(_MainTex,uv).r;
                    rgb = float3(red*(1.0+4.0*m),0,0);
                    alpha *= m * (kind < 0.5 ? saturate(i.height*8.0) : 1.0);
                }
                else if (kind > 2.5 && kind < 3.5)
                {
                    float m = tex2D(_Slash,uv).r;
                    rgb = float3(red,35.0/255.0,35.0/255.0)*(3.0*m) - 1.25*(1.0-m);
                    alpha *= m * smoothstep(0.5,1.0,m+i.params0.w);
                }
                else if ((kind > 1.5 && kind < 2.5) || (kind > 4.5 && kind < 5.5))
                {
                    // 同一个半球形状分别用于身体和弓首。两层的扭转、纵向溶解速度、形状采样范围各自独立。
                    bool body = kind < 2.5;
                    float2 q = uv + float2(body ? -0.2*uv.y : 0.0,0);
                    float2 n = (tex2D(_Flow,q*float2(6.0,0.4)+float2(0,frac(clock*0.7))).rg-0.5)*0.05;
                    float d = tex2D(_Erode,(q+n)*float2(5.0,body ? 0.8 : 0.5)+float2(0,frac(clock*(body ? 0.5 : 0.7)))).r;
                    float2 tc = (q+n*0.515)*float2(2.0,body ? 0.5 : 1.0)+(body ? float2(0.02,0.3) : float2(0,-0.07));
                    float m = tex2D(_MainTex,tc).r;
                    rgb = float3(red*(body ? 1.0+m : 1.0),0,0);
                    alpha *= m * smoothstep(body ? 0.211 : 0.651,1.0,m*d+(body ? 0.4 : 0.61)) * saturate(i.height*2.0);
                }
                else
                {
                    // 两组各有两片相互错开的风带。保留原包固定种子下的 Custom2.x 和 StableRandom.xy。
                    bool body = kind < 1.5;
                    float3 seed = body ?
                        (kind < 1.125 ? float3(0.44154125,0.2497684,0.53571373) : float3(0.27693716,0.34139088,0.9743732)) :
                        (kind < 6.125 ? float3(0.89050317,0.57749933,0.22266808) : float3(0.65566784,0.34822634,0.20058277));
                    float2 n = tex2D(_Warp,uv*float2(0.8,1.0)+float2(frac(-0.7*clock),0)+seed.yz).rg - 0.5;
                    float2 p = (uv-0.5)*(1.0+n)+0.5;
                    float m = tex2D(_Trail,float2(p.x*0.5+seed.x+frac(-0.5*clock),clamp(p.y,0.000977,0.999023))).r;
                    float d = tex2D(_MainTex,uv).r;
                    rgb = float3(red*m*(body ? 1.5 : 0.5),0,0);
                    alpha *= m * smoothstep(0.0,1.0,m*d+(body ? 0.14 : 0.5)) * saturate(i.height*2.0);
                }
                return float4(rgb,alpha)*_Color;
            }
            ENDCG
        }
    }
}
