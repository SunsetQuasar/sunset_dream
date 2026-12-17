
// Celeste, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// Celeste.CrystalStaticSpinner
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Celeste;
using Microsoft.Xna.Framework;
using Monocle;
using MonoMod;

namespace Celeste.Mod.sunset_dream.Entities;

[Tracked(false)]
[CustomEntity("sunset_dream/GoldenSpinner")]
public class GoldenSpinner : Entity
{
    private class CoreModeListener : Component
    {
        public GoldenSpinner Parent;

        public CoreModeListener(GoldenSpinner parent)
            : base(active: true, visible: false)
        {
            Parent = parent;
        }

        
        public override void Update()
        {
            Level level = Scene as Level;
            if ((Parent.color == CrystalColor.Blue && level.CoreMode == Session.CoreModes.Hot) || (Parent.color == CrystalColor.Red && level.CoreMode == Session.CoreModes.Cold))
            {
                if (Parent.color == CrystalColor.Blue)
                {
                    Parent.color = CrystalColor.Red;
                }
                else
                {
                    Parent.color = CrystalColor.Blue;
                }
                Parent.ClearSprites();
                Parent.CreateSprites();
            }
        }
    }

    private class Border : Entity
    {
        private Entity[] drawing = new Entity[2];

        
        public Border(Entity parent, Entity filler)
        {
            drawing[0] = parent;
            drawing[1] = filler;
            Depth = parent.Depth + 2;
        }

        
        public override void Render()
        {
            if (drawing[0].Visible)
            {
                DrawBorder(drawing[0]);
                DrawBorder(drawing[1]);
            }
        }

        
        private void DrawBorder(Entity entity)
        {
            if (entity == null)
            {
                return;
            }
            foreach (Component component in entity.Components)
            {
                if (component is Image { Color: var color, Position: var position } image)
                {
                    image.Color = Color.Black;
                    image.Position = position + new Vector2(0f, -1f);
                    image.Render();
                    image.Position = position + new Vector2(0f, 1f);
                    image.Render();
                    image.Position = position + new Vector2(-1f, 0f);
                    image.Render();
                    image.Position = position + new Vector2(1f, 0f);
                    image.Render();
                    image.Color = color;
                    image.Position = position;
                }
            }
        }
    }

    public static ParticleType P_Move;

    public const float ParticleInterval = 0.02f;

    private static Dictionary<CrystalColor, string> fgTextureLookup = new Dictionary<CrystalColor, string>
    {
        {
            CrystalColor.Blue,
            "danger/crystal/sunsetquasar/dreammap/fg_golden"
        },
        {
            CrystalColor.Red,
            "danger/crystal/sunsetquasar/dreammap/fg_golden"
        },
        {
            CrystalColor.Purple,
            "danger/crystal/sunsetquasar/dreammap/fg_golden"
        },
        {
            CrystalColor.Rainbow,
            "danger/crystal/sunsetquasar/dreammap/fg_golden"
        }
    };

    private static Dictionary<CrystalColor, string> bgTextureLookup = new Dictionary<CrystalColor, string>
    {
        {
            CrystalColor.Blue,
            "danger/crystal/sunsetquasar/dreammap/bg_golden"
        },
        {
            CrystalColor.Red,
            "danger/crystal/sunsetquasar/dreammap/bg_golden"
        },
        {
            CrystalColor.Purple,
            "danger/crystal/sunsetquasar/dreammap/bg_golden"
        },
        {
            CrystalColor.Rainbow,
            "danger/crystal/sunsetquasar/dreammap/bg_golden"
        }
    };

    public bool AttachToSolid;

    private Entity filler;

    private Border border;

    private float offset;

    private bool expanded;

    private int randomSeed;

    private CrystalColor color;

    private int ID;


    public bool Disabled;

