using Celeste.Mod.Helpers;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream;

[Tracked]
public class SnapshotManager : Entity
{
    public float Alpha = 1f;
    public float SineFade = 0f;
    public float MeltFade = 0f;
    public float BlockyFade = 1f;
    public float BlockySize = 12f;
    public int Pixelate = 1;
    public float Zoom, ZoomTarget, ScreenPadding;
    public Vector2 ZoomFocusPoint;
    public int ScreenWidth, ScreenHeight;
    private static Random random = new();
    public Vector3 Seed = Vector3.Zero;
    public SnapshotManager() : base()
    {
        AddTag(Tags.Global);
    }

    public override void Update()
    {
        base.Update();
        //RenderToBuffer(Scene);
        //Alpha = 1;
    }

    public IEnumerator FadeOut(float duration, float to = 0f, bool sine = false, bool melt = false, float? blockySize = null)
    {
        Seed = new Vector3(random.NextFloat(500000), random.NextFloat(500000), random.NextFloat(500000));
        float currentSine = SineFade;
        float currentMelt = MeltFade;
        float currentAlpha = Alpha;
        BlockyFade = 1f;
        BlockySize = blockySize ?? 12f;
        Tween.Set(this, Tween.TweenMode.Oneshot, duration, Ease.SineInOut, (t) =>
        {
            Alpha = Calc.LerpClamp(currentAlpha, to, t.Eased);
            if (sine) SineFade = Calc.LerpClamp(currentSine, 1f, t.Eased);
            if (melt) MeltFade = Calc.LerpClamp(currentMelt, 1f, Ease.CubeOut(t.Percent));
            if (blockySize.HasValue) BlockyFade = Calc.LerpClamp(1f, 0f, t.Eased);
        });
        yield return duration;
        Alpha = 0f;
        if (blockySize.HasValue) BlockyFade = 1f;
        if (sine) SineFade = 0f;
        if (melt) MeltFade = 0f;
    }
    public IEnumerator EasePixelation(float duration, int maxPixelation, Action<Tween> onEnd = null, bool withRendering = false, float? alphaTarget = null)
    {
        int currentPixelation = Pixelate;
        float currentAlpha = Alpha;
        Tween.Set(this, Tween.TweenMode.Oneshot, duration, Ease.SineInOut, (t) =>
        {
            if (withRendering) RenderToBuffer(Scene as Level);
            Pixelate = (int)Calc.LerpClamp(currentPixelation, maxPixelation, t.Eased);
            if (alphaTarget.HasValue) Alpha = Calc.LerpClamp(currentAlpha, alphaTarget ?? 0f, Ease.ExpoIn(t.Percent));
        }, onEnd);
        yield return duration;
    }
    private static SnapshotManager instance;
    public static SnapshotManager Get(Scene scene)
    {
        if (scene.Tracker.GetEntity<SnapshotManager>() is { } snapshotManager)
        {
            instance = snapshotManager;
        }
        else if (instance == null || instance.Scene == null || instance.Scene != Engine.Scene)
        {
            SnapshotManager newManager = [];
            scene.Add(newManager);
            instance = newManager;
        }
        return instance;
    }
    private static VirtualRenderTarget buffer;

    private static void CreateBuffer()
    {
        buffer = VirtualContent.CreateRenderTarget("sunset_dream/snapshot_buffer", Utils.GameplayWidth, Utils.GameplayHeight);
    }

    public static VirtualRenderTarget Buffer
    {
        get
        {
            if (buffer == null || buffer.Width != Utils.GameplayWidth || buffer.Height != Utils.GameplayHeight)
            {
                CreateBuffer();
            }
            return buffer;
        }
    }

    public static void RenderToBuffer(Level level)
    {
        Get(level);
        level.OnEndOfFrame += () =>
        {
            SnapshotManager manager = Get(level);
            manager.ZoomTarget = level.ZoomTarget;
            manager.Zoom = level.Zoom;
            manager.ZoomFocusPoint = level.ZoomFocusPoint;
            manager.ScreenWidth = Utils.GameplayWidth;
            manager.ScreenHeight = Utils.GameplayHeight;
            manager.ScreenPadding = level.ScreenPadding;
            Engine.Instance.GraphicsDevice.SetRenderTarget(Buffer);
            Engine.Instance.GraphicsDevice.Clear(Color.Black);

            Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.Default, RasterizerState.CullNone, ColorGrade.Effect);
            Draw.SpriteBatch.Draw(GameplayBuffers.Level, Vector2.Zero, null, Color.White, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
            Draw.SpriteBatch.End();
        };
    }


