Shader "BattleRoyaleX/AimPreview"
{
    Properties
    {
        _Affinity ("Element", Color) = (0,0,0,0)
        _Color ("Color", Color) = (0.2,0.9,1,0.85) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; };
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
            half4 _Affinity;
            CBUFFER_END
            Varyings vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.color = i.color; o.color.rgb = lerp(o.color.rgb, _Affinity.rgb * max(o.color.r,max(o.color.g,o.color.b)), _Affinity.a); return o; }
            half4 frag(Varyings i) : SV_Target { return _Color * i.color; }
            ENDHLSL
        }
    }
}
