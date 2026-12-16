using Celeste.Mod.CommunalHelper.Components;
using Celeste.Mod.CommunalHelper.Entities;
using Celeste.Mod.Helpers;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[RegisterStrawberry(true, false)]
[CustomEntity("sunset_dream/HardToGetStrawberry")]
public class HardToGetStrawberry : Strawberry, IStrawberry
{
    // a lot shamelessly stolen from communal helper source

    public static readonly ParticleType[] P_DreamGlow = new ParticleType[CustomDreamBlock.DreamColors.Length];

    public DreamSprite DreamSprite;

    public HardToGetStrawberry(EntityData data, Vector2 offset, EntityID gid) : base(data, offset, gid)
    {

    }

    internal static void InitializeParticles()
    {
        for (int i = 0; i < CustomDreamBlock.DreamColors.Length; i++)
        {
            P_DreamGlow[i] = new ParticleType(P_MoonGlow)
            {
                Color = CustomDreamBlock.DreamColors[i],
                Color2 = Color.Lerp(CustomDreamBlock.DreamColors[(i + 2) % CustomDreamBlock.DreamColors.Length], P_MoonGlow.Color2, 0.4f),
            };
        }
    }

    public override void Awake(Scene scene)
    {
        Moon = true;
        Golden = false;

        base.Awake(scene);
        Remove(sprite);

        sprite = DreamSprite = new DreamSprite(GFX.SpriteBank.Create("sunset_dream_hard_to_get_strawberry"), new(-12, -12, 24, 24));

        sprite.OnFrameChange = NewOnAnimate;

        Add(sprite);

        //provoke the Setter
        Depth = -100;
    }

    public override void Update()
    {
        base.Update();
    }

    private void NewOnAnimate(string id)
    {
        if (!flyingAway && id == "flap" && sprite.CurrentAnimationFrame % 9 == 4)
        {
            Audio.Play("event:/game/general/strawberry_wingflap", Position);
            flapSpeed = -50f;
        }
        int num = id == "flap" ? 25 : 35;
        if (sprite.CurrentAnimationFrame == num)
        {
            lightTween.Start();
            if (!collected && (CollideCheck<FakeWall>() || CollideCheck<Solid>()))
            {
                Audio.Play("event:/game/general/strawberry_pulse", Position);
                SceneAs<Level>().Displacement.AddBurst(Position, 0.6f, 4f, 28f, 0.1f);
            }
            else
            {
                Audio.Play("event:/game/general/strawberry_pulse", Position);
                SceneAs<Level>().Displacement.AddBurst(Position, 0.6f, 4f, 28f, 0.2f);
            }
        }
    }

    private static ILHook _collectRoutineHook;
    private static ILHook _orig_updateHook;

    [OnLoad]
    public static void Load()
    {
        _collectRoutineHook = new ILHook(typeof(Strawberry).GetMethod("CollectRoutine", BindingFlags.NonPublic | BindingFlags.Instance).GetStateMachineTarget(), modCollectRoutine);
        _orig_updateHook = new ILHook(typeof(Strawberry).GetMethod("orig_Update", BindingFlags.Public | BindingFlags.Instance), modOrigUpdate);
    }

    [OnLoadContent]
    public static void LoadContent(bool firstLoad)
    {
        InitializeParticles();
    }

    public static void modOrigUpdate(ILContext il)
    {
        ILCursor cursor = new(il);

        while (cursor.TryGotoNextBestFit(MoveType.After, instr => instr.MatchLdfld<Level>("ParticlesFG"), instr => instr.MatchLdloc(6)))
        {
            cursor.EmitLdarg0();
            cursor.EmitDelegate(SwapOutParticleType);
        }
    }

    public static ParticleType SwapOutParticleType(ParticleType orig, Strawberry self)
    {
        if (self is HardToGetStrawberry htgs)
        {
            return Calc.Random.Choose(P_DreamGlow);
        }
        return orig;
    }

    public static void modCollectRoutine(ILContext il)
    {
        ILCursor cursor = new(il);

        while(cursor.TryGotoNextBestFit(MoveType.After, instr => instr.MatchCallOrCallvirt<Strawberry>("get_Moon"), instr => instr.MatchNewobj<StrawberryPoints>()))
        {
            cursor.EmitLdloc1();
            cursor.EmitDelegate(SwapOutStrawberryPoints);
        }
    }

    public static object SwapOutStrawberryPoints(StrawberryPoints orig, Strawberry self)
    {
        if (self is HardToGetStrawberry htgs)
        {
            return new HardToGetStrawberryPoints(self.Position);
        }
        return orig;
    }

    [OnUnload]
    public static void Unload()
    {
        _collectRoutineHook?.Dispose();
        _collectRoutineHook = null;
        _orig_updateHook?.Dispose();
        _orig_updateHook = null;
    }

}

[TrackedAs(typeof(StrawberryPoints))]
public class HardToGetStrawberryPoints : StrawberryPoints
{
    public DreamSprite DreamSprite;
    public HardToGetStrawberryPoints(Vector2 position) : base(position, false, 0, true)
    {
        Remove(sprite);

        sprite = DreamSprite = new DreamSprite(GFX.SpriteBank.Create("sunset_dream_hard_to_get_strawberry"), new(-12, -12, 24, 24));

        Add(sprite);
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        Depth = -2000100;
    }
}
