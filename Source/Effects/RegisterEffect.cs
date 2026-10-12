using System;

namespace Celeste.Mod.sunset_dream.Effects;

[AttributeUsage(AttributeTargets.Class)]
public class RegisterEffect(string name) : Attribute
{
    public string name = name;
}