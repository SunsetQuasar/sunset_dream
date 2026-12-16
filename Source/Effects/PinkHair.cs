using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("ddash")]
internal class PinkHair : IPlayerEffect
{
    public string Name => "ddash";

    public void Apply(Level level)
    {
        level.Session.Inventory.Dashes = 2;
        if(level.Tracker.GetEntity<Player>() is Player p)
        {
            p.Dashes = Math.Min(p.Dashes, 2);
        }
    }

    public void LevelLoad(EffectComponent component)
    {
        Apply(component.Scene as Level);
    }

    public void Remove(Level level)
    {
        level.Session.Inventory.Dashes = 1;
        if (level.Tracker.GetEntity<Player>() is Player p)
        {
            p.Dashes = Math.Min(p.Dashes, 1);
        }
    }
}
