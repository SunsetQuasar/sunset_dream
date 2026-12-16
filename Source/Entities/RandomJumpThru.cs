using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[CustomEntity("sunset_dream/RandomJumpThru")]
public class RandomJumpThru : JumpthruPlatform
{
    public int Seed;
    private static readonly string[] choices = ["cliffside", "core", "dream", "moon", "reflection", "temple", "templeB", "wood"];

    private static readonly int[] soundChoices = [1,2,3,4,5,7,8,9,11,12,13,14,15,17,18,19,20,21,22,23,25,27,28,32,33,35,36,37,40,42,43,44];

    public RandomJumpThru(EntityData data, Vector2 offset) : base(data, offset)
    {
        Seed = data.Int("seed") + (int)(data.Position.X + data.Position.Y);
    }

    public override void Added(Scene scene)
    {
        base.Added(scene);

        Calc.PushRandom(Seed + (scene as Level).Session.GetCounter("stairs_progress"));

        overrideTexture = Calc.Random.Choose(choices);

        if (Calc.Random.Chance(0.5f))
        {
            Collider.Width -= 16f;
            columns -= 2;
            Position.X += 8f;
        }

        overrideSoundIndex = Calc.Random.Choose(soundChoices);

        Calc.PopRandom();
    }
}
