#ifndef GUARDIAN_FAULTS_INCLUDED
#define GUARDIAN_FAULTS_INCLUDED
float grain(float2 p)
{
    float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    return frac((v.x+v.y)*v.z);
}
float rock(float2 p)
{
    float2 a=floor(p), b=frac(p);
    b=b*b*(3-2*b);
    return lerp(lerp(grain(a),grain(a+float2(1,0)),b.x),
        lerp(grain(a+float2(0,1)),grain(a+1),b.x),b.y);
}
#endif
