Shader "RV/VillageSky" {
    Properties {
        _SunDir ("Sun", Vector) = (-.32,.29,.9,0)
        _Weather ("Cloud coverage", Range(0,1)) = .5
        _Wind ("Wind", Float) = 0
    }
    SubShader {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma editor_sync_compilation
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _SunDir;
            float _Weather, _Wind;
            struct SkyRay {float4 pos:SV_POSITION; float3 ray:TEXCOORD0;};
            SkyRay vert(float4 position:POSITION) {
                SkyRay o;
                o.pos=TransformObjectToHClip(position.xyz);
                o.ray=position.xyz;
                return o;
            }
            float hash(float2 p){
                float3 q=frac(p.xyx*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float noise(float2 p){
                float2 a=floor(p), b=frac(p);
                b=b*b*(3.-2.*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),
                    lerp(hash(a+float2(0,1)),hash(a+1.),b.x),b.y);
            }
            float clouds(float2 p){
                return .54*noise(p)+.28*noise(p*2.12+3.)+.13*noise(p*4.53)+.05*noise(p*9.1);
            }
            half4 frag(SkyRay i):SV_Target{
                float3 d=normalize(i.ray);
                float h=saturate(d.y);
                float3 sun=normalize(_SunDir.xyz);
                float r=length(d-sun);
                float glow=exp(-r*4.);
                float3 sky=lerp(float3(.77,.89,.96),float3(.052,.326,.72),smoothstep(.0,.53,pow(h,.75)));
                sky=lerp(sky,float3(.046,.38,.50),smoothstep(.0,.26,-d.y));
                sky+=float3(.46,.24,.045)*glow;
                if(d.y>0.012){
                    float2 p=d.xz/(h+.085);
                    p=float2(p.x*.76,p.y)*1.34+float2(_Wind,.21*_Wind);
                    float front=clouds(p);
                    float high=clouds(p*.67+float2(9.1,-.47*_Wind));
                    float edge=.645-.136*_Weather;
                    float fade=smoothstep(.012,.115,h);
                    float3 white=float3(1.,.986,.911);
                    sky=lerp(sky,white,fade*.42*smoothstep(.514,.65,high));
                    float shade=smoothstep(edge-.055,edge+.054,clouds(p+float2(.025,-.090)));
                    float3 cloud=lerp(float3(.57,.735,.85),white,shade);
                    cloud+=float3(.32,.22,.08)*glow;
                    float alpha=fade*smoothstep(edge-.012,edge+.012,front);
                    sky=lerp(sky,cloud,alpha*(1.-.67*exp(-r*9.)));
                }
                sky+=float3(.75,.35,.045)*exp(-r*15.);
                sky=lerp(sky,float3(1.85,1.55,.91),1.-smoothstep(.041,.044,r));
                #ifdef UNITY_COLORSPACE_GAMMA
                sky=sqrt(saturate(sky));
                #endif
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}