Shader "Lootopia/UIGaussianBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Direction ("Blur Direction", Vector) = (1, 0, 0, 0)
        _BlurSize ("Blur Size", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float2 _Direction;
            float _BlurSize;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 stepUv = _Direction * _MainTex_TexelSize.xy * _BlurSize;
                fixed4 col = tex2D(_MainTex, i.uv) * 0.2270270270;
                col += tex2D(_MainTex, i.uv + stepUv * 1.3846153846) * 0.3162162162;
                col += tex2D(_MainTex, i.uv - stepUv * 1.3846153846) * 0.3162162162;
                col += tex2D(_MainTex, i.uv + stepUv * 3.2307692308) * 0.0702702703;
                col += tex2D(_MainTex, i.uv - stepUv * 3.2307692308) * 0.0702702703;
                col.a = 1.0;
                return col;
            }
            ENDCG
        }
    }
}
