using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[CustomEntity("sunset_dream/HackyFlagsThing")]
public class HackyFlagsThing : Entity
{
    public override void Added(Scene scene)
    {
        base.Added(scene);
        Calc.PushRandom((scene as Level).Session.GetCounter("stairs_progress") + 34);

        (scene as Level).Session.SetFlag("random_a", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_b", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_c", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_d", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_e", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_f", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_g", Calc.Random.Chance(0.5f));
        (scene as Level).Session.SetFlag("random_h", Calc.Random.Chance(0.5f));

        Calc.PopRandom();
    }
}
