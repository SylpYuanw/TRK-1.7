#ifndef DEATH_BOW_WIND_COMMON
#define DEATH_BOW_WIND_COMMON
float WindHash(float2 p)
{
    float3 q=frac(float3(p.x,p.y,p.x)*0.1031);
    q+=dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float WindNoise(float2 p)
{
    float2 cell=floor(p),f=frac(p);f=f*f*(3.0-2.0*f);
    return lerp(lerp(WindHash(cell),WindHash(cell+float2(1,0)),f.x),
                lerp(WindHash(cell+float2(0,1)),WindHash(cell+float2(1,1)),f.x),f.y);
}
// 各空间节点独立出生、扩大、完全清空和再生，中心在半径归零后才更换。
float WindNodeMask(float along,float across,float seconds,float speed,float seed,float start,float erosion,float count)
{
    if(erosion<=0.0||along<=start||start>=0.999)return 1.0;
    float result=1.0;
    int nodes=(int)floor(count+0.5);
    [loop] for(int n=0;n<8;n++)
    {
        if(n>=nodes)break;
        float node=(float)n;
        float clock=seconds*speed+WindHash(float2(node+seed,3.71));
        float cycle=floor(clock),age=frac(clock);
        float r1=WindHash(float2(node*7.13+seed,cycle+5.19));
        float r2=WindHash(float2(node+19.7+seed,cycle*1.91+2.4));
        float center=lerp(start,0.98,(node+0.2+r1*0.6)/max(count,1.0));
        float side=r2<0.5?-1.0:1.0;
        float lateral=0.02+abs(r2-0.5)*0.45;
        float life=smoothstep(0.02,0.22,age)*(1.0-smoothstep(0.65,0.98,age));
        float radius=(0.12+r1*0.11)*life*sqrt(max(erosion,0.0));
        if(radius<0.0001||abs(along-center)>radius*1.65+0.035)continue;
        float bend=(WindNoise(float2(across*5.0+node,seed+cycle))-.5)*0.07*life;
        // 缺口沿流向拉长并向轮廓外侧敞开，内侧逐渐变细，避免封闭圆孔。
        float inward=max(lateral-side*across,0.0);
        float2 delta=float2((along-center+bend)/max(radius,0.0001),inward/max(radius*0.75,0.0001));
        float irregular=(WindNoise(float2(along*31.0,across*15.0)+float2(seed,node*3.7))-.5)*0.6;
        float hole=smoothstep(0.22,1.35,length(delta)+irregular);
        float entry=start+WindNoise(float2(across*6.0+node,seed))*0.025;
        float region=smoothstep(entry,min(entry+0.06,1.06),along);
        // 节点半径和侵蚀深度共同淡入淡出，微小新生节点不产生满深度直缝。
        float strength=smoothstep(0.08,0.45,life);
        result*=lerp(1.0,hole,strength*region);
    }
    return result;
}
float WindTextureMask(float4 c)
{
    return saturate(max(c.r,max(c.g,c.b))*c.a);
}
#endif
