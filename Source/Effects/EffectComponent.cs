using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using System;

namespace Celeste.Mod.sunset_dream.Effects;

[Tracked]
public class EffectComponent : Component
{
    internal const string MAP_SID = "sunsetquasar/dreammap/map";
    public IPlayerEffect Effect;

    public Level level;
    public Vector2 offset;
    public Vector2 Position => Entity.Position + offset;
    public Vector2 Center => Entity.Center + offset;
    private Player player;
    public Player Player => player ??= (Scene ?? Engine.Scene).Tracker.GetEntity<Player>();

    public EffectComponent() : base(true, true)
    {
        
    }
    public override void Added(Entity entity)
    {
        base.Added(entity);
        level = entity.SceneAs<Level>();
        player = entity as Player;
    }
    public override void Update()
    {
        base.Update();
        Effect?.Update(this);
    }
    public override void Render()
    {
        base.Render();
        Effect?.Render(this);
    }

    public void ApplyEffect(string name)
    {
        Effect?.Remove(level);
        Effect = null;
        SoundSource sfx;
        Player.Add(sfx = new SoundSource());
        if (name is not null)
        {
            IPlayerEffect newEff = EffectStorage.Get(name);
            newEff.Apply(level);
            Effect = newEff;
            sfx.Play(SFX.game_10_glider_platform_dissipate);
            sfx.instance.setPitch(0.8f);
        } 
        else
        {
            sfx.Play(SFX.game_10_glider_emancipate);
            sfx.instance.setPitch(1f);
        }
        Dust.BurstFG(Center, Calc.Random.NextAngle(), 32, 8);

        level.ParticlesFG.Emit(TransformSmoke, 8, Center, new Vector2(Calc.Random.Range(-4, 4), Calc.Random.Range(-4, 4)));
        level.ParticlesFG.Emit(Transform, 6, Center, new Vector2(Calc.Random.Range(-4, 4), Calc.Random.Range(-4, 4)));
    }

    public override void Removed(Entity entity)
    {
        base.Removed(entity);
        Effect?.Remove(entity.SceneAs<Level>());
    }

    public override void SceneEnd(Scene scene)
    {
        base.SceneEnd(scene);
        Effect?.Remove(scene as Level);
    }

    public override void EntityRemoved(Scene scene)
    {
        base.EntityRemoved(scene);
        Effect?.Remove(scene as Level);
    }

    public static EffectComponent Get(Player player)
    {
        if (player.Get<EffectComponent>() is EffectComponent ec)
        {
            ec.Entity ??= ec.player = player;
            return ec;
        }

        EffectComponent newEff = new();
        player.Add(newEff);
        newEff.Entity ??= newEff.player = player;
        return newEff;
    }

    private static ParticleType transform;
    private static ParticleType transformSmoke;

    private const string transformTexture = "particles/sunsetquasar/dreammap/transform";
    private const string transformSmokeTexture = "particles/sunsetquasar/dreammap/transformSmoke";

    public static ParticleType Transform => transform ??= new()
    {
        Source = GFX.Game[transformTexture] ?? throw new Exception($"{nameof(Transform)}: Source MTexture {transformTexture} returned null! Maybe lazy loaded way too early?"),
        SpeedMin = 40,
        SpeedMax = 80,
        Friction = 80,
        Color = Color.LightCoral,
        Color2 = Color.LightBlue,
        ColorMode = ParticleType.ColorModes.Choose,
        FadeMode = ParticleType.FadeModes.Late,
        SpinFlippedChance = true,
        SpinMin = 6,
        SpinMax = 12,
        LifeMin = 0.8f,
        LifeMax = 1.2f,
        ScaleOut = true,
        RotationMode = ParticleType.RotationModes.Random,
        Size = 0.8f,
        SizeRange = 0.4f,
        Direction = 0f,
        DirectionRange = 360f,
    };
    public static ParticleType TransformSmoke => transformSmoke ??= new()
    {
        Source = GFX.Game[transformSmokeTexture] ?? throw new Exception($"{nameof(Transform)}: Source MTexture {transformSmokeTexture} returned null! Maybe lazy loaded way too early?"),
        SpeedMin = 30,
        SpeedMax = 60,
        Friction = 120,
        Color = Color.AliceBlue,
        Color2 = Color.Bisque,
        ColorMode = ParticleType.ColorModes.Choose,
        FadeMode = ParticleType.FadeModes.Linear,
        SpinFlippedChance = true,
        SpinMin = 4,
        SpinMax = 8,
        LifeMin = 1.2f,
        LifeMax = 1.6f,
        ScaleOut = false,
        RotationMode = ParticleType.RotationModes.Random,
        Size = 1.1f,
        SizeRange = 0.1f,
        Direction = 0f,
        DirectionRange = 360f,
    };

