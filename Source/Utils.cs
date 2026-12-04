using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream;

internal static class Utils
{
    public static int GameplayHeight => GameplayBuffers.Gameplay?.Height ?? Celeste.GameHeight;
    public static int GameplayWidth => GameplayBuffers.Gameplay?.Width ?? Celeste.GameWidth;
    public static bool TrySquishWiggleNoPusher(this Actor actor, int wiggleX = 3, int wiggleY = 3)
    {
        for (int i = 0; i <= wiggleX; i++)
        {
            for (int j = 0; j <= wiggleY; j++)
            {
                if (i == 0 && j == 0)
                {
                    continue;
                }
                for (int num = 1; num >= -1; num -= 2)
                {
                    for (int num2 = 1; num2 >= -1; num2 -= 2)
                    {
                        Vector2 vector = new(i * num, j * num2);
                        if (actor.CollideCheck<Solid>(actor.Position + vector)) continue;
                        actor.Position += vector;
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public static void CopyFields(this Hitbox box, Hitbox from)
    {
        box.Position.X = from.Position.X;
        box.Position.Y = from.Position.Y;
        box.Width = from.Width;
        box.Height = from.Height;
    }

    public static Color Multiply(this Color color, Color other)
    {
        return new Color(
            (color.R * other.R) / 255,
            (color.G * other.G) / 255,
            (color.B * other.B) / 255,
            (color.A * other.A) / 255
            );
    }
}
