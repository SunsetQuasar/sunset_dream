using Microsoft.Xna.Framework;

namespace Celeste.Mod.sunset_dream.Effects;

public struct ColorMod()
{
    public Vector4 RedCoeff = new(1f, 0f, 0f, 0f);
    public Vector4 GreenCoeff = new(0f, 1f, 0f, 0f);
    public Vector4 BlueCoeff = new(0f, 0f, 1f, 0f);
    public Vector4 AlphaCoeff = new(0f, 0f, 0f, 1f);
    public Vector4 Consts = new(0f, 0f, 0f, 0f);
}
