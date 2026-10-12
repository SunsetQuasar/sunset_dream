using Celeste.Mod.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Effects;

public interface IPlayerEffect
{
    public ColorMod ColorMod => new();
    public float AlphaPercent => 1f;
    public string Name { get; }
    public void Update(EffectComponent component);
    public void Render(EffectComponent component);
    public void Apply(Level level);
    public void Remove(Level level);

    internal static Dictionary<string, Type> _effectGenerators = [];
    public static void Load()
    {
        foreach (Type t in FakeAssembly.GetEntryAssembly().GetTypes())
        {
            if (t.GetCustomAttribute<RegisterEffect>() is RegisterEffect re)
            {
                _effectGenerators.TryAdd(re.name, t);
            }
        }
    }


    public static void Unload()
    {

    }
}
