using MonoMod.Cil;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static MonoMod.InlineRT.MonoModRule;

namespace Celeste.Mod.sunset_dream.Effects;

[RegisterEffect("ethereal")]
internal class Ethereal : IPlayerEffect
{
    private const char EtherealTileID = 'A';

    public ColorMod ColorMod => new()
    {
        RedCoeff = new(1.25f, 0f, 0f, 0f),
        GreenCoeff = new(0f, 1.25f, 0f, 0f),
        BlueCoeff = new(0f, 0f, 1.25f, 0f),
        AlphaCoeff = new(0f, 0f, 0f, 0.5f),
        Consts = new(0f, 0f, 0f, 0f),
    };
    public float AlphaPercent => 0f;

    public string Name => "ethereal";

    private List<Point> removed = [];
    private const int SegmentSize = VirtualMap<bool>.SegmentSize;

    public void Apply(Level level)
    {
        RemoveTileCollision(level);
    }

    public void RemoveTileCollision(Level level)
    {
        VirtualMap<bool> data = level.SolidTiles.Grid.Data;
        Rectangle bounds = level.Session.LevelData.TileBounds;
        bounds.X -= level.TileBounds.X;
        bounds.Y -= level.TileBounds.Y;

        for (int segx = bounds.Left / SegmentSize; segx <= Math.Min(bounds.Right / SegmentSize, data.SegmentColumns); segx++)
        {
            for (int segy = bounds.Top / SegmentSize; segy <= Math.Min(bounds.Bottom / SegmentSize, data.SegmentRows); segy++)
            {
                if (!data.AnyInSegment(segx, segy))
                {
                    continue;
                }
                else
                {
                    for (int x = segx * SegmentSize; x < Math.Min((segx + 1) * SegmentSize, data.Columns); x++)
                    {
                        for (int y = segy * SegmentSize; y < Math.Min((segy + 1) * SegmentSize, data.Rows); y++)
                        {
                            if (level.SolidsData[x, y] == EtherealTileID)
                            {
                                data[x, y] = false;
                                removed.Add(new Point(x, y));
                            }
                        }
                    }
                }
            }
        }

        foreach(VertexLight light in level.Lighting.lights)
        {
            light?.Dirty = true;
            light?.HandleGraphicsReset();
        }
    }

    public void Remove(Level level)
    {
        foreach (Point p in removed)
        {
            if (level.SolidsData[p.X, p.Y] == EtherealTileID)
            {
                level.SolidTiles.Grid.Data[p.X, p.Y] = true;
            }
        }

        removed = [];

        if (level.Tracker.GetEntity<Player>() is { } player && player.CollideCheck(level.SolidTiles) && !player.TrySquishWiggleNoPusher(4, 4))
        {
            player.Die(Vector2.Zero);
        }

        foreach (VertexLight light in level.Lighting.lights)
        {
            light?.Dirty = true;
            light?.HandleGraphicsReset();
        }
    }

    public void Render(EffectComponent component)
    {
    }

    public void Update(EffectComponent component)
    {
    }
    public static void Load()
    {
        IL.Celeste.LightingRenderer.DrawLightOccluders += LightingRenderer_DrawLightOccluders;
        Everest.Events.Level.OnLoadLevel += Level_OnLoadLevel;
    }

    private static void Level_OnLoadLevel(Level level, Player.IntroTypes playerIntro, bool isFromLoader)
    {
        if (level.Tracker.GetEntity<Player>() is Player player)
        {
            if (EffectComponent.Get(player).Effect is Ethereal ethereal && ethereal.Name == "ethereal")
            {
                ethereal.RemoveTileCollision(level);
            }
        }
    }

    private static void LightingRenderer_DrawLightOccluders(MonoMod.Cil.ILContext il)
    {
        ILCursor cursor = new(il);

        while (cursor.TryGotoNext(MoveType.After, instr => instr.MatchCallOrCallvirt<VirtualMap<char>>("SafeCheck")))
        {
            cursor.EmitLdarg2(); // Level
            cursor.EmitDelegate(EtherealTileGaslight);
        }
    }

    private static char EtherealTileGaslight(char orig, Level level)
    {
        if (orig == EtherealTileID)
        {
            if (level.Tracker.GetEntity<Player>() is Player player)
            {
                if (EffectComponent.Get(player).Effect?.Name == "ethereal")
                {
                    return '0';
                }
            }
        }

        return orig;
    }

    public static void Unload()
    {
        IL.Celeste.LightingRenderer.DrawLightOccluders -= LightingRenderer_DrawLightOccluders;
        Everest.Events.Level.OnLoadLevel -= Level_OnLoadLevel;
    }
}