    public GoldenSpinner(Vector2 position, bool attachToSolid, CrystalColor color) : base(position)
    {
        offset = Calc.Random.NextFloat();
        this.color = color;
        Tag = Tags.TransitionUpdate;
        Collider = new ColliderList(new Circle(6f), new Hitbox(16f, 4f, -8f, -3f));
        Visible = false;
        Add(new PlayerCollider(OnPlayer));
        Add(new HoldableCollider(OnHoldable));
        Add(new LedgeBlocker());
        Depth = -8500;
        AttachToSolid = attachToSolid;
        if (attachToSolid)
        {
            Add(new StaticMover
            {
                OnShake = OnShake,
                SolidChecker = IsRiding,
                OnDestroy = RemoveSelf
            });
        }
        randomSeed = Calc.Random.Next();
    }

    
    public GoldenSpinner(EntityData data, Vector2 offset) : this(data.Position + offset, data.Bool("attachToSolid"), CrystalColor.Blue)
    {
        ID = data.ID;
    }

    
    public override void Awake(Scene scene)
    {
        if (color == (CrystalColor)(-1))
        {
            Add(new CoreModeListener(this));
            if ((scene as Level).CoreMode == Session.CoreModes.Cold)
            {
                color = CrystalColor.Blue;
            }
            else
            {
                color = CrystalColor.Red;
            }
        }
        orig_Awake(scene);
    }

    public void ForceInstantiate()
    {
        CreateSprites();
        Visible = true;
    }

    
    public override void Update()
    {
        if (!(Scene as Level).Session.GetFlag("VivHelper/PlayerHasGoldenBerry"))
        {
            if (!Disabled)
            {
                Disabled = true;
                Visible = Collidable = false;
            }
            
            return;
        } 
        else if (Disabled)
        {
            Disabled = false;
            Visible = Collidable = true;
        }

        if (!Visible)
        {
            Collidable = false;
            if (InView())
            {
                Visible = true;
                if (!expanded)
                {
                    CreateSprites();
                }
                if (color == CrystalColor.Rainbow)
                {
                    UpdateHue();
                }
            }
        }
        else
        {
            base.Update();
            if (color == CrystalColor.Rainbow && Scene.OnInterval(0.08f, offset))
            {
                UpdateHue();
            }
            if (Scene.OnInterval(0.25f, offset) && !InView())
            {
                Visible = false;
            }
            if (Scene.OnInterval(0.05f, offset))
            {
                Player entity = Scene.Tracker.GetEntity<Player>();
                if (entity != null)
                {
                    Collidable = Math.Abs(entity.X - X) < 128f && Math.Abs(entity.Y - Y) < 128f;
                }
            }
        }
        if (filler != null)
        {
            filler.Position = Position;
        }
    }

    
    private void UpdateHue()
    {
        foreach (Component component in Components)
        {
            if (component is Image image)
            {
                image.Color = GetHue(Position + image.Position);
            }
        }
        if (filler == null)
        {
            return;
        }
        foreach (Component component2 in filler.Components)
        {
            if (component2 is Image image2)
            {
                image2.Color = GetHue(Position + image2.Position);
            }
        }
    }

    
    private bool InView()
    {
        Camera camera = (Scene as Level).Camera;
        if (X > camera.X - 16f && Y > camera.Y - 16f && X < camera.X + 320f + 16f)
        {
            return Y < camera.Y + 180f + 16f;
        }
        return false;
    }

    
    private void CreateSprites()
    {
        if (expanded)
        {
            return;
        }
        Calc.PushRandom(randomSeed);
        List<MTexture> atlasSubtextures = GFX.Game.GetAtlasSubtextures(fgTextureLookup[this.color]);
        MTexture mTexture = Calc.Random.Choose(atlasSubtextures);
        Color color = Color.White;
        if (this.color == CrystalColor.Rainbow)
        {
            color = GetHue(Position);
        }
        if (!SolidCheck(new Vector2(X - 4f, Y - 4f)))
        {
            Add(new Image(mTexture.GetSubtexture(0, 0, 14, 14)).SetOrigin(12f, 12f).SetColor(color));
        }
        if (!SolidCheck(new Vector2(X + 4f, Y - 4f)))
        {
            Add(new Image(mTexture.GetSubtexture(10, 0, 14, 14)).SetOrigin(2f, 12f).SetColor(color));
        }
        if (!SolidCheck(new Vector2(X + 4f, Y + 4f)))
        {
            Add(new Image(mTexture.GetSubtexture(10, 10, 14, 14)).SetOrigin(2f, 2f).SetColor(color));
        }
        if (!SolidCheck(new Vector2(X - 4f, Y + 4f)))
        {
            Add(new Image(mTexture.GetSubtexture(0, 10, 14, 14)).SetOrigin(12f, 2f).SetColor(color));
        }
        foreach (GoldenSpinner entity in Scene.Tracker.GetEntities<GoldenSpinner>())
        {
            if (entity.ID > ID && entity.AttachToSolid == AttachToSolid && (entity.Position - Position).LengthSquared() < 576f)
            {
                AddSprite((Position + entity.Position) / 2f - Position);
            }
        }
        Scene.Add(border = new Border(this, filler));
        expanded = true;
        Calc.PopRandom();
    }

    
    private void AddSprite(Vector2 offset)
    {
        if (filler == null)
        {
            Scene.Add(filler = new Entity(Position));
            filler.Depth = Depth + 1;
        }
        List<MTexture> atlasSubtextures = GFX.Game.GetAtlasSubtextures(bgTextureLookup[color]);
        Image image = new Image(Calc.Random.Choose(atlasSubtextures));
        image.Position = offset;
        image.Rotation = (float)Calc.Random.Choose(0, 1, 2, 3) * (MathF.PI / 2f);
        image.CenterOrigin();
        if (color == CrystalColor.Rainbow)
        {
            image.Color = GetHue(Position + offset);
        }
        filler.Add(image);
    }

    
    private bool SolidCheck(Vector2 position)
    {
        if (AttachToSolid)
        {
            return false;
        }
        foreach (Solid item in Scene.CollideAll<Solid>(position))
        {
            if (item is SolidTiles)
            {
                return true;
            }
        }
        return false;
    }

    
    private void ClearSprites()
    {
        if (filler != null)
        {
            filler.RemoveSelf();
        }
        filler = null;
        if (border != null)
        {
            border.RemoveSelf();
        }
        border = null;
        foreach (Image item in Components.GetAll<Image>())
        {
            item.RemoveSelf();
        }
        expanded = false;
    }

