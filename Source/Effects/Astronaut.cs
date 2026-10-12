using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("astronaut")]
internal class Astronaut : IPlayerEffect
{
    public string Name => "astronaut";
    public MTexture Helmet = null;
    public void Update(EffectComponent component)
    {

    }
    public void Render(EffectComponent component)
    {
        Vector2 offset = Vector2.UnitY * -5f;
        Player player = component.Player;

        if(player.Ducking)
        {
            offset.Y += 2f;
        }
        Helmet?.DrawCentered(component.Center + (-offset * -player.Sprite.Scale), Color.White, player.Sprite.Scale);
    }

    public void Apply(Level level)
    {
        Helmet ??= GFX.Game["objects/sunsetquasar/dreammap/astronaut"];
        level.Session.Inventory.Dashes = 0;
        if (level.Tracker.GetEntity<Player>() is Player p)
        {
            p.Dashes = 0;
        }
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("Gravity", 0.4f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("FallSpeed", 0.8f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("JumpDuration", 1.25f, false);
    }
    public void Remove(Level level)
    {
        level.Session.Inventory.Dashes = 1;
        if (level.Tracker.GetEntity<Player>() is Player p)
        {
            p.Dashes = Math.Min(p.Dashes, 1);
        }
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("Gravity", 1f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("FallSpeed", 1f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("JumpDuration", 1f, false);
    }
}