    [OnLoadContent]
    public static void LoadContent(bool firstLoad)
    {
        CreateBuffer();
        GetEffect();
    }

    internal static Effect snapshotShader;
    public static void GetEffect()
    {
        const string effectPath = "Effects/sunsetquasar/dreammap/snapshot.cso";
        if (Everest.Content.TryGet(effectPath, out var asset))
        {
            snapshotShader = new(Engine.Graphics.GraphicsDevice, asset.Data);
        }
        else
        {
            Logger.Error(nameof(sunset_dreamModule), $"Failed to get shader'{effectPath}'!");
        }
    }

    [OnLoad]
    public static void Load()
    {
        IL.Celeste.Level.Render += Level_Render;
    }

    public static void Level_Render(ILContext il)
    {
        ILCursor cursor = new(il);

        if (cursor.TryGotoNextBestFit(MoveType.Before, instr => instr.MatchLdfld<Pathfinder>("DebugRenderEnabled"), instr => instr.MatchBrfalse(out _)))
        {
            cursor.EmitDelegate(RenderOverlay);
        }
    }

    public static void RenderOverlay()
    {
        if (buffer == null || Engine.Scene is not Level level || level.Tracker.GetEntity<SnapshotManager>() is not SnapshotManager manager || manager.Alpha == 0f) return;

        Matrix matrix = Matrix.CreateScale(6f) * Engine.ScreenMatrix;
        Vector2 vector = new(manager.ScreenWidth, manager.ScreenHeight);
        Vector2 vector2 = vector / manager.ZoomTarget;
        Vector2 vector3 = ((manager.ZoomTarget != 1f) ? ((manager.ZoomFocusPoint - vector2 / 2f) / (vector - vector2) * vector) : Vector2.Zero);

        float scale = manager.Zoom * ((Utils.GameplayWidth - manager.ScreenPadding * 2f) / manager.ScreenWidth);
        Vector2 vector4 = new(manager.ScreenPadding, manager.ScreenPadding * ((float)manager.ScreenHeight / manager.ScreenWidth));
        if (SaveData.Instance.Assists.MirrorMode)
        {
            vector4.X = 0f - vector4.X;
            vector3.X = (manager.ScreenWidth / 2f) - (vector3.X - (manager.ScreenWidth / 2f));
        }

        snapshotShader.Parameters["Pixelate"].SetValue(manager.Pixelate);
        snapshotShader.Parameters["Resolution"].SetValue(new Vector2(Buffer.Width, Buffer.Height));
        snapshotShader.Parameters["Time"].SetValue(level.TimeActive);
        snapshotShader.Parameters["SineFade"].SetValue(manager.SineFade);
        snapshotShader.Parameters["MeltFade"].SetValue(manager.MeltFade);
        snapshotShader.Parameters["Alpha"].SetValue(manager.Alpha);
        snapshotShader.Parameters["Seed"].SetValue(manager.Seed);
        snapshotShader.Parameters["BlockyFade"].SetValue(manager.BlockyFade);
        snapshotShader.Parameters["BlockySize"].SetValue(manager.BlockySize);

        Draw.SpriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.Default, RasterizerState.CullNone, snapshotShader, matrix);
        Draw.SpriteBatch.Draw(Buffer, vector3 + vector4, GameplayBuffers.Level.Bounds, Color.White, 0f, vector3, scale, SaveData.Instance.Assists.MirrorMode ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        Draw.SpriteBatch.End();
    }

    [OnUnload]
    public static void Unload()
    {
        IL.Celeste.Level.Render -= Level_Render;

        buffer?.Dispose();
        buffer = null;
        snapshotShader?.Dispose();
        snapshotShader = null;
    }
}
