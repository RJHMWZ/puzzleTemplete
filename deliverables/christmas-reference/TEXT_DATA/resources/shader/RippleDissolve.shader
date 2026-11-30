Shader3D Start
{
    type:Shader3D,
    name:RippleDissolve,
    enableInstancing:true,
    supportReflectionProbe:true,
    shaderType:D2_TextureSV,
    uniformMap:{
        // 涟漪溶解进度：0=完整，1=以中心为圆心的圆扩散到 u_RippleMaxDist，全部消失
        u_RippleProgress: { type: Float, default: 0.0 },
        // 涟漪圆心（舞台逻辑像素，左上原点、y 向下；由调用方 localToGlobal 换算后传入）
        u_RippleCenter: { type: Vector2, default: [0, 0] },
        // 物理像素 / 舞台逻辑像素 比例（每轴独立，含 dpr；用于把 gl_FragCoord 换算回舞台坐标）
        u_RippleScale: { type: Vector2, default: [1, 1] },
        // 舞台逻辑高度（用于 y 轴翻转：gl_FragCoord 原点在左下，舞台原点在左上）
        u_ViewportHeight: { type: Float, default: 1280.0 },
        // 溶解最远半径（舞台逻辑像素）：progress=1 时半径到达该值，圈内全部溶解消失
        u_RippleMaxDist: { type: Float, default: 720.0 },
        // 涟漪前沿过渡带宽度（舞台逻辑像素）：圈前沿向外渐隐的软边，越大越柔和
        u_RippleEdge: { type: Float, default: 26.0 },
        // 前沿蚀边抖动幅度（物理像素）：沿圆边界叠加细粒度烧蚀，0=纯圆干净切割，越大越像溶解碎裂边
        u_RippleJitter: { type: Float, default: 6.0 },
        // 蚀边噪声采样频率（每物理像素）：越大颗粒越细碎
        u_RippleNoiseScale: { type: Float, default: 0.05 },
        // 蚀边噪声随机种子：每次溶解随机取值改变蚀边形状（相同种子形状相同，仍跨格连续）
        u_RippleSeed: { type: Float, default: 0.0 },
        // 涟漪前沿发光色（rgb + 强度 a）：溶解圈向前推进时的一圈亮边
        u_RippleColor: { type: Vector4, default: [1, 0.9, 0.6, 0.75] },
    },
    attributeMap: {
        a_posuv: ["Vector4", 0],
        a_attribColor: ["Vector4", 1],
        a_attribFlags: ["Vector4", 2],
        a_customs: ["Vector4", 3],
    },
    defines: {
        TEXTUREVS: { type: bool, default: true }
    }
    shaderPass:[
        {
            pipeline:Forward,
            VS:rippleVS,
            FS:ripplePS
        }
    ]
}
Shader3D End

GLSL Start
#defineGLSL rippleVS

    #define SHADER_NAME rippleVS
    #include "Sprite2DVertex.glsl";

    void main() {
	    vertexInfo info;
	    getVertexInfo(info);

	    v_texcoordAlpha = info.texcoordAlpha;
	    v_useTex = info.useTex;
        v_useClip = info.useClip;
        v_customs = info.customs;
	    v_color = info.color;

        gl_Position = getPosition(info.pos);

    }

#endGLSL

#defineGLSL ripplePS
    #define SHADER_NAME ripplePS
    #if defined(GL_FRAGMENT_PRECISION_HIGH)
        precision highp float;
    #else
        precision mediump float;
    #endif

    #include "Sprite2DFrag.glsl";

    /** 2D 值噪声哈希：输入坐标返回 0~1 伪随机值（仅用于前沿蚀边调制） */
    float rippleHash21(vec2 p) {
        p = fract(p * vec2(123.34, 345.45));
        p += dot(p, p + 34.345);
        return fract(p.x * p.y);
    }

    /** 平滑插值的 2D 值噪声：细粒度调制溶解边界，使圆扩散带烧蚀感（非全盘随机碎裂） */
    float rippleNoise21(vec2 p) {
        vec2 i = floor(p);
        vec2 f = fract(p);
        vec2 u = f * f * (3.0 - 2.0 * f);
        return mix(
            mix(rippleHash21(i), rippleHash21(i + vec2(1.0, 0.0)), u.x),
            mix(rippleHash21(i + vec2(0.0, 1.0)), rippleHash21(i + vec2(1.0, 1.0)), u.x),
            u.y
        );
    }

    void main()
    {
        clip();
        vec4 color = getSpriteTextureColor();

        // 涟漪：以 u_RippleCenter 为圆心的溶解圆随 progress 从 0 向外扩散
        // gl_FragCoord 是 WebGL 物理像素（左下原点），按每轴比例换算回舞台逻辑像素（左上原点、y 向下）
        vec2 frag;
        frag.x = gl_FragCoord.x / u_RippleScale.x;
        frag.y = u_ViewportHeight - gl_FragCoord.y / u_RippleScale.y;

        float dist = distance(frag, u_RippleCenter);
        float front = u_RippleProgress * u_RippleMaxDist;   // 当前已溶解圆半径

        // 前沿蚀边：细粒度噪声只扰动圆边界（幅度 u_RippleJitter），整体仍是向外扩散的圆
        vec2 seedOff = vec2(fract(u_RippleSeed * 127.1), fract(u_RippleSeed * 311.7));
        float edgeN = rippleNoise21(gl_FragCoord.xy * u_RippleNoiseScale + seedOff * 1024.0);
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

        setglColor(color);
    }

#endGLSL
GLSL End