    internal static Effect effectShader;
    internal static RenderTarget2D effectRenderTarget;

    public static void GetEffect()
    {
        const string effectPath = "Effects/sunsetquasar/dreammap/effects.cso";
        if (Everest.Content.TryGet(effectPath, out var asset))
        {
            effectShader = new(Engine.Graphics.GraphicsDevice, asset.Data);
        }
        else
        {
            Logger.Error(nameof(sunset_dreamModule), $"Failed to get shader'{effectPath}'!");
        }
    }

    public static void LoadContent()
    {
        GetEffect();
    }

    public static void Load()
    {
        On.Celeste.Player.Render += RenderEffectShader;
    }

    // modified from SnipUndercover/SlipperiestNookGuestRoom. Thank you Snip!
    private static void RenderEffectShader(On.Celeste.Player.orig_Render orig, Player self)
    {
        if (effectShader is null 
            || self.Scene is not Level level 
            || level.Session.Area.SID != MAP_SID
            || self.Get<EffectComponent>() is not EffectComponent ec)
        {
            orig(self);
            return;
        }

        effectRenderTarget ??= VirtualContent.CreateRenderTarget(
            "sunset_dream/effect_render_target",
            GameplayBuffers.Gameplay?.Width ?? Celeste.GameWidth,
            GameplayBuffers.Gameplay?.Height ?? Celeste.GameHeight,
            preserve: false);

        // can't use the shader here as smh+ uses its colorgrade shader in orig.
        // (Sprite."Render" which is effectively Image.Render)
        // need to render the player to the rendertarget and then draw the target with the shader
        using (new TemporarySpriteBatchBuilder()
            //.WithCustomEffect(FlashShader)
            .WithRenderTarget(effectRenderTarget)
            .WithTransformMatrix(Matrix.Identity).Use())
        {
            Engine.Graphics.GraphicsDevice.Clear(Color.Transparent);

            Vector2 position = self.Position;
            self.Position = level.WorldToScreen(self.Position) / 6;
            Vector2 delta = self.Position - position;
            self.Hair.MoveHairBy(delta);
            orig(self);
            self.Hair.MoveHairBy(-delta);
            self.Position = position;
        }

        ColorMod mod = ec.Effect?.ColorMod ?? new();
        float alpha_percent = ec.Effect?.AlphaPercent ?? 1f;

        effectShader.Parameters["Time"].SetValue(level.TimeActive);
        effectShader.Parameters["ModRedCoeff"].SetValue(mod.RedCoeff);
        effectShader.Parameters["ModGreenCoeff"].SetValue(mod.GreenCoeff);
        effectShader.Parameters["ModBlueCoeff"].SetValue(mod.BlueCoeff);
        effectShader.Parameters["ModAlphaCoeff"].SetValue(mod.AlphaCoeff);
        effectShader.Parameters["ModConsts"].SetValue(mod.Consts);
        effectShader.Parameters["AlphaRandom"].SetValue(alpha_percent);
        using (new TemporarySpriteBatchBuilder().WithCustomEffect(effectShader).Use())
            Draw.SpriteBatch.Draw(
                effectRenderTarget,
                level.Camera.Position,
                Color.White);
    }

    public static void Unload()
    {
        On.Celeste.Player.Render -= RenderEffectShader;
    }
}
