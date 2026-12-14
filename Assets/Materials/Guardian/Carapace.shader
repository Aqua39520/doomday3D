Shader "Guardian/Carapace"
{
    Properties
    {
        [MainColor] _BaseColor("Pigment", Color)=(.2,.045,.08,1)
        _Fire("Heat", Range(0,1))=.25
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FaultNoise.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Fire;
            CBUFFER_END
            struct Data
            {
                float4 p:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 local:TEXCOORD1;
                float3 n:TEXCOORD2;
            };
            Data vert(float4 p:POSITION,float3 n:NORMAL)
            {
                Data o;
                o.world=TransformObjectToWorld(p.xyz);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.local=p.xyz;
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float2 uv=i.local.xy+i.local.z*float2(.41,-.57);
                float f=rock(uv*2.1)+.39*rock(uv*5.7)+.19*rock(uv*13)+.075*rock(uv*32);
                float plate=abs(f-.76);
                float3 n=normalize(i.n);
                float3 eye=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float e=saturate(dot(n,eye));
                float rim=pow(1-e,3.8);
                float3 l=normalize(float3(.52,.84,-.53));
                float energy=saturate(dot(n,l)*.68+.34);
                float diffuse=(.3+energy*1.84)*(.4+smoothstep(.0,.27,plate)*.76);
                float3 base=_BaseColor.rgb*diffuse;
                float3 color=base+float3(.15,.088,.195)*energy*energy*(.34+plate);
                float gleam=pow(saturate(dot(normalize(l+eye),n)),24)*(.2+plate);
                color+=float3(.32,.15,.11)*gleam;
                color+=lerp(float3(.13,.065,.33),float3(.67,.017,.08),saturate(n.y*.9+.23))*rim;
                float fire=(1-smoothstep(.0,.034,plate))*smoothstep(.42,.79,rock(uv*1.14));
                float pulse=.72+.28*sin(_Time.y*3.2+uv.y*3);
                color+=float3(1,.032,.054)*fire*pulse*_Fire;
                return half4(color*half3(.52,.45,.65)+float3(.51,.007,.06)*fire*pulse*_Fire,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
