using Monocle;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Celeste.Mod.sunset_dream.Effects;

[Tracked]
public class EffectStorage : Entity
{
    public EffectStorage() : base()
    {
        AddTag(Tags.Global);
        Visible = Active = Collidable = false;
    }

    private Dictionary<string, IPlayerEffect> effects = [];

    public Dictionary<string, IPlayerEffect> Effects
    {
        get
        {
            if (effects == null || effects.Count == 0)
            {
                effects = [];
                foreach (KeyValuePair<string, Type> kvp in IPlayerEffect._effectGenerators)
                {
                    ConstructorInfo ctor = kvp.Value.GetConstructor([]) ?? throw new Exception($"Type {nameof(kvp.Value)} inherits {nameof(IPlayerEffect)} but does not have a parameterless constructor!");
                    effects.TryAdd(kvp.Key, ctor.Invoke(null) as IPlayerEffect);
                }
            }
            return effects;
        }
    }
    public static EffectStorage GetInstance(Level level)
    {
        if (level == null)
        {
            Logger.Error(nameof(sunset_dreamModule), $"Cannot get {nameof(EffectStorage)}.Instance outside of a Level!");
            return null;
        }
        if (level.Tracker.GetEntity<EffectStorage>() is { } s)
        {
            return s;
        }
        EffectStorage @new = [];
        level.Add(@new);
        return @new;

    }
    public static IPlayerEffect Get(string name)
    {
        if (GetInstance(Engine.Scene as Level).Effects.TryGetValue(name, out var eff))
        {
            eff.Apply(Engine.Scene as Level);
            return eff;
        }
        Logger.Error(nameof(sunset_dreamModule), $"Effect {name} does not exist!");
        return null;
    }

    public static void Load()
    {
        Everest.Events.LevelLoader.OnLoadingThread += LevelLoader_OnLoadingThread;
    }

    private static void LevelLoader_OnLoadingThread(Level level)
    {
        _ = GetInstance(level).Effects;
    }

    public static void Unload()
    {
        Everest.Events.LevelLoader.OnLoadingThread -= LevelLoader_OnLoadingThread;
    }
}
