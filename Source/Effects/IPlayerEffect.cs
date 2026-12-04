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
    public void Update(EffectComponent component)
    {

    }
    public void Render(EffectComponent component)
    {

    }
    public void LevelLoad(EffectComponent component)
    {

    }
    public void Apply(Level level);
    public void Remove(Level level);

    internal static Dictionary<string, Type> _effectGenerators = [];
    public static void Load()
    {
        Everest.Events.Level.OnLoadLevel += Level_OnLoadLevel;
        foreach (Type t in FakeAssembly.GetEntryAssembly().GetTypes())
        {
            if (t.GetCustomAttribute<RegisterEffect>() is RegisterEffect re)
            {
                _effectGenerators.TryAdd(re.name, t);
            }
        }
    }

    private static void Level_OnLoadLevel(Level level, Player.IntroTypes playerIntro, bool isFromLoader)
    {
        if (level.Tracker.GetEntity<Player>() is Player p && EffectComponent.Get(p) is EffectComponent c && c.Effect is IPlayerEffect effect)
        {
            effect.LevelLoad(c);
        }
    }

    public static void Unload()
    {
        Everest.Events.Level.OnLoadLevel -= Level_OnLoadLevel;
    }
}
