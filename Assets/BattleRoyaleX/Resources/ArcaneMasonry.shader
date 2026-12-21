Shader "BattleRoyaleX/ArcaneMasonry"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float3 pos:POSITION; float3 normal:NORMAL; half4 paint:COLOR; float2 motion:TEXCOORD0; };
            struct V { float4 pos:SV_POSITION; half3 rgb:COLOR; };
            V vert(A v)
            {
                V o;
                float3 p=TransformObjectToWorld(v.pos);
                float wave=sin(_Time.y*1.9+p.x*.76+p.z*.47);
                p.xz+=float2(wave,wave*.42)*v.motion.x;
                float3 n=TransformObjectToWorldNormal(v.normal);
                half key=saturate(dot(n,half3(-.52,.78,-.35)));
                half3 lit=half3(.39,.48,.61)+half3(.78,.75,.64)*key;
                o.rgb=v.paint.rgb*(lit+v.motion.y*(1.26+.32*wave));
                o.pos=TransformWorldToHClip(p);
                return o;
            }
            half4 frag(V i):SV_Target { return half4(i.rgb,1); }
            ENDHLSL
        }
    }
}
