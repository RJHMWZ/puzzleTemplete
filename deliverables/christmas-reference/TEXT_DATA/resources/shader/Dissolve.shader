Shader3D Start
{
    type:Shader3D,
    name:Dissolve,
    enableInstancing:true,
    supportReflectionProbe:true,
    shaderType:D2_TextureSV,
    uniformMap:{
        // 溶解进度：0=完整，1=完全消失
        u_DissolveProgress: { type: Float, default: 0.0 },
        // 溶解边缘宽度（0~1），用于边缘烧蚀发光过渡带
        u_DissolveEdge: { type: Float, default: 0.15 },
        // 溶解边缘烧蚀发光色（rgb + 强度 a）
        u_DissolveColor: { type: Vector4, default: [1, 1, 1, 0.8] },
        // 溶解噪声缩放（屏幕像素的倒数，越大碎裂越细碎）；基于屏幕坐标保证跨格连续
        u_DissolveScale: { type: Float, default: 0.0125 },
        // 溶解噪声随机种子：每次溶解随机取值以改变碎裂形状（相同种子形状相同，跨格仍连续）
        u_DissolveSeed: { type: Float, default: 0.0 },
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
            VS:textureVS,
            FS:texturePS
        }
    ]
}
Shader3D End

GLSL Start
#defineGLSL textureVS

    #define SHADER_NAME textureVS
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

#defineGLSL texturePS
    #define SHADER_NAME texturePS
    //texture和fillrect使用的。
    #if defined(GL_FRAGMENT_PRECISION_HIGH) // 原来的写法会被我们自己的解析流程处理，而我们的解析是不认内置宏的，导致被删掉，所以改成 if defined 了
        precision highp float;
    #else
        precision mediump float;
    #endif

    #include "Sprite2DFrag.glsl";

    /** 2D 值噪声哈希：输入坐标返回 0~1 伪随机值 */
    float hash21(vec2 p) {
        p = fract(p * vec2(123.34, 345.45));
        p += dot(p, p + 34.345);
        return fract(p.x * p.y);
    }

    /** 平滑插值的 2D 值噪声，用于溶解碎裂形状 */
    float noise21(vec2 p) {
        vec2 i = floor(p);
        vec2 f = fract(p);
        vec2 u = f * f * (3.0 - 2.0 * f);
        return mix(
            mix(hash21(i), hash21(i + vec2(1.0, 0.0)), u.x),
            mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), u.x),
            u.y
        );
    }

    void main()
    {
        clip();
        vec4 color = getSpriteTextureColor();

        // 溶解：基于屏幕像素坐标生成噪声（跨格连续，整块碎裂图案连贯）；值低于进度则镂空
        // 随机种子扰动噪声采样域：每次溶解形状不同（同一次溶解内仍跨格连续）
        vec2 seedOff = vec2(fract(u_DissolveSeed * 127.1), fract(u_DissolveSeed * 311.7));
        float n = noise21(gl_FragCoord.xy * u_DissolveScale + seedOff * 1024.0);
        float d = n - u_DissolveProgress;
        if (d < 0.0) {
            discard;
        }

        // 溶解边缘烧蚀发光：越接近边界越亮
        float edge = 1.0 - smoothstep(0.0, u_DissolveEdge, d);
        color.rgb += u_DissolveColor.rgb * u_DissolveColor.a * edge;

        setglColor(color);
    }
    
#endGLSL
GLSL End
