Shader "BattleRoyaleX/ArcaneTerrain"
{
    Properties
    {
        _Tint ("Energy", Color) = (0.1,0.8,1,1)
        _Kind ("Terrain kind", Float) = 0
        _Contact ("Local contact and time", Vector) = (0,0,-100,0)
        _RegrowAt ("Regeneration time", Float) = -100
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint, _Contact;
                float _Kind, _RegrowAt;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 local:TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = v.positionOS.xyz;
                o.local = p;
                if (_Kind > 4.5)
                {
                    float growth = smoothstep(-2.2,0.0,_Time.y-_RegrowAt);
                    p.xz *= growth;
                    p.x += (.5+p.y)*.035*sin(_Time.y*2.5+p.z*9)*growth;
                    p.y = (p.y+.5)*growth-.5;
                }
                else if (_Kind > 2.5 && _Kind < 3.5)
                {
                    float angle = _Time.y*.54;
                    p.xz = mul(float2x2(cos(angle),-sin(angle),sin(angle),cos(angle)),p.xz);
                    p.y += .06*sin(_Time.y*2.7);
                }
                o.positionCS = TransformObjectToHClip(p);
                o.uv = v.uv;
                return o;
            }
            float band(float d, float width) { return 1-smoothstep(width*.4,width,abs(d)); }
            half4 Frag(Varyings i):SV_Target
            {
                float t = _Time.y, age = t - _Contact.z;
                float flash = saturate(1-age*2.2);
                float2 p = i.uv*2-1;
                float3 tint = _Tint.rgb;
                if (_Kind > 4.5)
                {
                    float h = saturate(i.local.y+.5);
                    float3 leaf = lerp(float3(.014,.055,.045),float3(.13,.47,.21),h*h);
                    float vein = band(p.x-p.y,.12);
                    leaf += float3(.25,.38,.08) * (vein*.33+h*h*h*.75);
                    return half4(leaf+flash*tint*.35, .94);
                }
                if (_Kind > 3.5)
                {
                    float d = length(p), a = atan2(p.y,p.x);
                    float ring = band(d-.89,.03) + band(d-.67,.022);
                    float rays = smoothstep(.65,.86,cos(12*a-t)) * band(d-.78,.081);
                    float chevron = band(abs(p.y*.9-abs(p.x)*.66+.08)-.17,.082)
                        * (1-smoothstep(.28,.42,abs(p.x)));
                    float power = saturate(ring+rays+chevron);
                    float halo = band(d-.8,.23);
                    return half4(tint*(.35+power)+power*.29+flash,
                        saturate(power+.27*halo+flash*band(d-.55,.52)));
                }
                if (_Kind > 2.5)
                {
                    float facet = frac(atan2(i.local.x,i.local.z)*.95493);
                    float rim = band(min(abs(p.x-p.y),abs(p.x+p.y)),.07);
                    float light = .37+.29*facet+.20*sin(t*2.3+i.local.z*11)+.48*(i.local.y+.38);
                    return half4(tint*light+rim*.42+flash, .91);
                }
                // Shared collision footprint, three distinct readable silhouettes and motion cues.
                float2 q = p*float2(2,1);
                float edge = max(abs(q.y),abs(q.x)-1);
                float trace = band(edge-.97,.032);
                float glow = band(edge-.97,.17);
                float strength = .0;
                if (_Kind < .5)
                {
                    float wave = sin(q.x*4+t*1.7)*.09+sin(q.x*7-t)*.042;
                    float flow = abs(frac(q.y*1.6+wave-t*.32)-.5);
                    strength = band(flow,.042)*.48+band(flow,.18)*.14;
                }
                else if (_Kind < 1.5)
                {
                    float2 cells = abs(frac(float2(q.x+q.y,q.x-q.y)*.83)-.5);
                    float ridge = min(cells.x,cells.y);
                    float sheen = band(frac((q.x+q.y*.47)*.27-t*.23)-.5,.14);
                    strength = band(ridge,.027)*.58+sheen*.44;
                    tint = lerp(tint,float3(.1,.68,1),sheen+cells.y*.4);
                }
                else
                {
                    float lift = frac((q.y-.52*abs(q.x))*.94-t*.62);
                    strength = band(lift-.55,.05)*.76 + band(lift-.55,.28)*.22;
                    tint = lerp(tint,float3(1,.72,.1),strength);
                }
                float distanceToContact = length(q-_Contact.xy*float2(4,2));
                float pulse = flash*(band(distanceToContact-age*5,.13)+.42);
                float light = strength+glow*.35+trace*.65+pulse;
                return half4(tint*(.55+light)+.55*trace+pulse, saturate(.11+light*.79));
            }
            ENDHLSL
        }
    }
}
