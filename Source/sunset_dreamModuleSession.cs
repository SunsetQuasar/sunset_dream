using System.Collections.Generic;

namespace Celeste.Mod.sunset_dream;

public class sunset_dreamModuleSession : EverestModuleSession {
    public HashSet<EntityID> DreamKeys { get; set; } = [];

    public HashSet<string> UnlockedEffects { get; set; } = [];

    public HashSet<EntityID> UniqueNPCsKilled { get; set; } = [];
}