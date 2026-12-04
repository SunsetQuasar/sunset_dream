using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("astronaut")]
internal class Astronaut : IPlayerEffect
{
    public ColorMod ColorMod => new()
    {
        RedCoeff = new(-0.22f, -0.72f, -0.06f, 1f),
        GreenCoeff = new(-0.22f, -0.72f, -0.06f, 1f),
        BlueCoeff = new(-0.22f, -0.72f, -0.06f, 1f),
        AlphaCoeff = new(0f, 0f, 0f, 1f),
    };
    public string Name => "astronaut";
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
        level.Session.Inventory.Dashes = 0;
        if (level.Tracker.GetEntity<Player>() is Player p)
        {
            p.Dashes = 0;
        }
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("Gravity", 0.35f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("FallSpeed", 0.9f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("JumpDuration", 0.8f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("SlowfallGravityMultiplier", 0.3f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("SlowfallSpeedThreshold", 900f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerIntegerVariant?.Invoke("JumpCount", 2, false);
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
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("SlowfallGravityMultiplier", 0.5f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("SlowfallSpeedThreshold", 40f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerIntegerVariant?.Invoke("JumpCount", 1, false);
    }
}
