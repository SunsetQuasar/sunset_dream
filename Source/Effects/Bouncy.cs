using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("bouncy")]
internal class Bouncy : IPlayerEffect
{
    public ColorMod ColorMod => new()
    {
        RedCoeff = new(0f, 0f, 0f, 0f),
        GreenCoeff = new(0f, 0f, 0f, 0f),
        BlueCoeff = new(0f, 0f, 0f, 0f),
        AlphaCoeff = new(0f, 0f, 0f, 1f),
        Consts = new(0f, 0f, 0f, 0f),
    };
    public string Name => "bouncy";

    public void Update(EffectComponent component)
    {

    }
    public void Render(EffectComponent component)
    {
    }

    public void Apply(Level level)
    {

    }
    public void Remove(Level level)
    {

    }
}
