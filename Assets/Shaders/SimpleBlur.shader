// Luna兼容的简单模糊Shader（用于Blit操作）
Shader "UI/SimpleBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Direction ("Direction", Vector) = (1, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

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
            float4 _Direction;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 dir = _Direction.xy * 2.0;
                
                // 5点高斯模糊 (权重: 0.0625, 0.25, 0.375, 0.25, 0.0625)
                half4 color = tex2D(_MainTex, uv) * 0.375;
                color += tex2D(_MainTex, uv + dir) * 0.25;
                color += tex2D(_MainTex, uv - dir) * 0.25;
                color += tex2D(_MainTex, uv + dir * 2.0) * 0.0625;
                color += tex2D(_MainTex, uv - dir * 2.0) * 0.0625;
                
                return color;
            }
            ENDCG
        }
    }
    
    FallBack Off
}
