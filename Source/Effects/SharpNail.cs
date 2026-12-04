using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("sharpnail")]
public class SharpNail : IPlayerEffect
{
    public ColorMod ColorMod => new()
    {
        RedCoeff = new(1f, 0.25f, 0.1f, 0f),
        GreenCoeff = new(0f, 0.8f, 0f, 0f),
        BlueCoeff = new(0f, 0.75f, 0f, 0f),
    };

    public string Name => "sharpnail";

    public void Apply(Level level)
    {
        level.Session.SetFlag("sunset_dream_enable_nail", true);
    }

    public void Remove(Level level)
    {
        level.Session.SetFlag("sunset_dream_enable_nail", false);
    }

    public void LevelLoad(EffectComponent component)
    {
        Apply(component.Scene as Level);
    }
}
