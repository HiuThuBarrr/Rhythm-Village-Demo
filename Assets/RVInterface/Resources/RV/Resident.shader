Shader "RV/Resident" {
Properties { _MainTex("Face",2D)="white"{} _Tone("Tint",Color)=(1,1,1,1) _Head("Head",Float)=0 }
SubShader{
Tags {"RenderType"="Opaque" "Queue"="Geometry"}
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct data{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 normal:TEXCOORD1;};
sampler2D _MainTex;float4 _Tone;float _Head;
data vert(appdata_base v){
 data o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy;o.normal=UnityObjectToWorldNormal(v.normal);return o;
}
half4 frag(data i):SV_Target{
 float2 p=float2(i.uv.x,1-i.uv.y)*650;
 half3 tex=_Tone.rgb;
 if(_Head>.5){
  float2 st=(p-float2(336,123))/float2(49,108);
  float2 uv=float2(.049+.035*st.x,.59-.42*st.y);
  float4 face=tex2D(_MainTex,uv);
  float mask=(1-smoothstep(.43,.54,abs(st.x)))*(1-smoothstep(.55,.66,abs(st.y)));
  float hair=1-smoothstep(95,105,p.y);
  if(p.x>370)hair=1-smoothstep(126,147,p.y);
  if(p.x>510)hair=1;
  tex=lerp(tex,float3(.051,.026,.021),hair);
  tex=lerp(tex,face.rgb,mask*face.a);
 }else if(_Tone.r>_Tone.g*3){
   float seam=abs(p.x-63);
   if(seam<1.2&&p.y<246&&p.y>172)tex=float3(.81,.71,.58);
 }
 float diffuse=saturate(dot(normalize(i.normal),normalize(float3(.45,.88,-.4))));
 return half4(tex*(.64+.48*diffuse),1);
}
ENDCG
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
}
}
