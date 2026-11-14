using Celeste.Mod.Backdrops;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Celeste.DreamStars;

namespace Celeste.Mod.sunset_dream.Backdrops;

[CustomBackdrop("sunset_dream/JankPieces")]
public class JankPieces : Backdrop
{
    public static int GameplayBufferWidth => GameplayBuffers.Gameplay?.Width ?? 320;
    public static int GameplayBufferHeight => GameplayBuffers.Gameplay?.Height ?? 180;
    public struct Piece : IComparable<Piece> {

        public Vector2 pos;
        public Vector2 speed;
        public float rotation;
        public float rotationSpeed;
        public float parallax;
        public int textureIndex;
        public Color color;
        public SpriteEffects flips;

        public readonly int CompareTo(Piece other)
        {
            return (int)((parallax * 1000) - (other.parallax * 1000));
        }
    }

    public List<MTexture> textures = [];

    public Piece[] Pieces;

    private Vector2 lastCamera = Vector2.Zero;
    public JankPieces(BinaryPacker.Element data)
    {
        Pieces = new Piece[data.AttrInt("pieceCount", 50)];
        textures = GFX.Game.GetAtlasSubtextures(data.Attr("texture", "bgs/sunsetquasar/dreammap/jank/pieces/piece"));

        float parallaxMin = data.AttrFloat("parallaxMin", 0.25f);
        float parallaxMax = data.AttrFloat("parallaxMax", 0.75f);
        Color colorFrom = Calc.HexToColorWithAlpha(data.Attr("colorFrom", "ffffffff"));
        Color colorTo = Calc.HexToColorWithAlpha(data.Attr("colorTo", "666666ff"));

        for (int i = 0; i < Pieces.Length; i++)
        {
            Pieces[i].pos = new Vector2(Calc.Random.NextFloat(320f), Calc.Random.NextFloat(180f));
            Pieces[i].speed = Calc.AngleToVector((data.AttrFloat("angle", 230f) * Calc.DegToRad) + Calc.Random.Range(-data.AttrFloat("angleRange", 10), data.AttrFloat("angleRange", 10)), Calc.Random.Range(data.AttrFloat("speedMin", 13f), data.AttrFloat("speedMax", 52f)));
            Pieces[i].rotation = (data.AttrFloat("rotation", 0) + Calc.Random.Range(-data.AttrFloat("rotationRange", 180), data.AttrFloat("rotationRange", 180))) * Calc.DegToRad;
            Pieces[i].rotationSpeed = Calc.Random.Range(data.AttrFloat("rotationSpeedMin", -10), data.AttrFloat("rotationSpeedMax", 10)) * Calc.DegToRad;
            Pieces[i].parallax = Calc.Random.Range(parallaxMin, parallaxMax);
            Pieces[i].color = Color.Lerp(colorFrom, colorTo, Calc.ClampedMap(Pieces[i].parallax, parallaxMax, parallaxMin));

            Pieces[i].flips = Calc.Random.Choose(SpriteEffects.None, SpriteEffects.FlipHorizontally, SpriteEffects.FlipVertically, SpriteEffects.FlipHorizontally | SpriteEffects.FlipVertically);

            Pieces[i].textureIndex = Calc.Clamp(i % textures.Count, 0, textures.Count - 1);
        }

        Pieces.Sort();
    }

    public override void Update(Scene scene)
    {
        base.Update(scene);
        Vector2 position = (scene as Level).Camera.Position;
        Vector2 vector = position - lastCamera;
        for (int i = 0; i < Pieces.Length; i++)
        {
            Pieces[i].pos += Pieces[i].speed * Engine.DeltaTime - vector * (Pieces[i].parallax);

            float boundingWidth = MathF.Abs((textures[Pieces[i].textureIndex].Width * Pieces[i].parallax) * MathF.Cos(Pieces[i].rotation)) + MathF.Abs((textures[Pieces[i].textureIndex].Height * Pieces[i].parallax) * MathF.Sin(Pieces[i].rotation));
            float boundingHeight = MathF.Abs((textures[Pieces[i].textureIndex].Width * Pieces[i].parallax) * MathF.Sin(Pieces[i].rotation)) + MathF.Abs((textures[Pieces[i].textureIndex].Height * Pieces[i].parallax) * MathF.Cos(Pieces[i].rotation));

            if (Pieces[i].pos.X > GameplayBufferWidth + (boundingWidth / 2f))
            {
                Pieces[i].pos.X -= GameplayBufferWidth + boundingWidth;
            }
            else if (Pieces[i].pos.X < 0 - (boundingWidth / 2f))
            {
                Pieces[i].pos.X += GameplayBufferWidth + boundingWidth;
            }
            else if (Pieces[i].pos.Y > GameplayBufferHeight + (boundingHeight / 2f))
            {
                Pieces[i].pos.Y -= GameplayBufferHeight + boundingHeight;
            }
            else if (Pieces[i].pos.Y < 0 - (boundingHeight / 2f))
            {
                Pieces[i].pos.Y += GameplayBufferHeight + boundingHeight;
            }

            Pieces[i].rotation += Pieces[i].rotationSpeed * Engine.DeltaTime;
        }
        lastCamera = position;
    }

    public override void Render(Scene scene)
    {
        base.Render(scene);

        for (int i = 0; i < Pieces.Length; i++)
        {
            textures[Pieces[i].textureIndex].DrawCentered(Pieces[i].pos, Pieces[i].color, Pieces[i].parallax, Pieces[i].rotation, Pieces[i].flips);
        }
    }
}
