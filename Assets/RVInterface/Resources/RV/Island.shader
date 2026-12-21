Shader "RV/IslandFlow" {
Properties { _MainTex ("Palette",2D)="white"{} _Mode("Mode",Float)=0 _Center("Center",Vector)=(0,0,0,0) _Still("Reduce",Float)=0 }
SubShader{
Tags {"RenderType"="Opaque" "Queue"="Geometry"}
Pass{
Cull Off
CGPROGRAM
#pragma target 3.0
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct OUT {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float3 normal:TEXCOORD2;};
float _Mode,_Still;float4 _Center;
sampler2D _MainTex;
OUT vert(appdata_base v){
 OUT o;float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
 if(_Mode<1.5)w.y+=(.027*sin(w.x*2+w.z*3+_Time.y*2.7)+.019*sin(w.x*4-w.z+_Time.y*3.2))*(1-_Still);
 o.pos=mul(UNITY_MATRIX_VP,float4(w,1));o.world=w;o.uv=v.texcoord.xy;o.normal=UnityObjectToWorldNormal(v.normal);return o;
}
float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
float rvNoise(float2 p){float2 i=floor(p);float2 f=frac(p);f=f*f*(3-2*f);
return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
half4 frag(OUT i):SV_Target{
 float t=_Time.y*(1-_Still);float2 p=i.world.xz;
 if(_Mode>1.5){
   float3 rgb=tex2D(_MainTex,i.uv).rgb;
   float3 d=i.world-_Center.xyz;
   float h=d.y/_Center.w;
   float a=atan2(d.z,d.x);
   float u=sin(6*a+1.1*sin(d.y*.64+a*2)+.3*sin(a*13+d.y*2));
   float flow=rvNoise(float2(12*a,d.y*1.8+t*2))*.55+rvNoise(float2(a*26,d.y*3+t*4))*.45;
   float fissure=smoothstep(.87,.99,u+flow*.12)*smoothstep(-.46,-.24,h);
   float hot=max(fissure,max(step(.39,h),smoothstep(.53,.85,rgb.r)*step(.09,rgb.g)*step(rgb.b,.16)));
   float3 lava=lerp(float3(.96,.06,.003),float3(2.4,1.08,.095),smoothstep(.25,.85,flow));
   float diffuse=.53+.45*max(0,dot(i.normal,normalize(float3(.5,.8,-.4))));
   return half4(lerp(rgb*diffuse,lava,hot),1);
 }
 float2 q=p*float2(.78,1.65)+float2(0,t*.85);
 if(_Mode>.5)q=p*1.6+float2(t*.25,t*.3);
 float n=rvNoise(q+rvNoise(q*.72+t*.14))*.72+rvNoise(q*2.2-t*.37)*.28;
 float spark=smoothstep(.785,.88,n);
 float wave=sin(10*length(p-float2(17,28.55))-t*3+n*2);
 float3 col=lerp(float3(.028,.19,.35),float3(.092,.61,.59),n);
 if(_Mode>.5)col=lerp(float3(.032,.33,.43),float3(.25,.78,.69),n+.055*wave);
 return half4(col+float3(.5,.73,.76)*spark,1);
}
ENDCG
}
}
}

