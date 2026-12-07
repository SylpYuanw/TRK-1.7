// 全幅风形与噪声风带沿脚边上卷流场取样；画布保持直立，空间节点独立消散。
Shader "Trk/BowOfDeathAimWind"
{
    Properties
    {
        _MainTex ("Whole wind shape", 2D) = "black" {}
        _StartTex ("Shared seamless noise", 2D) = "gray" {}
        [HideInInspector] _CanvasAspect ("Canvas width / height", Float) = 1
        [HideInInspector] _BodyAimSide ("Body facing", Float) = 1
        [HideInInspector] _FlowSeed ("Instance seed", Float) = 0
        [HideInInspector] _PreviewNodeMode ("Node diagnostic", Float) = 0
        _Color ("Layer tint and alpha", Color) = (1,1,1,1)
        _DeepColor ("Deep crimson wind", Color) = (0.065,0.002,0.009,1)
        _FlameColor ("Crimson wind", Color) = (0.38,0.012,0.035,1)
        _HotColor ("Red filament", Color) = (0.82,0.065,0.085,1)
        _SourceU ("Foot source U", Range(0.1,0.9)) = 0.66
        _SourceV ("Foot source V", Range(0.1,0.9)) = 0.30
        _FlowAngle ("Rise angle from left", Range(5,80)) = 45
        _FlowLength ("Flow length in UV", Range(0.2,1)) = 0.68
        _FlowWidth ("Winding half span in UV", Range(0.04,0.35)) = 0.17
        _RibbonWidth ("Wind ribbon width in UV", Range(0.005,0.08)) = 0.018
        _RibbonCount ("Wind ribbon count", Range(1,8)) = 3
        _StartFeather ("Distributed entry softness", Range(0.05,0.4)) = 0.22
        _FlowSpeed ("Transport speed", Range(0,4)) = 1.25
        _NoiseScale ("Wind detail scale", Range(0.5,4)) = 1.4
        _Curl ("Curl strength", Range(0,1.5)) = 0.9
        _Erosion ("Wind gaps", Range(0,1)) = 0.65
        _FadeStart ("First dissolve region", Range(0,1)) = 0.12
        _DissolveSpeed ("Node lifecycle speed", Range(0,6)) = 1.1
        _DissolveNodes ("Dissolve node count", Range(1,8)) = 6
        _Heat ("Red filament intensity", Range(0,3)) = 1.15
        _Brightness ("Whole wind brightness", Range(0,3)) = 1
        _Glow ("Soft fringe", Range(0,1)) = 0.12
        [Toggle] _UseRealTime ("Animate while game paused", Float) = 1
        [HideInInspector] _PreviewClockEnabled ("Preview clock enabled", Float) = 0
        [HideInInspector] _PreviewSeconds ("Preview seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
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
            #include "DeathBowWindCommon.cginc"
            sampler2D _MainTex,_StartTex;
            float4 _Color,_DeepColor,_FlameColor,_HotColor;
            float _CanvasAspect,_BodyAimSide,_FlowSeed,_PreviewNodeMode;
            float _SourceU,_SourceV,_FlowAngle,_FlowLength,_FlowWidth,_RibbonWidth,_RibbonCount,_StartFeather;
            float _FlowSpeed,_NoiseScale,_Curl,_Erosion,_Heat,_Brightness,_Glow;
            float _FadeStart,_DissolveSpeed,_DissolveNodes,_UseRealTime,_PreviewClockEnabled,_PreviewSeconds;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            float BodyFbm(float2 p)
            {
                return WindNoise(p)*.58+WindNoise(p*2.03+7.4)*.28+WindNoise(p*4.11+18.2)*.14;
            }
            float BodyNodeMask(float along,float across,float seconds)
            {
                if(_Erosion<=0||along<=_FadeStart||_FadeStart>=.999)return 1;
                float result=1;
                int count=(int)floor(_DissolveNodes+.5);
                [loop] for(int node=0;node<8;node++)
                {
                    if(node>=count)break;
                    float clock=seconds*_DissolveSpeed+WindHash(float2(node+_FlowSeed,3.71));
                    float cycle=floor(clock),age=frac(clock);
                    float r1=WindHash(float2(node*7.13+_FlowSeed,cycle+5.19));
                    float r2=WindHash(float2(node+19.7+_FlowSeed,cycle*1.91+2.4));
                    float center=lerp(_FadeStart,.98,(node+.2+r1*.6)/max(_DissolveNodes,1));
                    float radius=.16+r1*.08;
                    float2 local=float2((along-center)/radius,(across-(r2-.5)*.9)/.45);
                    if(abs(local.x)>2.5||abs(local.y)>2.5)continue;
                    float life=sin(age*3.14159265);life*=life;
                    float support=exp2(-dot(local,local)*1.5);
                    float grain=WindNoise(float2(along*19,across*9)+float2(node*4.7+_FlowSeed,cycle*3.1));
                    // 宽过渡先降低局部密度，再在生命周期峰值清空中心；连续噪声打散柔边。
                    float cut=smoothstep(.03,1.0,life*support*_Erosion*1.7*(.85+grain*.3));
                    float region=smoothstep(_FadeStart,_FadeStart+.06,along);
                    result*=1-cut*region;
                }
                return result;
            }
            float4 BodyWind(float2 uv,float facing,float seconds)
            {
                float transportSeconds=_PreviewNodeMode>.5?0:seconds;
                float horizontal=abs(facing);
                float angle = lerp(90.0,_FlowAngle,horizontal)*0.0174532924;
                float2 direction = float2(-cos(angle),sin(angle));
                float2 side = float2(direction.y,-direction.x);
                float2 source=float2(0.5+(_SourceU-0.5)*horizontal,_SourceV);
                float2 relative = uv-source;
                float pathLength=_FlowLength*sin(radians(_FlowAngle))/max(sin(angle),0.01);
                relative.x *= _CanvasAspect;
                float along = dot(relative,direction);
                float across = dot(relative,side);
                float rise = along/pathLength;
                // 弯曲、细纹和透明破碎沿同一坐标输送，局部流向保持右下至左上。
                float2 transport = float2(across*16.0,along*8.0-transportSeconds*_FlowSpeed)*_NoiseScale+_FlowSeed*0.073;
                float2 warp = float2(BodyFbm(transport*0.55+5.7),BodyFbm(transport*0.55+21.3))-0.5;
                float2 field = transport+warp*(_Curl*3.1);
                float n = BodyFbm(field);
                float tail = 1.0-smoothstep(0.68,1.0,rise);
                float span = _FlowWidth*(0.42+0.58*smoothstep(-0.12,0.4,rise));
                // 全幅源图只作一次映射，保留上下不同的原生轮廓。
                float2 shapeUv = float2(1.0-rise,0.5+across/(_FlowWidth*2.0));
                float2 rollingUv = shapeUv*_NoiseScale+float2(transportSeconds*_FlowSpeed*0.16,transportSeconds*_FlowSpeed*0.025);
                float texNoise = tex2D(_StartTex,rollingUv).r;
                float2 distorted = shapeUv+(float2(texNoise,n)-0.5)*0.065*_Curl;
                float3 sheet = tex2D(_MainTex,saturate(distorted)).rgb;
                float inside = step(0.0,distorted.x)*step(distorted.x,1.0)*step(0.0,distorted.y)*step(distorted.y,1.0);
                float sheetMask = max(sheet.r,max(sheet.g,sheet.b))*inside;
                float entryFade = smoothstep(-0.06,0.13,rise);
                float sheetAlpha = pow(saturate(sheetMask),0.85)*entryFade*tail*lerp(1.0,smoothstep(0.12,0.7,texNoise),_Erosion)*0.9;
                float3 sheetColor = lerp(_DeepColor.rgb*_DeepColor.a,_FlameColor.rgb*_FlameColor.a,saturate(sheetMask*1.8));
                float3 premul = sheetColor*sheetAlpha;
                float alpha = sheetAlpha;
                int count = (int)floor(_RibbonCount+0.5);
                [loop] for (int ribbon=0; ribbon<8; ribbon++)
                {
                    if (ribbon>=count) break;
                    float index = (float)ribbon;
                    float phase = index*2.43;
                    float curve = sin(transport.y*1.1+phase+warp.y*_Curl*2.2)*span*_Curl*(0.7+0.3*n);
                    curve += warp.x*span*_Curl*0.5;
                    float distance = across-curve;
                    float detail = WindNoise(field*1.7+index*11.3);
                    float width = _RibbonWidth*(0.65+detail*0.7)*(1.0-rise*0.35)*(0.75+index*0.25);
                    width = max(width,fwidth(distance)*0.8);
                    float core = exp2(-pow(distance/width,2.0)*2.4);
                    float mist = exp2(-pow(distance/(width*3.2),2.0)*2.0);

                    // 各股风带在不同位置渐入，噪声继续打散起始边缘；尾段统一柔和淡出。
                    float entry = rise+0.04-index*0.055+(detail-0.5)*_StartFeather*1.5;
                    float start = smoothstep(-_StartFeather,_StartFeather,entry);
                    float breaks = lerp(1.0,smoothstep(0.18,0.62,detail),_Erosion);
                    float a = saturate(core*0.22+mist*(0.40+_Glow*0.3))*start*tail*breaks;
                    float3 rgb = lerp(_DeepColor.rgb*_DeepColor.a,_FlameColor.rgb*_FlameColor.a,0.4+0.6*n);
                    rgb += _HotColor.rgb*_HotColor.a*core*(0.3+detail*0.45)*_Heat;
                    premul += rgb*a*(1.0-alpha);
                    alpha += a*(1.0-alpha);
                }
                float3 color = 1.0-exp2(-premul/max(alpha,0.00001)*1.6*_Brightness);
                float border = smoothstep(0.0,0.035,uv.x)*(1.0-smoothstep(0.965,1.0,uv.x))
                    *smoothstep(0.0,0.035,uv.y)*(1.0-smoothstep(0.965,1.0,uv.y));
                float nodes=BodyNodeMask(rise,across/max(_FlowWidth*2,.01),seconds);
                return float4(color*_Color.rgb,alpha*nodes*border*_Color.a);
            }
            float4 frag(v2f i):SV_Target
            {
                float seconds=_PreviewClockEnabled>.5?_PreviewSeconds:(_UseRealTime>.5?_Time.y:0);
                float facing=clamp(_BodyAimSide,-1,1);
                float2 uv=i.uv;if(facing<0)uv.x=1-uv.x;
                float4 a=BodyWind(uv,facing,seconds);
                // 在南北朝向交界混合两张完整风形，避免不对称图案瞬间翻面。
                if(abs(facing)<0.2)
                {
                    float4 b=BodyWind(float2(1-uv.x,uv.y),facing,seconds);
                    float w=0.5+0.5*smoothstep(0,0.2,abs(facing));
                    float alpha=lerp(b.a,a.a,w);
                    float3 rgb=lerp(b.rgb*b.a,a.rgb*a.a,w)/max(alpha,0.00001);
                    return float4(rgb,alpha);
                }
                return a;
            }
            ENDCG
        }
    }
    Fallback Off
}
