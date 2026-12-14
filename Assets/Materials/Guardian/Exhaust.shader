Shader "Guardian/Exhaust"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FaultNoise.hlsl"
            struct Data { float4 p:SV_POSITION; float2 uv:TEXCOORD0; };
            Data vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                Data o;
                o.p=TransformObjectToHClip(p.xyz);
                o.uv=uv;
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float2 p=i.uv*float2(4,6);
                float f=rock(p+float2(_Time.y*9,0))+.4*rock(p*2.62+_Time.y*3);
                float film=saturate(1-abs(2*i.uv.y-1));
                float core=saturate(film*1.39+f*.62-i.uv.x*.93-.27);
                return half4(half3(3.6,1.23*core,.095)*core*film,0);
            }
            ENDHLSL
        }
    }
}
