// Flat shaded, for the low-poly ground patch.
Shader "TrakXR/Flat"
{
  Properties { _Color ("Colour", Color) = (1,1,1,1) }
  SubShader
  {
    Cull Off
    Pass
    {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Color;
      struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; };
      v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.n = UnityObjectToWorldNormal(v.normal); return o; }
      fixed4 frag(v2f i) : SV_Target { float l = 0.55 + 0.55 * saturate(dot(normalize(i.n), normalize(float3(0.4, 0.8, -0.45)))); return fixed4(_Color.rgb * l, 1); }
      ENDCG
    }
  }
}
