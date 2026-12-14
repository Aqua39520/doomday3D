Shader "Guardian/Abyss Rift"
{
    Properties { _Tint("Horizon",Color)=(1,.01,.21,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END
            struct Vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Vary vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                Vary o;
                o.pos=TransformObjectToHClip(p.xyz);
                o.uv=2*uv-1;
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p)
            {
                float2 a=floor(p), b=frac(p);
                b=b*b*(3-2*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),
                    lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
            }
            half4 frag(Vary i):SV_Target
            {
                float r=length(i.uv);
                clip(1-r);
                float a=atan2(i.uv.y,i.uv.x)+3.9*r-_Time.y*.22;
                float2 w=float2(cos(a),sin(a))*r;
                float dust=noise(w*9)+.54*noise(w*24+_Time.y*.42)+.23*noise(w*55);
                float bend=r+(dust-.8)*.052;
                float rim=exp(-88*abs(bend-.7))+.29*exp(-42*abs(bend-.765));
                float flow=.18+.82*smoothstep(.25,1.6,dust);
                float disc=smoothstep(.56,.69,bend)*(1-smoothstep(.72,1,bend));
                float threads=.5+.5*sin(165*bend+a*4+_Time.y*2+dust*4);
                half3 col=half3(.003,.001,.012)+_Tint.rgb*(rim*4.5+disc*flow*(.54+threads*.76));
                col+=float3(.25,.018,.56)*dust*disc;
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
