using Microsoft.Xna.Framework.Input;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using static MonoMod.InlineRT.MonoModRule;

namespace Celeste.Mod.sunset_dream.Entities;

[CustomEntity("sunset_dream/GOLTiles")]
public class GOLTiles : Solid
{
    public class Background : Entity
    {
        public Background(GOLTiles parent) : base(parent.Position)
        {
            Depth = Depths.BGTerrain;
        }
    }

    public class UIDisplay : Entity
    {
        public UIDisplay() : base()
        {
            AddTag(TagsExt.SubHUD);
        }
        public override void Render()
        {
            base.Render();
            MouseState state = Mouse.GetState();
            Level level = Scene as Level;

            Vector2 pos = (new Vector2(state.X - Engine.Viewport.X, state.Y - Engine.Viewport.Y) / ViewFactor).Floor();

            GFX.Gui["controls/directions/-1x-1"].Draw(pos - new Vector2(14, 15));
        }
    }

    public Background BGEntity;
    public UIDisplay UI;

    VirtualMap<char> tileDataFg, tileDataBg;

    TileGrid tileGridFg, tileGridBg, cursorView;

    AnimatedTiles animatedTilesFg, animatedTilesBg;

    Grid solidGrid;

    MouseState? prevMouseState = null;

    static Random tileRandom = new Random();

    public float StepPeriod;
    public string TileTypesFg, TileTypesBg;
    public int selectedID = 0;
    public float Chance;
    public BloomPoint Bloom;
    public VertexLight Light;
    public bool CanEdit;
    public bool BGToggle;
    public GOLTiles(EntityData data, Vector2 offset) : base(data.Position + offset, data.Width, data.Height, true)
    {
        Depth = Depths.FGTerrain;

        CanEdit = data.Bool("canEdit", false);
        AddTag(Tags.PauseUpdate);

        Chance = data.Float("chance", 50f) / 100f;

        if (Chance != 0)
        {
            tileDataFg = new VirtualMap<char>(data.Width / 8, data.Height / 8, '0');
            tileDataBg = new VirtualMap<char>(data.Width / 8, data.Height / 8, '0');
        } 
        else
        {
            tileDataFg = GenerateTileMap(data.String("tilemapFG", "0"));
            tileDataBg = GenerateTileMap(data.String("tilemapBG", "0"));
        }
        
        StepPeriod = data.Float("stepTime", 0.25f);

        Add(new Coroutine(Sequence()));
        if (CanEdit)
        {
            Add(cursorView = new TileGrid(8, 8, 1, 1)
            {
                Visible = false,
                Alpha = 0.5f
            });
            Add(Bloom = new BloomPoint(0.9f, 12f));
            Add(Light = new VertexLight(Color.White, 1f, 32, 64));
        }

        TileTypesFg = data.String("tileTypesFg", "hklnm");
        TileTypesBg = data.String("tileTypesBg", "12345");

        Collider = solidGrid = new Grid(tileDataFg.Columns, tileDataFg.Rows, 8f, 8f);

        BGToggle = false;
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);
        Level level = scene as Level;
        Calc.PushRandom(level.Session.Strawberries.Count + level.Session.GetCounter("SessionHeart_group_sunset_dream_rose_count"));

        for (var x = 0; x < tileDataFg.Columns; x++)
        {
            for (var y = 0; y < tileDataFg.Rows; y++)
            {
                if (Calc.Random.Chance(Chance)) tileDataFg[x, y] = TileTypesFg[Calc.Random.Next(TileTypesFg.Length)];
                if (Calc.Random.Chance(Chance)) tileDataBg[x, y] = TileTypesBg[Calc.Random.Next(TileTypesBg.Length)];
            }
        }

        Calc.PopRandom();

        scene.Add(BGEntity = new Background(this));
        if (CanEdit) scene.Add(UI = []);

