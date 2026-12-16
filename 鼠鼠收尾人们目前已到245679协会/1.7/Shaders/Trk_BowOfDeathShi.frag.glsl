#version 450
layout(binding = 7, set = 2)
uniform sampler2D _Motion; // @default = black // @vertex
float RU_CompatSmoothstep(float low, float high, float x) {
    if (low == high) return step(low, x);
    float t = clamp((x - low) / (high - low), 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
vec2 RU_CompatSmoothstep(vec2 low, vec2 high, vec2 x) {
    return vec2(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y));
}
vec2 RU_CompatSmoothstep(float low, float high, vec2 x) { return RU_CompatSmoothstep(vec2(low), vec2(high), x); }
vec3 RU_CompatSmoothstep(vec3 low, vec3 high, vec3 x) {
    return vec3(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z));
}
vec3 RU_CompatSmoothstep(float low, float high, vec3 x) { return RU_CompatSmoothstep(vec3(low), vec3(high), x); }
vec4 RU_CompatSmoothstep(vec4 low, vec4 high, vec4 x) {
    return vec4(RU_CompatSmoothstep(low.x, high.x, x.x), RU_CompatSmoothstep(low.y, high.y, x.y), RU_CompatSmoothstep(low.z, high.z, x.z), RU_CompatSmoothstep(low.w, high.w, x.w));
}
vec4 RU_CompatSmoothstep(float low, float high, vec4 x) { return RU_CompatSmoothstep(vec4(low), vec4(high), x); }


#line 56 0
struct RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    vec4 _Fx; // @default = vec4(0, 1, 0, 0)
};


#line 60
layout(binding = 0, set = 2, std140) uniform block_RU_MaterialData_0
{
    vec4 _Color; // @default = vec4(1, 1, 1, 1) @color
    vec4 _Fx; // @default = vec4(0, 1, 0, 0)
}RU_Material_0;

#line 86
layout(binding = 5, set = 2)
uniform sampler2D _MainTex; // @default = black


#line 88



#line 108
layout(binding = 9, set = 2)
uniform sampler2D _Slash; // @default = black


#line 110



#line 75
layout(binding = 3, set = 2)
uniform sampler2D _Flow; // @default = gray


#line 77



#line 64
layout(binding = 1, set = 2)
uniform sampler2D _Erode; // @default = gray


#line 66



#line 130
layout(binding = 13, set = 2)
uniform sampler2D _Warp; // @default = gray


#line 132



#line 119
layout(binding = 11, set = 2)
uniform sampler2D _Trail; // @default = black


#line 121



#line 14946 1
float saturate_0(float x_0)
{

#line 14954
    return clamp(x_0, 0.0, 1.0);
}


#line 90 0
vec4 RU_tex2D_MainTex_0(vec2 uv_0)
{

#line 90
    return (texture(_MainTex, (vec2(uv_0.x, 1.0 - uv_0.y))));
}


#line 112
vec4 RU_tex2D_Slash_0(vec2 uv_1)
{

#line 112
    return (texture(_Slash, (vec2(uv_1.x, 1.0 - uv_1.y))));
}


#line 79
vec4 RU_tex2D_Flow_0(vec2 uv_2)
{

#line 79
    return (texture(_Flow, (vec2(uv_2.x, 1.0 - uv_2.y))));
}


#line 68
vec4 RU_tex2D_Erode_0(vec2 uv_3)
{

#line 68
    return (texture(_Erode, (vec2(uv_3.x, 1.0 - uv_3.y))));
}


#line 134
vec4 RU_tex2D_Warp_0(vec2 uv_4)
{

#line 134
    return (texture(_Warp, (vec2(uv_4.x, 1.0 - uv_4.y))));
}


#line 123
vec4 RU_tex2D_Trail_0(vec2 uv_5)
{

#line 123
    return (texture(_Trail, (vec2(uv_5.x, 1.0 - uv_5.y))));
}


#line 123
layout(location = 0)
out vec4 entryPointParam_frag_0;


#line 123
layout(location = 1) in vec2 i_uv_0; // @vertex TexCoord0 optional


#line 123
layout(location = 5) in vec4 i_params0_0; // @vertex TexCoord1 optional


