using Celeste.Mod.sunset_dream.Effects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[CustomEntity("sunset_dream/EtherealThing")]
public class EtherealThing : Entity
{
    internal Sprite sprite;

    public EtherealThing(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        Depth = -12345;
        Collider = new Hitbox(data.Width, data.Height, 0, 0);
        Add(new PlayerCollider(OnPlayer));

        sprite = new(GFX.Game, "objects/sunsetquasar/dreammap/npc/h")
        {
            Position = new(Width / 2f, Height),
        };
        sprite.AddLoop("idle", "_idle", 0.2f);

        sprite.Color = Calc.HexToColorWithAlpha("77777725");
        sprite.Origin = new(sprite.Width / 2f, sprite.Height);
        Add(sprite);
        sprite.Play("idle");
    }

    public void OnPlayer(Player player)
    {
        EffectComponent.GiveEffect("ethereal", player);
        Color initialColor = sprite.Color;
        Tween.Set(this, Tween.TweenMode.Oneshot, 1f, Ease.SineInOut, t =>
        {
            sprite.Color = Color.Lerp(initialColor, Color.Transparent, t.Eased);
        });
    }

    public override void Render()
    {
        base.Render();
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        if (sunset_dreamModule.Session.UnlockedEffects.Contains("ethereal"))
        {
            Visible = Collidable = Active = false;
        }
    }
}
