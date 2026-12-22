Shader "BattleRoyaleX/ArenaStone"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _RoyaleZone;
            float _District;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; };
            V vert(A v) { V o; o.world=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.world); return o; }
            float tileHash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.1030,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float fleck(float2 p)
            {
                float2 a=floor(p), t=frac(p);
                t=t*t*(3-2*t);
                return lerp(lerp(tileHash(a),tileHash(a+float2(1,0)),t.x),
                            lerp(tileHash(a+float2(0,1)),tileHash(a+1),t.x),t.y);
            }
            float inlayBand(float v,float width,float aa) { return 1-smoothstep(width,width+aa,abs(v)); }
            half4 frag(V i):SV_Target
            {
                float2 p=i.world.xz;
                bool royale=_RoyaleZone.z>0;
                if(royale) p-=30*floor((p+15)/30);
                float2 q=abs(p);
                float r=length(p), aa=max(.008,length(fwidth(p))*.55);
                float m= fleck(p*.43)*.68+fleck(p*2.8)*.32;
                // Staggered, chamfered slate flags. Worn paths stay lighter than the verges.
                float2 tile=(p+.08*(m-.5))/float2(1.89,1.17);
                tile.x+=tileHash(floor(tile.yy))*2;
                float2 uv=frac(tile)-.5;
                float2 d=(.5-abs(uv))*float2(1.89,1.17);
                float joint=min(min(d.x,d.y),.707*(d.x+d.y-.115));
                float face=smoothstep(.008,.012+aa,joint);
                float bevel=face*(1-smoothstep(.035,.035+aa,joint));
                float road=min(min(q.x,q.y),abs(q.x-q.y)*.65);
                float moss=smoothstep(1.2,3.9,road+2*m-1)*smoothstep(6,11,r);
                moss=max(moss,smoothstep(18,22,max(q.x,q.y)+2*m-1));
                half3 slate=lerp(half3(.053,.089,.121),half3(.095,.141,.164),m);
                slate*=.79+.32*tileHash(floor(tile));
                slate*=.63+.37*face+bevel*(uv.x+uv.y)*.4;
                half3 baseColor=lerp(slate,half3(.016,.044,.048)+m*m*half3(.064,.126,.05),moss*.93);
                // Inlaid compass, cast in tarnished brass with a pale ceramic inner edge.
                float b=max(q.x,q.y), a=min(q.x,q.y);
                float2 diag=float2((b-a)*.7071,(b+a)*.7071);
                float star=min(a+.154*b-.87,diag.x+.155*diag.y-.611);
                float rim=max(inlayBand(r-5.05,.045,aa),inlayBand(r-5.34,.016,aa));
                float sigil=max(inlayBand(star,.026,aa)*smoothstep(.92,1.42,r),inlayBand(r-1.16,.045,aa));
                baseColor*=1-.18*inlayBand(r-5.2,.18,aa)-.12*(1-smoothstep(-.07,.07,star));
                baseColor=lerp(baseColor,half3(.32,.212,.092),max(sigil,rim)*(.3+.43*m));
                baseColor+=half3(.027,.087,.084)*max(inlayBand(r-4.91,.02,aa),inlayBand(r-.98,.018,aa));
                if(royale)
                {
                    half3 palette = _District < .5 ? half3(.52,1.15,.82) :
                        _District < 1.5 ? half3(.91,.78,1.38) : half3(1.52,.84,.55);
                    baseColor*=lerp(half3(1,1,1),palette,smoothstep(1,5,road+m));
                    float2 world=abs(i.world.xz);
                    float lane=min(min(world.x,world.y),abs(world.x-world.y)*.707);
                    float band=inlayBand(lane-2.1,.045,aa)*smoothstep(7,10,length(world));
                    baseColor+=half3(.14,.22,.19)*band*(.65+.35*cos(length(world)*1.32+_Time.y*3));
                    float dist=length(i.world.xz-_RoyaleZone.xy)-_RoyaleZone.z;
                    float ring=inlayBand(dist,.095,aa)+.38*inlayBand(dist+.41,.035,aa);
                    float pulse=.65+.35*cos(_Time.y*(2+_RoyaleZone.w*6));
                    baseColor+=half3(1,.37,.053)*(ring*(.61+.39*pulse)+.12*exp(-abs(dist)*2.3));
                    baseColor+=half3(.032,.011,.003)*(1-smoothstep(-.2,.2,dist));
                }
                else baseColor*=1-.38*smoothstep(20.4,22.5,b);
                Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
                half lighting=0.45+saturate(light.direction.y)*light.shadowAttenuation*0.8;
                return half4(baseColor*lighting,1);
            }
            ENDHLSL
        }
    }
}
