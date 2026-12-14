Shader "Guardian/Discharge"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FaultNoise.hlsl"
            struct Data { float4 p:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float3 pos:TEXCOORD2; };
            Data vert(float4 p:POSITION,float3 n:NORMAL)
            {
                Data o;
                o.world=TransformObjectToWorld(p.xyz);
                o.p=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(n);
                o.pos=p.xyz;
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float3 eye=normalize(_WorldSpaceCameraPos.xyz-i.world);
                float center=saturate(dot(eye,normalize(i.n)));
                float a=atan2(i.pos.z,i.pos.x);
                float2 flow=float2(5*i.pos.y-_Time.y*3,10*a+sin(i.pos.y*17+_Time.y*10));
                float filaments=rock(flow)+.35*rock(flow*3.9);
                float plasma=pow(center,9)*(.48+filaments);
                float wave=pow(saturate(.5+.5*cos(a*17+i.pos.y*24-_Time.y*18+filaments*4)),5);
                half3 col=lerp(half3(.13,.002,.32),half3(1,.002,.34),filaments);
                col+=half3(1,.81,.98)*plasma*2.65+half3(.83,.15,.61)*wave;
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