    private void OnShake(Vector2 pos)
    {
        foreach (Component component in Components)
        {
            if (component is Image image)
            {
                image.Position += pos;
            }
        }
        if (filler == null)
        {
            return;
        }
        foreach (Component component2 in filler.Components)
        {
            if (component2 is Image image2)
            {
                image2.Position += pos;
            }
        }
    }

    private bool IsRiding(Solid solid)
    {
        return CollideCheck(solid);
    }

    
    private void OnPlayer(Player player)
    {
        player.Die((player.Position - Position).SafeNormalize());
    }

    private void OnHoldable(Holdable h)
    {
        h.HitSpinner(this);
    }

    
    public override void Removed(Scene scene)
    {
        if (filler != null && filler.Scene == scene)
        {
            filler.RemoveSelf();
        }
        if (border != null && border.Scene == scene)
        {
            border.RemoveSelf();
        }
        base.Removed(scene);
    }

    
    public void Destroy(bool boss = false)
    {
        if (InView())
        {
            Audio.Play("event:/game/06_reflection/fall_spike_smash", Position);
            Color color = Color.White;
            if (this.color == CrystalColor.Red)
            {
                color = Calc.HexToColor("ff4f4f");
            }
            else if (this.color == CrystalColor.Blue)
            {
                color = Calc.HexToColor("639bff");
            }
            else if (this.color == CrystalColor.Purple)
            {
                color = Calc.HexToColor("ff4fef");
            }
            CrystalDebris.Burst(Position, color, boss, 8);
        }
        RemoveSelf();
    }

    
    private Color GetHue(Vector2 position)
    {
        float num = 280f;
        float value = (position.Length() + Scene.TimeActive * 50f) % num / num;
        return Calc.HsvToColor(0.4f + Calc.YoYo(value) * 0.4f, 0.4f, 0.9f);
    }

    public void orig_Awake(Scene scene)
    {
        base.Awake(scene);
        if ((scene as Level).Session.Area.ID == 9)
        {
            Add(new CoreModeListener(this));
            if ((scene as Level).CoreMode == Session.CoreModes.Cold)
            {
                color = CrystalColor.Blue;
            }
            else
            {
                color = CrystalColor.Red;
            }
        }
        if (InView())
        {
            CreateSprites();
        }
    }
}
