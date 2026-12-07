// 多层完整风形从固定箭尖向头肩后方展开，独立随机节点控制真正的局部消失与再生。
// 各层保留原图上下差异，几何范围与节点时间独立。
Shader "Trk/BowOfDeathAimCharge"
{
    Properties
    {
        _MainTex ("Whole wind silhouette", 2D) = "black" {}
        _StartTex ("Seamless noise (runtime bound)", 2D) = "gray" {}
        [HideInInspector] _FlowSeed ("Instance seed", Float) = 0
        [HideInInspector] _PreviewNodeMode ("Node diagnostic", Float) = 0
        _LayerCount ("Whole wind layers", Range(1,6)) = 3
        _DissolveNodes ("Dissolve node count", Range(1,8)) = 6
        _Color ("Mote tint and alpha", Color) = (1,1,1,1)
        _DeepColor ("Dark red", Color) = (0.1,0.002,0.009,1)
        _HotColor ("Bright red", Color) = (0.8,0.035,0.055,1)
        _HeadU ("Head anchor U", Range(0.6,0.95)) = 0.79
        _HeadV ("Head anchor V", Range(0.15,0.85)) = 0.5
        _FlowLength ("Wind extent", Range(0.2,0.95)) = 0.42
        _FlowWidth ("Wind sheet width", Range(0.1,0.8)) = 0.20
        _InwardCurve ("Inward sheet curvature", Range(0,0.12)) = 0.025
        _GroupSeparation ("Symmetric vertical group translation", Range(0,0.3)) = 0
        _AngleOffset ("Wind angle (degrees)", Range(-45,45)) = 10
        [HideInInspector] _CanvasAspect ("Canvas width / height", Float) = 1
        _PannerX ("Noise UV speed X", Range(-2,2)) = 0.3333333
        _PannerY ("Noise UV speed Y", Range(-2,2)) = 0.04
        _NoiseScale ("Noise tiling", Range(0.5,8)) = 2.5
        _NoiseStrength ("UV distortion", Range(0,0.2)) = 0.055
        _Erosion ("Moving mask breakup", Range(0,1)) = 0.45
        _FadeStart ("Dissipation starts (head 0, tail 1)", Range(0,1)) = 0.2
        _DissolveSpeed ("Dissipation playback speed", Range(0,6)) = 0.75
        _ShapeContrast ("Wind mask contrast", Range(0.3,3)) = 1.4
        _Opacity ("Layer opacity", Range(0,1)) = 0.85
        _CoreRadius ("Head glow radius", Range(0.02,0.25)) = 0.1
        _CoreBrightness ("Head glow strength", Range(0,3)) = 0
        _Brightness ("Brightness (0 to 200%)", Range(0,0.8)) = 0.34
        [Toggle] _UseRealTime ("Animate while game paused", Float) = 1
        _PreviewClockEnabled ("Preview clock enabled", Float) = 0
        _PreviewSeconds ("Preview seconds", Float) = 0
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
            float4 _Color,_DeepColor,_HotColor;
            float _CanvasAspect,_FlowSeed,_PreviewNodeMode,_LayerCount,_DissolveNodes;
            float _HeadU,_HeadV,_FlowLength,_FlowWidth,_AngleOffset,_InwardCurve,_GroupSeparation;
            float _PannerX,_PannerY,_NoiseScale,_NoiseStrength,_Erosion;
            float _FadeStart,_DissolveSpeed,_ShapeContrast,_Opacity,_CoreRadius,_CoreBrightness,_Brightness;
            float _UseRealTime,_PreviewClockEnabled,_PreviewSeconds;
            struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
            struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
            v2f vert(appdata v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            float FlowPacket(float age,float t)
            {
                float front=age*1.55-0.25;
                float life=smoothstep(0.0,0.10,age)*(1.0-smoothstep(0.88,1.0,age));
                return life*smoothstep(front-.5,front-.05,t)*(1.0-smoothstep(front+.05,front+.55,t));
            }
            float4 frag(v2f i):SV_Target
            {
                float seconds=_PreviewClockEnabled>.5?_PreviewSeconds:(_UseRealTime>.5?_Time.y:0);
                float2 delta=float2((i.uv.x-_HeadU)*_CanvasAspect,i.uv.y-_HeadV);
                float3 premul=0;float alpha=0;
                int count=(int)floor(_LayerCount+0.5);
                [loop] for(int layer=0;layer<6;layer++)
                {
                    if(layer>=count)break;
                    float index=(float)layer;
                    float r1=WindHash(float2(index+_FlowSeed,12.47));
                    float side=(layer%2)==1?-1.0:1.0;
                    float baseDegrees=layer==0?22.0:layer==1?27.0:layer==2?13.0:layer==3?18.0:layer==4?31.0:35.0;
                    float angle=radians(baseDegrees+_AngleOffset);
                    float2 direction=float2(-cos(angle),side*sin(angle));
                    float2 outward=float2(sin(angle),side*cos(angle));
                    float2 groupDelta=delta-float2(0,side*_GroupSeparation);
                    float along=dot(groupDelta,direction);
                    float t=along/(_FlowLength*(layer==2?.84:1.0));
                    float bend=-_InwardCurve*4.0*saturate(t)*(1.0-saturate(t));
                    float across=dot(groupDelta,outward)-bend;
                    float width=_FlowWidth*(layer==2?.75:1.0);
                    if(t<=-.01||t>=1.0||abs(across)>width*(.5+_NoiseStrength*.5))continue;
                    // 单调全幅映射展开中段亮纹，避免亮部压缩在根端；端点仍为完整U=1与U=0。
                    float s=saturate(t);
                    float2 shapeUv=float2(1.0-s-0.14*sin(6.2831853*s),0.5+across/width);
                    float2 noiseUv=shapeUv*_NoiseScale+seconds*float2(_PannerX,_PannerY)+index*float2(.17,.29);
                    float n=tex2D(_StartTex,noiseUv).r,n2=tex2D(_StartTex,noiseUv+float2(.37,.61)).r;
                    float2 distorted=shapeUv+(float2(n,n2)-.5)*_NoiseStrength*smoothstep(.02,.25,t);
                    float mask=pow(WindTextureMask(tex2D(_MainTex,saturate(distorted))),_ShapeContrast*0.8);
                    float inside=step(0,distorted.x)*step(distorted.x,1)*step(0,distorted.y)*step(distorted.y,1);
                    // 完整风片错峰经过头部至尾部，生命周期只调制透明包络，不改变几何长度。
                    float phase=seconds*_DissolveSpeed*0.65+(index+0.2)/max(_LayerCount,1.0)+r1*0.12;
                    float packet=max(FlowPacket(frac(phase),t),FlowPacket(frac(phase+.5),t)*.75);
                    float region=smoothstep(_FadeStart,min(_FadeStart+.08,1.01),t)*saturate(_Erosion/0.45);
                    if(_PreviewNodeMode>.5)region=0;
                    float a=mask*inside*smoothstep(-.01,.07,t)*(1-smoothstep(.78,1,t))*lerp(1.0,.3+.7*packet,region);
                    if(a<=0)continue;
                    float nodes=WindNodeMask(t,across/max(width,0.01),seconds,_DissolveSpeed,_FlowSeed+index*7.19,_FadeStart,_Erosion,_DissolveNodes);
                    a*=nodes*(layer==2?.65:1.0);
                    float3 rgb=lerp(_DeepColor.rgb,_HotColor.rgb,pow(saturate(mask),.7));
                    premul+=rgb*a*(1-alpha);alpha+=a*(1-alpha);
                }
                float core=exp(-dot(delta,delta)/(_CoreRadius*_CoreRadius)*2.2)*_CoreBrightness;
                float3 rgb=premul/max(alpha,.00001)+_HotColor.rgb*core;
                alpha=saturate(alpha+core);
                float edge=smoothstep(0,.025,i.uv.x)*(1-smoothstep(.975,1,i.uv.x))*smoothstep(0,.025,i.uv.y)*(1-smoothstep(.975,1,i.uv.y));
                return float4(rgb*(_Brightness/.4)*_Color.rgb,alpha*edge*_Opacity*_Color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
