#define DECLARE_TEXTURE(Name, index) \
    texture Name: register(t##index); \
    sampler Name##Sampler: register(s##index)

#define SAMPLE_TEXTURE(Name, texCoord) tex2D(Name##Sampler, texCoord)

uniform float Time; // level.TimeActive
uniform float4 ModRedCoeff;
uniform float4 ModGreenCoeff;
uniform float4 ModBlueCoeff;
uniform float4 ModAlphaCoeff;
uniform float4 ModConsts;
uniform float AlphaRandom;

DECLARE_TEXTURE(text, 0);

float hash13(float3 p3)
{
	p3  = frac(p3 * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float4 SpritePixelShader(float2 uv : TEXCOORD0) : COLOR0
{
    float4 color = SAMPLE_TEXTURE(text, uv);

    float4 color_orig = color;

    color.r = (color_orig.r * ModRedCoeff.r) + (color_orig.g * ModRedCoeff.g) + (color_orig.b * ModRedCoeff.b) + (color_orig.a * ModRedCoeff.a) + ModConsts.r;
    color.g = (color_orig.r * ModGreenCoeff.r) + (color_orig.g * ModGreenCoeff.g) + (color_orig.b * ModGreenCoeff.b) + (color_orig.a * ModGreenCoeff.a) + ModConsts.g;
    color.b = (color_orig.r * ModBlueCoeff.r) + (color_orig.g * ModBlueCoeff.g) + (color_orig.b * ModBlueCoeff.b) + (color_orig.a * ModBlueCoeff.a) + ModConsts.b;
    color.a = (color_orig.r * ModAlphaCoeff.r) + (color_orig.g * ModAlphaCoeff.g) + (color_orig.b * ModAlphaCoeff.b) + (color_orig.a * ModAlphaCoeff.a) + ModConsts.a;

    color -= (1 - AlphaRandom) * hash13(float3(uv.x * 123, uv.y * 123, (Time * 0.004)));

    color *= color_orig.a;

    return color;
}

technique Shader
{
    pass pass0
    {
        PixelShader = compile ps_3_0 SpritePixelShader();
    }
}
