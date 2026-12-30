Shader "RV/Frost" {
Properties { [PerRendererData] _MainTex ("View", 2D)="white" {} }
SubShader{
Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
Cull Off ZWrite Off ZTest Always
Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct v2f {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
sampler2D _MainTex;
float4 _MainTex_TexelSize;
v2f vert(appdata_img v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
half4 frag(v2f i):SV_Target{
 float2 d=abs(_MainTex_TexelSize.xy);
 float2 a=float2(d.x,0),b=float2(0,d.y);
 half3 c=tex2D(_MainTex,i.uv).rgb*4;
 c+=2*(tex2D(_MainTex,i.uv+a).rgb+tex2D(_MainTex,i.uv-a).rgb+tex2D(_MainTex,i.uv+b).rgb+tex2D(_MainTex,i.uv-b).rgb);
 c+=tex2D(_MainTex,i.uv+a+b).rgb+tex2D(_MainTex,i.uv+a-b).rgb+tex2D(_MainTex,i.uv-a+b).rgb+tex2D(_MainTex,i.uv-a-b).rgb;
 return half4(c/16,1);
}
ENDCG
}
}
}