        UpdateComponents();
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);
        BGEntity?.RemoveSelf();
        UI?.RemoveSelf();
    }

    public void UpdateComponents()
    {
        solidGrid.Data = new(solidGrid.Data.Columns, solidGrid.Data.Rows);
        Components.RemoveAll<LightOcclude>();

        BGEntity.Remove(tileGridBg);
        Remove(tileGridFg);
        BGEntity.Remove(animatedTilesBg);
        Remove(animatedTilesFg);

        Autotiler.Generated genBg = GFX.BGAutotiler.GenerateMap(tileDataBg, true);
        tileGridBg = genBg.TileGrid;
        tileGridBg.VisualExtend = 1;
        animatedTilesBg = genBg.SpriteOverlay;

        Autotiler.Generated genFg = GFX.FGAutotiler.GenerateMap(tileDataFg, true);
        tileGridFg = genFg.TileGrid;
        tileGridFg.VisualExtend = 1;
        animatedTilesFg = genFg.SpriteOverlay;

        for (int i = 0; i < tileDataFg.Columns; i += 50)
        {
            for (int j = 0; j < tileDataFg.Rows; j += 50)
            {
                if (!tileDataFg.AnyInSegmentAtTile(i, j))
                {
                    continue;
                }
                int k = i;
                for (int num = Math.Min(k + 50, tileDataFg.Columns); k < num; k++)
                {
                    int l = j;
                    for (int num2 = Math.Min(l + 50, tileDataFg.Rows); l < num2; l++)
                    {
                        if (tileDataFg[k, l] != '0')
                        {
                            Add(new LightOcclude(new Rectangle(k * 8, l * 8, 8, 8)));
                            solidGrid[k, l] = true;
                        }
                    }
                }
            }
        }

        BGEntity.Add(tileGridBg);
        Add(tileGridFg);
        BGEntity.Add(animatedTilesBg);
        Add(animatedTilesFg);
    }

    public IEnumerator Sequence()
    {

        while (true)
        {
            yield return StepPeriod;
            var newDataFg = tileDataFg.Clone();
            var newDataBg = tileDataBg.Clone();

            for (var x = 0; x < tileDataFg.Columns; x++)
            {
                for (var y = 0; y < tileDataFg.Rows; y++)
                {
                    List<char> solidsFoundFg = [];
                    List<char> solidsFoundBg = [];

                    for (var ax = -1; ax <= 1; ax++)
                    {
                        for (var ay = -1; ay <= 1; ay++)
                        {
                            if (ax == 0 && ay == 0) continue;

                            var xloop = mod((x + ax), tileDataFg.Columns);
                            var yloop = mod((y + ay), tileDataFg.Rows);

                            if (tileDataFg[xloop, yloop] != '0')
                            {
                                solidsFoundFg.Add(tileDataFg[xloop, yloop]);
                            }
                            if (tileDataBg[xloop, yloop] != '0')
                            {
                                solidsFoundBg.Add(tileDataBg[xloop, yloop]);
                            }
                        }
                    }

                    if (tileDataFg[x, y] != '0')
                    {
                        if (solidsFoundFg.Count != 2 && solidsFoundFg.Count != 3) newDataFg[x, y] = '0';
                    }
                    else if (solidsFoundFg.Count == 3)
                    {
                        newDataFg[x, y] = tileRandom.Choose(solidsFoundFg);
                    }

                    if (tileDataBg[x, y] != '0')
                    {
                        if (solidsFoundBg.Count != 2 && solidsFoundBg.Count != 3) newDataBg[x, y] = '0';
                    }
                    else if (solidsFoundBg.Count == 3)
                    {
                        newDataBg[x, y] = tileRandom.Choose(solidsFoundBg);
                    }
                }
            }

            tileDataFg = newDataFg;
            tileDataBg = newDataBg;

            UpdateComponents();
        }
    }
    public static float ViewFactor => (float)Engine.ViewWidth / (float)Engine.Width;
    public override void Update()
    {
        Level level = Scene as Level;
        if (!level.Paused)
        {
            base.Update();
        }

        if (!CanEdit) return;

        MouseState mouseState = Mouse.GetState();
        MouseState prevState = prevMouseState ?? mouseState;
        KeyboardState kbState = Keyboard.GetState();

        Vector2 mousePos = level.ScreenToWorld(new Vector2(mouseState.X - Engine.Viewport.X, mouseState.Y - Engine.Viewport.Y) / ViewFactor).Floor();
        Vector2 prevMousePos = level.ScreenToWorld(new Vector2(prevState.X - Engine.Viewport.X, prevState.Y - Engine.Viewport.Y) / ViewFactor).Floor();

        Bloom?.Position = mousePos - Position;
        Light?.Position = mousePos - Position;

        if (CanEdit && (Collider as Grid).Bounds.Contains((int)mousePos.X, (int)mousePos.Y))
        {
            Vector2 mouseRelative = ((mousePos - Position) / 8).Floor();
            Vector2 prevMouseRelative = ((prevMousePos - Position) / 8).Floor();

            var delta = mouseState.ScrollWheelValue - prevState.ScrollWheelValue;
            selectedID = Calc.Clamp(selectedID + Math.Sign(delta), 0, Math.Max(TileTypesFg.Length - 1, TileTypesBg.Length - 1));

            if (mouseState.LeftButton == ButtonState.Pressed)
            {
                if (kbState.IsKeyDown(Keys.LeftShift) || kbState.IsKeyDown(Keys.RightShift))
                {
                    if (prevState.LeftButton == ButtonState.Pressed)
                    {
                        foreach (Point p in GetPointsOnLine((int)prevMouseRelative.X, (int)prevMouseRelative.Y, (int)mouseRelative.X, (int)mouseRelative.Y))
                        {
                            if (BGToggle) tileDataBg[p.X, p.Y] = '0';
                            else tileDataFg[p.X, p.Y] = '0';
                        }
                    }
                    if (BGToggle) tileDataBg[(int)mouseRelative.X, (int)mouseRelative.Y] = '0';
                    else tileDataFg[(int)mouseRelative.X, (int)mouseRelative.Y] = '0';
                }
                else
                {
                    if (prevState.LeftButton == ButtonState.Pressed)
                    {
                        foreach (Point p in GetPointsOnLine((int)prevMouseRelative.X, (int)prevMouseRelative.Y, (int)mouseRelative.X, (int)mouseRelative.Y))
                        {
                            if (BGToggle) tileDataBg[p.X, p.Y] = TileTypesBg[Calc.Clamp(selectedID, 0, TileTypesBg.Length - 1)];
                            else tileDataFg[p.X, p.Y] = TileTypesFg[Calc.Clamp(selectedID, 0, TileTypesFg.Length - 1)];
                        }
                    }
                    if (BGToggle) tileDataBg[(int)mouseRelative.X, (int)mouseRelative.Y] = TileTypesBg[Calc.Clamp(selectedID, 0, TileTypesBg.Length - 1)];
                    else tileDataFg[(int)mouseRelative.X, (int)mouseRelative.Y] = TileTypesFg[Calc.Clamp(selectedID, 0, TileTypesFg.Length - 1)];
                }

                UpdateComponents();
            }
            else if (mouseState.RightButton == ButtonState.Pressed && prevState.RightButton != ButtonState.Pressed)
            {
                BGToggle = !BGToggle;
            }
        }

        prevMouseState = mouseState;
    }

    public override void Render()
    {

        base.Render();

        if (!CanEdit) return;

        Level level = Scene as Level;

        MouseState mouseState = Mouse.GetState();
        Vector2 mousePos = level.ScreenToWorld(new Vector2(mouseState.X - Engine.Viewport.X, mouseState.Y - Engine.Viewport.Y) / ViewFactor).Floor();

        Vector2 renderPos = (mousePos / 8).Floor() * 8;

        Calc.PushRandom((int)renderPos.X);

        if (BGToggle)
        {
            cursorView.Tiles = GFX.BGAutotiler.Generate(new VirtualMap<char>(new char[1, 1] { { TileTypesBg[Calc.Clamp(selectedID, 0, TileTypesBg.Length - 1)] } }), 0, 0, 1, 1, false, '1', behaviour: new Autotiler.Behaviour()
            {
                PaddingIgnoreOutOfLevel = false,
                EdgesIgnoreOutOfLevel = false,
                EdgesExtend = false,
            }).TileGrid.Tiles;
        }
        else
        {
            cursorView.Tiles = GFX.FGAutotiler.Generate(new VirtualMap<char>(new char[1, 1] { { TileTypesFg[Calc.Clamp(selectedID, 0, TileTypesFg.Length - 1)] } }), 0, 0, 1, 1, false, 'k', behaviour: new Autotiler.Behaviour()
            {
                PaddingIgnoreOutOfLevel = false,
                EdgesIgnoreOutOfLevel = false,
                EdgesExtend = false,
            }).TileGrid.Tiles;
        }

        cursorView.RenderAt(renderPos);
        Calc.PopRandom();
    }
    //https://ericw.ca/notes/bresenhams-line-algorithm-in-csharp.html
    public static IEnumerable<Point> GetPointsOnLine(int x0, int y0, int x1, int y1)
    {
        bool steep = Math.Abs(y1 - y0) > Math.Abs(x1 - x0);
        if (steep)
        {
            int t;
            t = x0; // swap x0 and y0
            x0 = y0;
            y0 = t;
            t = x1; // swap x1 and y1
            x1 = y1;
            y1 = t;
        }
        if (x0 > x1)
        {
            int t;
            t = x0; // swap x0 and x1
            x0 = x1;
            x1 = t;
            t = y0; // swap y0 and y1
            y0 = y1;
            y1 = t;
        }
        int dx = x1 - x0;
        int dy = Math.Abs(y1 - y0);
        int error = dx / 2;
        int ystep = (y0 < y1) ? 1 : -1;
        int y = y0;
        for (int x = x0; x <= x1; x++)
        {
            yield return new Point((steep ? y : x), (steep ? x : y));
            error -= dy;
            if (error < 0)
            {
                y += ystep;
                error += dx;
            }
        }
        yield break;
    }

    private static int mod(int x, int m)
    {
        return (x % m + m) % m;
    }

    public VirtualMap<char> GenerateTileMap(string tileMap)
    {
        if (string.IsNullOrWhiteSpace(tileMap))
        {
            throw new ArgumentException("Attempted to generate a TileMap with no tiles in it!");
        }
        char delim = (Enumerable.Contains(tileMap, ',') ? ',' : '\n');
        string[] tileStrings = tileMap.Split(new char[1] { delim });
        tileStrings = Array.ConvertAll(tileStrings, (string s) => s.Trim());
        int columns = (int)Width / 8;
        int rows = (int)Height / 8;
        tileStrings = Array.ConvertAll(tileStrings, [MethodImpl(MethodImplOptions.NoInlining)] (string s) =>
        {
            while (s.Length < columns)
            {
                s += "0";
            }
            return s;
        });
        char[,] tileData = new char[columns, rows];
        for (int y = 0; y < Math.Min(tileStrings.Length, tileData.GetLength(1)); y++)
        {
            for (int x = 0; x < Math.Min(tileStrings[y].Length, tileData.GetLength(0)); x++)
            {
                tileData[x, y] = tileStrings[y][x];
            }
        }
        return new VirtualMap<char>(tileData, '\0');
    }
}
