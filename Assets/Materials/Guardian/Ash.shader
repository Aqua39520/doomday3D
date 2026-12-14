Shader "Guardian/Soft Ash"
{
    Properties { _Color("Color",Color)=(.03,.01,.04,.5) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 col:COLOR; };
            Vary vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 col:COLOR)
            {
                Vary o;
                o.pos=TransformObjectToHClip(p.xyz);
                o.uv=2*uv-1;
                o.col=col;
                return o;
            }
            half4 frag(Vary i):SV_Target
            {
                float w=saturate(1-dot(i.uv,i.uv));
                return i.col*_Color*half4(1,1,1,w*w);
            }
            ENDHLSL
        }
    }
}
