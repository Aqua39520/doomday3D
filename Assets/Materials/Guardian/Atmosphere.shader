Shader "Guardian/Storm"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" }
        Pass
        {
            Cull Front ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "FaultNoise.hlsl"
            struct Data { float4 p:SV_POSITION; float3 ray:TEXCOORD0; };
            Data vert(float4 pos:POSITION)
            {
                Data o;
                float3 world=TransformObjectToWorld(pos.xyz);
                o.p=TransformWorldToHClip(world);
                o.ray=world-_WorldSpaceCameraPos.xyz;
                return o;
            }
            half4 frag(Data i):SV_Target
            {
                float3 v=normalize(i.ray);
                float t=_Time.y*.026;
                float2 p=v.xy*float2(4.4,6.2)+v.z*float2(1.4,-.8);
                float2 adv=p+float2(t,-t);
                float density=rock(adv)+.45*rock(p*2.7+float2(0,t))+.19*rock(p*6.9+3*t)+.09*rock(p*19-t);
                float horizon=1-smoothstep(.08,1,abs(v.y-.31));
                float glow=pow(saturate(density*.74),3)*horizon;
                float dust=step(.984,grain(floor(p*65)))*(1-smoothstep(.01,.115,length(frac(p*65)-.5)));
                float3 c=float3(.003,.001,.01)+float3(.19,.012,.14)*glow;
                c+=float3(.16,.038,.35)*pow(saturate(1-density*.85),4)*horizon;
                return half4(c+dust*.6,1);
            }
            ENDHLSL
        }
    }
}
