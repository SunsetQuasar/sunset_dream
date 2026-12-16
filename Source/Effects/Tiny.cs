using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using MonoMod.RuntimeDetour;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("tiny")]
internal class Tiny : IPlayerEffect
{
    public string Name => "tiny";

    public readonly Hitbox orig_normalHitbox = new(8f, 11f, -4f, -11f);
    public readonly Hitbox orig_duckHitbox = new(8f, 6f, -4f, -6f);
    public readonly Hitbox orig_normalHurtbox = new(8f, 9f, -4f, -11f);
    public readonly Hitbox orig_duckHurtbox = new(8f, 4f, -4f, -6f);

    public readonly Hitbox normalHitbox = new(4f, 6f, -2f, -6f);
    public readonly Hitbox duckHitbox = new(4f, 3f, -2f, -3f);
    public readonly Hitbox normalHurtbox = new(4f, 4f, -2f, -6f);
    public readonly Hitbox duckHurtbox = new(4f, 2f, -2f, -4f);

    public void LevelLoad(EffectComponent effect)
    {
        Apply(effect.Scene as Level);
    }

    public void Apply(Level level)
    {
        if (level.Tracker.GetEntity<Player>() is Player player)
        {
            player.normalHitbox.CopyFields(normalHitbox);
            player.normalHurtbox.CopyFields(normalHurtbox);
            player.duckHitbox.CopyFields(duckHitbox);
            player.duckHurtbox.CopyFields(duckHurtbox);
            player.carryOffset = Player.CarryOffsetTarget = new Vector2(0f, -6f);
        }

        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("JumpDuration", 1.15f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("Gravity", 0.9f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("FallSpeed", 0.9f, false);
    }

    public void Remove(Level level)
    {
        if (level.Tracker.GetEntity<Player>() is Player player)
        {
            player.normalHitbox.CopyFields(orig_normalHitbox);
            player.normalHurtbox.CopyFields(orig_normalHurtbox);
            player.duckHitbox.CopyFields(orig_duckHitbox);
            player.duckHurtbox.CopyFields(orig_duckHurtbox);
            player.carryOffset = Player.CarryOffsetTarget = new Vector2(0f, -12f);

            if(!player.TrySquishWiggleNoPusher(5, 5))
            {
                //try again but ducking
                player.Duck();
                if (!player.TrySquishWiggleNoPusher(5, 5))
                {
                    player.Die(Vector2.Zero);
                }
            }
        }

        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("JumpDuration", 1f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("Gravity", 1f, false);
        sunset_dreamModule.ExtendedVariantInterop.TriggerFloatVariant?.Invoke("FallSpeed", 1f, false);
    }

    private static Hook get_HairOffsetHook;

    [OnLoad]
    public static void Load()
    {
        On.Celeste.PlayerSprite.Render += PlayerSprite_Render;
        On.Celeste.PlayerHair.GetHairScale += PlayerHair_GetHairScale;
        get_HairOffsetHook = new Hook(typeof(PlayerSprite).GetProperty("HairOffset", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).GetMethod, modHairOffset);
    }

    public static Vector2 modHairOffset(Func<PlayerSprite, Vector2> orig, PlayerSprite self)
    {
        if (self.Entity is Player player && EffectComponent.Get(player).Effect is Tiny tiny)
        {
            return (orig(self) + Vector2.UnitY * 10f) * new Vector2(1f, 0.5f);
        }
        return orig(self);
    }

    private static Vector2 PlayerHair_GetHairScale(On.Celeste.PlayerHair.orig_GetHairScale orig, PlayerHair self, int index)
    {
        if (self.Entity is Player player && EffectComponent.Get(player).Effect is Tiny tiny)
        {
            return orig(self, index) * 0.5f;
        }
        return orig(self, index);
    }

    private static void PlayerSprite_Render(On.Celeste.PlayerSprite.orig_Render orig, PlayerSprite self)
    {
        Vector2 prev = self.Scale;
        if (self.Entity is Player player && EffectComponent.Get(player).Effect is Tiny tiny)
        {
            self.Scale *= 0.5f;
        }
        orig(self);
        self.Scale = prev;
    }

    [OnUnload]
    public static void Unload()
    {
        On.Celeste.PlayerSprite.Render -= PlayerSprite_Render;
        On.Celeste.PlayerHair.GetHairScale -= PlayerHair_GetHairScale;
        get_HairOffsetHook?.Dispose();
        get_HairOffsetHook = null;
    }
}
