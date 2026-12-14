Shader "Guardian/Corona Glow"
{
    Properties { _Tint("Radiance",Color)=(1,.04,.1,1) }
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
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            struct Data { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
            Data vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR)
            {
                Data o;
                o.p=TransformObjectToHClip(p.xyz);
                o.uv=2*uv-1;
                o.col=col;
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float r=dot(i.uv,i.uv);
                float blur=saturate(1-r);
                float power=blur*blur*(.14+.38*exp(-12*r)+2.8*exp(-53*r));
                return half4(_Tint.rgb*i.col.rgb*power*i.col.a,0);
            }
            ENDHLSL
        }
    }
}
