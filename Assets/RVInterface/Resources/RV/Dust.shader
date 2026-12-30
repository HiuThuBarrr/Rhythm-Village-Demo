Shader "RV/WingAndDust" {
Properties { _Tint("Tint",Color)=(1,1,1,1) _Disc("Soft Disc",Float)=1 }
SubShader{
Tags {"Queue"="Transparent" "RenderType"="Transparent"}
ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Tint;float _Disc;
struct V {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
struct O {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;};
O vert(V i){O o;o.vertex=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.color=i.color*_Tint;return o;}
half4 frag(O i):SV_Target{float2 d=i.uv*2-1;float a=1-smoothstep(.13,1,dot(d,d));return half4(i.color.rgb,i.color.a*lerp(1,a,_Disc));}
ENDCG
}
}
}
