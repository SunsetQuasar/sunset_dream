using System;
using System.Collections.Generic;

namespace Celeste.Mod.sunset_dream;

public class sunset_dreamModuleSaveData : EverestModuleSaveData {
    public int DreamCount { get; set; } = 0;
    public List<string> UnlockedEffects { get; set; } = [];
}