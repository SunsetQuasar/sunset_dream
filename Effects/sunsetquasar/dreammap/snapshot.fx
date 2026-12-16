#define DECLARE_TEXTURE(Name, index) \
    texture Name: register(t##index); \
    sampler Name##Sampler: register(s##index)

#define SAMPLE_TEXTURE(Name, texCoord) tex2D(Name##Sampler, texCoord)

uniform float Time; // level.TimeActive
uniform float2 Resolution;
uniform float SineFade;
uniform float MeltFade;
uniform float Pixelate;
uniform float Alpha;
uniform float3 Seed;
uniform float BlockyFade;
uniform float BlockySize;

DECLARE_TEXTURE(text, 0);

float hash(float2 p) { 
    return frac(1e4 * sin(17.0 * p.x + p.y * 0.1) * (0.1 + abs(sin(p.y * 13.0 + p.x)))); 
}

float hash13(float3 p3)
{
	p3  = frac(p3 * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float fractal(float2 uv, float3 seed) {
    return 0.5 + 0.5 *
    ((sin((uv.x + hash13(seed)) * 9.0) * 0.5) +
    (sin((uv.x + hash13(seed * 1.1)) * 18.0) * 0.25) +
    (sin((uv.x + hash13(seed * 1.2)) * 36.0) * 0.125) +
    (sin((uv.x + hash13(seed * 1.3)) * 72.0) * 0.0625) +
    (sin((uv.x + hash13(seed * 1.4)) * 144.0) * 0.04166) +
    (sin((uv.x + hash13(seed * 1.5)) * 288.0) * 0.02083));
}

float4 SpritePixelShader(float2 uv : TEXCOORD0) : COLOR0
{
    //sine
    float2 mod_uv = uv + float2(sin((Time * 4) + (uv.y * 10)) * 0.2 * SineFade, 0);

    mod_uv -= float2(0.0, max((MeltFade * 2.0) - fractal(uv, Seed) * 1.0, 0.0));
    if (mod_uv.y < 0) return float4(0, 0, 0, 0);

    float2 random_pixelate = 0.5 - float2(hash13(float3(Pixelate - 123, Pixelate + 123, Pixelate + 12345)), hash13(float3(Pixelate + 34, Pixelate + 567, Pixelate + 8910)));

    float2 blocky_fac = Resolution / BlockySize;
    float2 blocky_uv = floor(uv * blocky_fac) / blocky_fac;
    float random_blocky = hash(-234 + (blocky_uv * 11.11));
    if (random_blocky >= BlockyFade) {
        return float4(0, 0, 0, 0);
    }

    mod_uv -= random_pixelate;

    if (Pixelate > 1) {
        float2 pixelate_fac = Resolution / Pixelate;
        mod_uv = floor(mod_uv * pixelate_fac) / pixelate_fac;
    }

    mod_uv += random_pixelate;

    float4 color = SAMPLE_TEXTURE(text, mod_uv);

    return color * Alpha;
}

technique Shader
{
    pass pass0
    {
        PixelShader = compile ps_3_0 SpritePixelShader();
    }
}

/*

float hash13(vec3 p3)
{
	p3  = fract(p3 * .1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float fractal(vec2 uv, vec3 seed) {
    return 0.5 + 0.5 *
    ((sin((uv.x + hash13(seed.xyz)) * 7.0) * 0.5) +
    (sin((uv.x + hash13(seed.yzx)) * 14.0) * 0.25) +
    (sin((uv.x + hash13(seed.zyz)) * 28.0) * 0.125) +
    (sin((uv.x + hash13(seed.xzy)) * 56.0) * 0.0625) +
    (sin((uv.x + hash13(seed.zyx)) * 112.0) * 0.04166) +
    (sin((uv.x + hash13(seed.xxy)) * 224.0) * 0.02083));
}

void mainImage( out vec4 fragColor, in vec2 fragCoord )
{
    vec2 uv = fragCoord/iResolution.xy;
    
    vec2 mod_uv = uv + vec2(0.0, max(((mod(iTime, 2.0) / 2.0) * 2.0) - fractal(uv, vec3(789435.897234, 438896.345876, 129874.546091)) * 1.0, 0.0));
    
    if (mod_uv.y > 1.0) {
        fragColor = vec4(0.0, 0.0, 0.0, 1.0);
    } else {
        vec4 col = texture(iChannel0, mod_uv);

        fragColor = col;
    }
}

*/