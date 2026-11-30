Shader "Custom/SpriteUnifiedFx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [MaterialToggle] PixelSnap ("Pixel Snap", Float) = 0

        [Header(Highlight)]
        [Toggle] _EnableHighlight ("Enable Highlight", Float) = 0
        _WhiteAmount ("White Amount", Range(0, 1)) = 0
        _HighlightIntensity ("Highlight Intensity", Range(0, 3)) = 1
        _HighlightColor ("Highlight Color", Color) = (1,1,1,1)

        [Header(Shape Alpha Gradient)]
        [Toggle] _EnableShapeAlphaGradient ("Enable Shape Alpha Gradient", Float) = 0
        _GradientCenter ("Gradient Center (UV)", Vector) = (0.5, 0.5, 0, 0)
        _GradientInnerRadius ("Gradient Inner Radius", Range(0, 1)) = 0.0
        _GradientOuterRadius ("Gradient Outer Radius", Range(0.001, 1)) = 1.0
        _GradientPower ("Gradient Power", Range(0.1, 4)) = 1.0
        _EdgeAlphaThreshold ("Edge Alpha Threshold", Range(0, 1)) = 0.01
        _ShapeEdgeSoftness ("Shape Edge Softness", Range(0, 1.0)) = 0.2
        _EdgeSearchSteps ("Edge Search Steps", Range(8, 64)) = 32
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile _ PIXELSNAP_ON
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            float _EnableHighlight;
            float _WhiteAmount;
            float _HighlightIntensity;
            fixed4 _HighlightColor;

            float _EnableShapeAlphaGradient;
            float4 _GradientCenter;
            float _GradientInnerRadius;
            float _GradientOuterRadius;
            float _GradientPower;
            float _EdgeAlphaThreshold;
            float _ShapeEdgeSoftness;
            float _EdgeSearchSteps;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.color = IN.color * _Color;
                #ifdef PIXELSNAP_ON
                OUT.vertex = UnityPixelSnap(OUT.vertex);
                #endif
                return OUT;
            }

            float ComputeShapeNormalizedRadius(float2 uv, float2 center)
            {
                float2 rel = uv - center;
                float relLen = length(rel);
                if (relLen <= 1e-5) return 0.0;

                float2 dir = rel / relLen;
                float tx = (dir.x > 0.0) ? (1.0 - center.x) / max(dir.x, 1e-5) : (0.0 - center.x) / min(dir.x, -1e-5);
                float ty = (dir.y > 0.0) ? (1.0 - center.y) / max(dir.y, 1e-5) : (0.0 - center.y) / min(dir.y, -1e-5);
                float tMax = max(1e-5, min(tx, ty));

                const int MAX_STEPS = 32;
                float lastOpaqueT = tMax;

                for (int s = 1; s <= MAX_STEPS; s++)
                {
                    float t = tMax * (s / (float)MAX_STEPS);
                    float2 sampleUv = center + dir * t;
                    float a = tex2D(_MainTex, sampleUv).a;
                    if (a > _EdgeAlphaThreshold) lastOpaqueT = t;
                }

                float boundaryT = max(1e-5, lastOpaqueT);
                return saturate(relLen / boundaryT);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, IN.texcoord) * IN.color;

                if (_EnableHighlight > 0.5)
                {
                    float highlight = saturate(_WhiteAmount) * max(0, _HighlightIntensity);
                    c.rgb = c.rgb * (1.0 + highlight) + _HighlightColor.rgb * (highlight * 0.35);
                }

                if (_EnableShapeAlphaGradient > 0.5)
                {
                    float2 center = _GradientCenter.xy;
                    float shapeRadius = ComputeShapeNormalizedRadius(IN.texcoord, center);
                    float radialMask = smoothstep(_GradientInnerRadius, _GradientOuterRadius, shapeRadius);
                    radialMask = pow(radialMask, _GradientPower);

                    float edgeSoft = max(0.0001, _ShapeEdgeSoftness);
                    float shapeMask = smoothstep(_EdgeAlphaThreshold - edgeSoft, _EdgeAlphaThreshold + edgeSoft, c.a);
                    c.a *= shapeMask * radialMask;
                }

                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
