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
        RedCoeff = new(-0.5f, -0.9f, 0.4f, 0.8f),
        GreenCoeff = new(0.1f, 1, -0.1f, 0f),
        BlueCoeff = new(0.15f, -0.25f, 0.5f, 0.5f),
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

    public void LevelLoad(EffectComponent component)
    {
        Apply(component.Scene as Level);
    }

    public void Apply(Level level)
    {
        level.Session.SetFlag("sunset_dream_enable_bounce", true);

        Player player = level.Tracker.GetEntity<Player>();
        player.normalHitbox.Width = 10;
    }
    public void Remove(Level level)
    {
        level.Session.SetFlag("sunset_dream_enable_bounce", false);
    }
}
