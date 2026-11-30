// Native HLSL port of the extracted reference fragment equations.
Shader "Christmas/RippleDissolve" { Properties {
_MainTex ("Sprite", 2D) = "white" {}
u_RippleProgress ("u_RippleProgress", Float) = 0.0
u_RippleCenter ("u_RippleCenter", Vector) = (0, 0,0,0)
u_RippleScale ("u_RippleScale", Vector) = (1, 1,0,0)
u_ViewportHeight ("u_ViewportHeight", Float) = 1280.0
u_RippleMaxDist ("u_RippleMaxDist", Float) = 720.0
u_RippleEdge ("u_RippleEdge", Float) = 26.0
u_RippleJitter ("u_RippleJitter", Float) = 6.0
u_RippleNoiseScale ("u_RippleNoiseScale", Float) = 0.05
u_RippleSeed ("u_RippleSeed", Float) = 0.0
u_RippleColor ("u_RippleColor", Vector) = (1, 0.9, 0.6, 0.75)
}
SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
float u_RippleProgress;
float2 u_RippleCenter;
float2 u_RippleScale;
float u_ViewportHeight;
float u_RippleMaxDist;
float u_RippleEdge;
float u_RippleJitter;
float u_RippleNoiseScale;
float u_RippleSeed;
float4 u_RippleColor;
struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float4 screen:TEXCOORD1; };
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; o.color=v.color; o.screen=ComputeScreenPos(o.vertex); return o; }
    /** 2D 值噪声哈希：输入坐标返回 0~1 伪随机值（仅用于前沿蚀边调制） */
    float rippleHash21(float2 p) {
        p = frac(p * float2(123.34, 345.45));
        p += dot(p, p + 34.345);
        return frac(p.x * p.y);
    }

    /** 平滑插值的 2D 值噪声：细粒度调制溶解边界，使圆扩散带烧蚀感（非全盘随机碎裂） */
    float rippleNoise21(float2 p) {
        float2 i = floor(p);
        float2 f = frac(p);
        float2 u = f * f * (3.0 - 2.0 * f);
        return lerp(
            lerp(rippleHash21(i), rippleHash21(i + float2(1.0, 0.0)), u.x),
            lerp(rippleHash21(i + float2(0.0, 1.0)), rippleHash21(i + float2(1.0, 1.0)), u.x),
            u.y
        );
    }

    fixed4 frag(v2f i) : SV_Target
    {
        
        float4 color = tex2D(_MainTex,i.uv)*i.color;

        // 涟漪：以 u_RippleCenter 为圆心的溶解圆随 progress 从 0 向外扩散
        // gl_FragCoord 是 WebGL 物理像素（左下原点），按每轴比例换算回舞台逻辑像素（左上原点、y 向下）
        float2 frag;
        frag.x = (i.screen.x / i.screen.w * _ScreenParams.x) / u_RippleScale.x;
        frag.y = u_ViewportHeight - (i.screen.y / i.screen.w * _ScreenParams.y) / u_RippleScale.y;

        float dist = distance(frag, u_RippleCenter);
        float front = u_RippleProgress * u_RippleMaxDist;   // 当前已溶解圆半径

        // 前沿蚀边：细粒度噪声只扰动圆边界（幅度 u_RippleJitter），整体仍是向外扩散的圆
        float2 seedOff = float2(frac(u_RippleSeed * 127.1), frac(u_RippleSeed * 311.7));
        float edgeN = rippleNoise21((i.screen.xy / i.screen.w * _ScreenParams.xy) * u_RippleNoiseScale + seedOff * 1024.0);
        float dOut = dist - front - (edgeN - 0.5) * u_RippleJitter * 2.0;

        // 圈内（dOut < 0）已溶解镂空；前沿向外 u_RippleEdge 为过渡带，随距离渐隐
        float remain = smoothstep(0.0, u_RippleEdge, dOut);
        if (remain < 0.02) {
            discard;
        }
        color.a *= remain;

        // 前沿发光：贴圈最亮，向外随过渡带渐弱（沿蚀边有细微明暗，呈烧灼感）
        float rim = 1.0 - smoothstep(0.0, u_RippleEdge, dOut);
        color.rgb += u_RippleColor.rgb * u_RippleColor.a * rim;

        return color;
    }


ENDCG
} } }