#line 123
layout(location = 6) in float i_height_0; // @vertex TexCoord2 optional


#line 149
void main()
{

#line 149
    float kind_0 = i_params0_0.x;

#line 149
    float red_0 = i_params0_0.y;

#line 149
    float alpha_0 = i_params0_0.z;

#line 149
    float clock_0 = (RU_Material_0._Fx.x + 1.0) / 60.0;

#line 149
    bool _S1 = kind_0 < 0.5;

#line 149
    bool _S2;

#line 149
    if(_S1)
    {

#line 149
        _S2 = true;

#line 149
    }
    else
    {

#line 149
        if(kind_0 > 3.5)
        {

#line 149
            _S2 = kind_0 < 4.5;

#line 149
        }
        else
        {

#line 149
            _S2 = false;

#line 149
        }

#line 149
    }

#line 149
    vec3 rgb_0;

#line 149
    float alpha_1;

#line 149
    if(_S2)
    {

#line 149
        float m_0 = RU_tex2D_MainTex_0(i_uv_0).x;

#line 149
        vec3 _S3 = vec3(red_0 * (1.0 + 4.0 * m_0), 0.0, 0.0);

#line 149
        if(_S1)
        {

#line 149
            alpha_1 = saturate_0(i_height_0 * 8.0);

#line 149
        }
        else
        {

#line 149
            alpha_1 = 1.0;

#line 149
        }

#line 149
        float alpha_2 = alpha_0 * (m_0 * alpha_1);

#line 149
        rgb_0 = _S3;

#line 149
        alpha_1 = alpha_2;

#line 149
    }
    else
    {

#line 149
        if(kind_0 > 2.5)
        {

#line 149
            _S2 = kind_0 < 3.5;

#line 149
        }
        else
        {

#line 149
            _S2 = false;

#line 149
        }

#line 149
        if(_S2)
        {

#line 149
            float m_1 = RU_tex2D_Slash_0(i_uv_0).x;

#line 149
            float alpha_3 = alpha_0 * (m_1 * RU_CompatSmoothstep(0.5, 1.0, m_1 + i_params0_0.w));

#line 149
            rgb_0 = vec3(red_0, 0.13725490868091583, 0.13725490868091583) * (3.0 * m_1) - 1.25 * (1.0 - m_1);

#line 149
            alpha_1 = alpha_3;

#line 149
        }
        else
        {

#line 149
            if(kind_0 > 1.5)
            {

#line 149
                _S2 = kind_0 < 2.5;

#line 149
            }
            else
            {

#line 149
                _S2 = false;

#line 149
            }

#line 149
            if(_S2)
            {

#line 149
                _S2 = true;

#line 149
            }
            else
            {

#line 149
                if(kind_0 > 4.5)
                {

#line 149
                    _S2 = kind_0 < 5.5;

#line 149
                }
                else
                {

#line 149
                    _S2 = false;

#line 149
                }

#line 149
            }

#line 149
            if(_S2)
            {

#line 149
                bool body_0 = kind_0 < 2.5;

#line 149
                if(body_0)
                {

#line 149
                    alpha_1 = -0.20000000298023224 * i_uv_0.y;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 0.0;

#line 149
                }

#line 149
                vec2 q_0 = i_uv_0 + vec2(alpha_1, 0.0);

#line 149
                vec2 n_0 = (RU_tex2D_Flow_0(q_0 * vec2(6.0, 0.40000000596046448) + vec2(0.0, fract(clock_0 * 0.69999998807907104))).xy - 0.5) * 0.05000000074505806;

#line 149
                vec2 _S4 = q_0 + n_0;

#line 149
                if(body_0)
                {

#line 149
                    alpha_1 = 0.80000001192092896;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 0.5;

#line 149
                }

#line 149
                vec2 _S5 = _S4 * vec2(5.0, alpha_1);

#line 149
                if(body_0)
                {

#line 149
                    alpha_1 = 0.5;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 0.69999998807907104;

#line 149
                }

#line 149
                float d_0 = RU_tex2D_Erode_0(_S5 + vec2(0.0, fract(clock_0 * alpha_1))).x;

#line 149
                vec2 _S6 = q_0 + n_0 * 0.51499998569488525;

#line 149
                if(body_0)
                {

#line 149
                    alpha_1 = 0.5;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 1.0;

#line 149
                }

#line 149
                vec2 _S7 = _S6 * vec2(2.0, alpha_1);

#line 149
                vec2 _S8;

#line 149
                if(body_0)
                {

#line 149
                    _S8 = vec2(0.01999999955296516, 0.30000001192092896);

#line 149
                }
                else
                {

#line 149
                    _S8 = vec2(0.0, -0.07000000029802322);

#line 149
                }

#line 149
                float m_2 = RU_tex2D_MainTex_0(_S7 + _S8).x;

#line 149
                if(body_0)
                {

#line 149
                    alpha_1 = 1.0 + m_2;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 1.0;

#line 149
                }

#line 149
                vec3 _S9 = vec3(red_0 * alpha_1, 0.0, 0.0);

#line 149
                if(body_0)
                {

#line 149
                    alpha_1 = 0.210999995470047;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 0.65100002288818359;

#line 149
                }

#line 149
                float _S10 = m_2 * d_0;

#line 149
                float _S11;

#line 149
                if(body_0)
                {

#line 149
                    _S11 = 0.40000000596046448;

#line 149
                }
                else
                {

#line 149
                    _S11 = 0.61000001430511475;

#line 149
                }

#line 149
                float alpha_4 = alpha_0 * (m_2 * RU_CompatSmoothstep(alpha_1, 1.0, _S10 + _S11) * saturate_0(i_height_0 * 2.0));

#line 149
                rgb_0 = _S9;

#line 149
                alpha_1 = alpha_4;

#line 149
            }
            else
            {

#line 149
                bool body_1 = kind_0 < 1.5;

#line 149
                if(body_1)
                {

#line 149
                    if(kind_0 < 1.125)
                    {

#line 149
                        rgb_0 = vec3(0.44154125452041626, 0.24976840615272522, 0.53571373224258423);

#line 149
                    }
                    else
                    {

#line 149
                        rgb_0 = vec3(0.27693715691566467, 0.34139087796211243, 0.9743732213973999);

#line 149
                    }

#line 149
                }
                else
                {

#line 149
                    if(kind_0 < 6.125)
                    {

#line 149
                        rgb_0 = vec3(0.8905031681060791, 0.57749933004379272, 0.22266808152198792);

#line 149
                    }
                    else
                    {

#line 149
                        rgb_0 = vec3(0.65566784143447876, 0.34822633862495422, 0.20058277249336243);

#line 149
                    }

#line 149
                }

#line 149
                vec2 p_0 = (i_uv_0 - 0.5) * (1.0 + (RU_tex2D_Warp_0(i_uv_0 * vec2(0.80000001192092896, 1.0) + vec2(fract(-0.69999998807907104 * clock_0), 0.0) + rgb_0.yz).xy - 0.5)) + 0.5;

#line 149
                float m_3 = RU_tex2D_Trail_0(vec2(p_0.x * 0.5 + rgb_0.x + fract(-0.5 * clock_0), clamp(p_0.y, 0.00097699998877943, 0.99902302026748657))).x;

#line 149
                float d_1 = RU_tex2D_MainTex_0(i_uv_0).x;

#line 149
                float _S12 = red_0 * m_3;

#line 149
                if(body_1)
                {

#line 149
                    alpha_1 = 1.5;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 0.5;

#line 149
                }

#line 149
                vec3 _S13 = vec3(_S12 * alpha_1, 0.0, 0.0);

#line 149
                float _S14 = m_3 * d_1;

#line 149
                if(body_1)
                {

#line 149
                    alpha_1 = 0.14000000059604645;

#line 149
                }
                else
                {

#line 149
                    alpha_1 = 0.5;

#line 149
                }

#line 149
                float alpha_5 = alpha_0 * (m_3 * RU_CompatSmoothstep(0.0, 1.0, _S14 + alpha_1) * saturate_0(i_height_0 * 2.0));

#line 149
                rgb_0 = _S13;

#line 149
                alpha_1 = alpha_5;

#line 149
            }

#line 149
        }

#line 149
    }

#line 149
    entryPointParam_frag_0 = vec4(rgb_0, alpha_1) * RU_Material_0._Color;

#line 149
    return;
}


// @rimunity-host-matrices 1
