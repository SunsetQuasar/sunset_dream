using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;
using System;
using System.Collections;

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
        level = Entity?.SceneAs<Level>();
        Effect?.Update(this);
    }
    public override void Render()
    {
        base.Render();
        Effect?.Render(this);
    }

    public void ApplyEffect(string name, bool fast_particles = false)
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
            if (!Player.Dead)
            {
                sfx.Play(SFX.game_10_glider_emancipate);
                sfx.instance.setPitch(1f);
            } 
            else
            {
                Audio.Play(SFX.game_10_glider_emancipate, Player.Center).setPitch(1f);
            }
        }
        Dust.BurstFG(Center, 45 * Calc.DegToRad, 32, 8);

        level.ParticlesFG.Emit(fast_particles ? TransformSmokeFast : TransformSmoke, 8, Center, new Vector2(Calc.Random.Range(-4, 4), Calc.Random.Range(-4, 4)));
        level.ParticlesFG.Emit(fast_particles ? TransformFast : Transform, 6, Center, new Vector2(Calc.Random.Range(-4, 4), Calc.Random.Range(-4, 4)));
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

    public static ParticleType Transform, TransformFast;
    public static ParticleType TransformSmoke, TransformSmokeFast;

    private const string transformTexture = "particles/sunsetquasar/dreammap/transform";
    private const string transformSmokeTexture = "particles/sunsetquasar/dreammap/transformSmoke";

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

    [OnLoadContent]
    public static void LoadContent(bool firstLoad)
    {
        GetEffect();
        RenewParticles();
    }

    public static void RenewParticles()
    {
        TransformSmoke = new()
        {
            Source = GFX.Game[transformSmokeTexture],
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
        Transform = new()
        {
            Source = GFX.Game[transformTexture],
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

        TransformFast = new(Transform)
        {
            LifeMin = 0.3f,
            LifeMax = 0.5f,
        };
        TransformSmokeFast = new(TransformSmoke)
        {
            LifeMin = 0.5f,
            LifeMax = 0.7f,
        };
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

        if (effectRenderTarget != null && effectRenderTarget?.Width != (GameplayBuffers.Gameplay?.Width ?? Celeste.GameWidth) || effectRenderTarget?.Height != (GameplayBuffers.Gameplay?.Height ?? Celeste.GameHeight))
        {
            effectRenderTarget?.Dispose();
            effectRenderTarget = null;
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
            self.Position -= level.Camera.Position;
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

    public class EffectGet : Entity
    {
        public float Alpha, ButtonTimerEase;
        public bool Waiting;
        public EffectGet(string effect, Player player) : base()
        {
            AddTag(Tags.FrozenUpdate | TagsExt.SubHUD);
            Add(new Coroutine(EffectGivenRoutine(effect, player)));
        }

        public IEnumerator EffectGivenRoutine(string effect, Player player)
        {
            Level level = player.Scene as Level;
            player.StateMachine.State = Player.StDummy;
            level.Frozen = true;
            level.PauseLock = true;

            Audio.Play("event:/modded/sunset_dream/unlock_effect");

            var unlockTitle = new AreaCompleteTitle(new Vector2(Engine.Width / 2f, (Engine.Height * 0.75f) + 64), Dialog.Clean("sunsetquasar_dreammap_scene_effect_get"), 1, false)
            {
                Tag = Tags.FrozenUpdate | TagsExt.SubHUD
            };
            var unlockName = new AreaCompleteTitle(new Vector2(Engine.Width / 2f, (Engine.Height * 0.75f) + 160), Dialog.Clean($"sunsetquasar_dreammap_menu_effects_{effect}"), 2, true)
            {
                Tag = Tags.FrozenUpdate | TagsExt.SubHUD
            };

            level.Add(unlockTitle);
            level.Add(unlockName);

            Tween.Set(this, Tween.TweenMode.Oneshot, 0.35f, Ease.SineInOut, (t) =>
            {
                Alpha = t.Eased;
            });
            yield return 0.35f;
            Waiting = true;
            while (!Input.MenuConfirm.Pressed)
            {
                yield return null;
            }
            Waiting = false;
            Tween.Set(this, Tween.TweenMode.Oneshot, 0.35f, Ease.SineInOut, (t) =>
            {
                Alpha = 1 - t.Eased;
                unlockTitle?.Alpha = 1 - t.Eased;
                unlockName?.Alpha = 1 - t.Eased;
            });
            yield return 0.35f;
            level.PauseLock = false;
            level.Frozen = false;
            player.StateMachine.State = Player.StNormal;
            unlockTitle?.RemoveSelf();
            unlockName?.RemoveSelf();
        }

        public override void Update()
        {
            base.Update();
            ButtonTimerEase = Calc.Approach(ButtonTimerEase, Waiting ? 1f : 0f, Engine.DeltaTime * 4f);
        }

        public override void Render()
        {
            base.Render();

            Draw.Rect(new Vector2(-1, (Engine.Height * 0.75f) + 64 - 96), Engine.Width + 1, (Engine.Height * 0.25f) - 64 + 96 + 1, Color.Black * 0.5f * Alpha);

            if (ButtonTimerEase <= 0) return;

            MTexture mTexture = Input.GuiButton(Input.MenuConfirm, Input.PrefixMode.Latest);
            Vector2 vector = new(1920f - 30f - mTexture.Width, 1080f - 30f - mTexture.Height);
            float num = ButtonTimerEase * ButtonTimerEase;
            float num2 = 0.9f + ButtonTimerEase * 0.1f;
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    if (i != 0 && j != 0)
                    {
                        mTexture.DrawCentered(vector + new Vector2(i, j), Color.Black * num * num * num * num, Vector2.One * num2);
                    }
                }
            }
            mTexture.DrawCentered(vector, Color.White * num, Vector2.One * num2);
        }
    }

    [Command("sunset_dream_give_effect", "gives the specified dream effect")]
    public static void GiveEffectCmd(string effect)
    {
        if (string.IsNullOrWhiteSpace(effect)) throw new ArgumentException("must not be null or white space", nameof(effect));
        if (Engine.Scene is not Level level || level.Tracker.GetEntity<Player>() is not Player player) throw new InvalidOperationException("Scene was not level or didn't contain a player");
        GiveEffect(effect, player);
    }

    public static void GiveEffect(string effect, Player player)
    {
        if (IPlayerEffect._effectGenerators.ContainsKey(effect) && sunset_dreamModule.Session.UnlockedEffects.Add(effect))
        {
            (player.Scene as Level).Add(new EffectGet(effect, player));
            (player.Scene as Level).Session.SetCounter("sunset_dream_effect_count", sunset_dreamModule.Session.UnlockedEffects.Count);
        }
    }
}
