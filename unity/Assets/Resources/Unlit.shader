// Unlit, alpha blended, seen from both sides. The separate alpha blend keeps the transparent canvas correct.
Shader "TrakXR/Unlit"
{
  Properties { _MainTex ("Picture", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
  SubShader
  {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
    ZWrite Off Cull Off
    Pass
    {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment frag
      #include "UnityCG.cginc"
      sampler2D _MainTex; fixed4 _Color;
      fixed4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex, i.uv) * _Color; }
      ENDCG
    }
  }
}
