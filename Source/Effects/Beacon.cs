using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("beacon")]
internal class Beacon : IPlayerEffect
{
    [Tracked]
    public class LightModifier() : Component(true, false)
    {
        public BloomPoint Bloom;
        public bool Enabled = false;
        public const float Multiplier = 0.35f;
        public const float MaxBloomRadius = 48f;
        public float Percent;

        public override void Update()
        {
            base.Update();

            Percent = Calc.Approach(Percent, Enabled ? 1f : 0f, Engine.DeltaTime * 4f);
            Bloom.Alpha = Ease.SineInOut(Percent);
            Bloom.Radius = MaxBloomRadius * Ease.SineInOut(Percent);
        }
    }

    public ColorMod ColorMod => new()
    {
        RedCoeff = new(1f, 1f, 1f, 0f),
        GreenCoeff = new(1f, 1f, 1f, 0f),
        BlueCoeff = new(1f, 1f, 1f, 0f),
        AlphaCoeff = new(0f, 0f, 0f, 1f),
        Consts = new(0f, 0f, 0f, 0f),
    };
    public string Name => "beacon";

    public void Apply(Level level)
    {
        if (level.Tracker.GetEntity<Player>() is { } player)
        {
            if (player.Get<LightModifier>() is LightModifier modifier)
            {
                modifier.Enabled = true;
            } 
            else
            {
                BloomPoint bloom = new(player.Center - player.Position, 0f, 0f);
                player.Add(new LightModifier()
                {
                    Bloom = bloom,
                    Enabled = true
                });

                player.Add(bloom);
            }
        }
    }

    public void Remove(Level level)
    {
        if (level.Tracker.GetEntity<Player>() is { } player && player.Get<LightModifier>() is { } modifier)
        {
            modifier.Enabled = false;
        }
    }

    public void Render(EffectComponent component)
    {
        
    }

    public void Update(EffectComponent component)
    {
        
    }

    [OnLoad]
    public static void Load()
    {
        On.Celeste.LightingRenderer.Render += LightingRenderer_Render;
    }

    public void LevelLoad(EffectComponent component)
    {
        Level level = component.Scene as Level;

        if (level.Tracker.GetEntity<Player>() is Player player && EffectComponent.Get(player).Effect is Beacon beacon && beacon.Name == "beacon")
        {
            beacon.Apply(level);
        }
    }

    private static void LightingRenderer_Render(On.Celeste.LightingRenderer.orig_Render orig, LightingRenderer self, Scene scene)
    {
        float prevAlpha = self.Alpha;
        try
        {
            if (scene is Level level && level.Tracker.GetEntity<Player>() is Player player && player.Get<LightModifier>() is { } modifier)
            {
                self.Alpha *= MathHelper.Lerp(1f, LightModifier.Multiplier, Ease.SineInOut(modifier.Percent));
            }
            orig(self, scene);
        } 
        finally
        {
            self.Alpha = prevAlpha;
        }
    }

    [OnUnload]
    public static void Unload()
    {
        On.Celeste.LightingRenderer.Render -= LightingRenderer_Render;
    }
}
