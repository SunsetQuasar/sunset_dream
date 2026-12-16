using Celeste.Mod.Helpers;
using Celeste.Mod.MaxHelpingHand.Entities;
using Celeste.Mod.Roslyn.ModLifecycleAttributes;
using Celeste.Mod.sunset_dream.Effects;
using MonoMod.Utils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[Tracked]
[CustomEntity("sunset_dream/DreamNPC")]
public class DreamNPC : Actor
{
    public class UpCloseTalkUI : TalkComponent.TalkComponentUI
    {
        public bool HideTalker = false;
        public UpCloseTalkUI(TalkComponent handler) : base(handler)
        {

        }

        public override void Update()
        {
            base.Update();
            if (!HideTalker && !((Handler.Entity as DreamNPC)?.NotMoving ?? false) && Scene.Tracker.GetEntity<Player>() is Player player && player.CollideRect(new Rectangle((int)(Handler.Entity.X + (float)Handler.Bounds.X), (int)(Handler.Entity.Y + (float)Handler.Bounds.Y), Handler.Bounds.Width, Handler.Bounds.Height)))
            {
                Visible = Handler.Enabled = true;
            }
            else
            {
                Visible = Handler.Enabled = false;
            }
        }
    }

    [Tracked]
    public class GazpachoHat : Actor
    {
        internal readonly static Random hatRandom = new();
        public const int MaxGazpachoHats = 50;
        public const float Gravity = 220f;
        public const float MaxFall = 100f;
        public const float AirFriction = 80f;
        public const float GroundFriction = 320f;
        public const float CollideElasticity = 0.75f;

        public Image HatImage;
        public Vector2 Speed;
        public float SwayTimer = 0f;
        public GazpachoHat(Vector2 position, Vector2 speed) : base(position)
        {
            Depth = -45;
            AddTag(Tags.Global);
            Collider = new Hitbox(8, 8, 0, 0);
            HatImage = new Image(GFX.Game["objects/sunsetquasar/dreammap/npc/gazpachoHat"])
            {
                Position = new(Collider.Width / 2, 0)
            };
            HatImage.CenterOrigin();
            Add(HatImage);
            Speed = speed;
            SwayTimer = hatRandom.NextAngle();
        }

        public override void Awake(Scene scene)
        {
            base.Awake(scene);
            List<Entity> hats = scene.Tracker.GetEntities<GazpachoHat>();
            //can't have too many hats
            if (hats.Count > MaxGazpachoHats)
            {
                //kill a random hat
                Calc.Random.Choose(hats).RemoveSelf();
            }
        }

        public override void Update()
        {
            base.Update();

            //just to be sure, dont get stuck in solids
            if (CollideCheck<Solid>())
            {
                if (!this.TrySquishWiggleNoPusher())
                {
                    RemoveSelf();
                }
            }

            MoveV(Speed.Y * Engine.DeltaTime, OnCollideV);
            if (OnGround() && Math.Abs(Speed.X) > 40f && Scene.OnInterval(0.05f) && hatRandom.Chance(50))
            {
                Dust.BurstFG(hatRandom.Range(BottomLeft, BottomRight), -Math.Sign(Speed.X) * MathF.PI, 1, 2);
            }
            MoveH(Speed.X * Engine.DeltaTime, OnCollideH);

            if (!OnGround()) Speed.Y = Calc.Approach(Speed.Y, MaxFall, Engine.DeltaTime * Gravity);
            Speed.X = Calc.Approach(Speed.X, 0, Engine.DeltaTime * (OnGround() ? GroundFriction : AirFriction));

            HatImage.Scale = Calc.Approach(HatImage.Scale, Vector2.One, Engine.DeltaTime * 4f);
            SwayTimer += Engine.DeltaTime * 2.25f;

            //stop being an actor
            if (Speed.X == 0 && Speed.Y == 0)
            {
                Alarm.Set(this, 1f, () =>
                {
                    Active = false;
                    Collidable = false;
                    AllowPushing = false;
                    Collider = null;
                    HatImage.Rotation = 0f;
                });
            }

            HatImage.Rotation = (!Active || OnGround()) ? 0f : 0.3f * MathF.Cos(SwayTimer * 2.123f);
        }

        public void OnCollideV(CollisionData data)
        {
            if (Math.Abs(Speed.Y) > 10)
            {
                HatImage.Scale = new(1.25f, 0.8f);
            }

            if (Speed.Y > 0)
            {
                Speed.Y = 0;
            }
            else
            {
                Speed.Y *= -CollideElasticity;
            }
        }

        public void OnCollideH(CollisionData data)
        {
            Speed.X *= -CollideElasticity;
            HatImage.Scale = new(0.8f, 1.25f);
        }

        public override void Render()
        {
            if (!CullHelper.IsRectangleVisible(HatImage.RenderPosition.X, HatImage.RenderPosition.Y, HatImage.Width, HatImage.Height, 2, (Scene as Level).Camera)) return;
            base.Render();
        }
        public override void DebugRender(Camera camera)
        {
            base.DebugRender(camera);
            Draw.HollowRect(HatImage.Origin.X, HatImage.Origin.Y, HatImage.Width, HatImage.Height, Color.Aqua);
        }
    }


    [Tracked(false)]
    public class DreamNPCCollider : Component
    {
        public Action<DreamNPC> OnCollide;

        public Collider Collider;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public DreamNPCCollider(Action<DreamNPC> onCollide, Collider collider = null)
            : base(active: false, visible: false)
        {
            OnCollide = onCollide;
            Collider = null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Check(DreamNPC npc)
        {
            if (OnCollide != null)
            {
                Collider collider = Entity.Collider;
                if (Collider != null)
                {
                    Entity.Collider = Collider;
                }
                if (npc.CollideCheck(Entity))
                {
                    OnCollide(npc);
                }
                Entity.Collider = collider;
            }
        }
    }

    // used only for things that affect gameplay, cosmetic stuff uses regular Calc.Random
    private Random random;
    public const float Gravity = 360f;

    public Color Tint;
    public bool StayOnLedge = false;
    public float VerticalSpeed = 0;
    public float WalkDuration = 1f;
    public float WalkChance = 0.15f;
    public float WalkIntervalMin, WalkIntervalMax;
    public float WalkDistance = 8f;
    public float? TargetX;
    public float PlayerLove = 0f;
    public float RandomTimer = 0f;

    public string InteractFlag, BounceFlag, TouchFlag;
    public SoundSource SFX;
    public string InteractSound;
    public bool InteractMove, WalkNow;
    public float InteractShake;
    public string GiveEffect;
    public Vector2 Offset;

    public Vector2 Scale;

    public string SpritePath;
    public Sprite CharacterSprite;
    public string[] TransitionChoices;
    public Sprite TransitionSprite;

    public TalkComponent Talker;
    public Coroutine WalkingSequence;
    public Tween WalkingTween;
    public bool Dying;
    public Shaker DeathShaker;

    public static ParticleType Blood, BloodMinor;
    public ParticleType Petals, PetalsMinor;

    public bool Outline;

    public bool Killable;
    public bool HasGravity;

    public bool Gazpacho, HitPetals;

    public string DespawnFlag, DontMoveFlag;
    public bool NotMoving;

    public SidewaysJumpThru JumpThruLeft, JumpThruRight;
    public DreamNPC(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
        Depth = -11;

        random = new(Calc.Random.Next());
        Collider = new Hitbox(data.Width, data.Height);
        StayOnLedge = data.Bool("stayOnLedge", false);
        Offset = offset;
        WalkDuration = data.Float("walkDuration", 1f);
        WalkChance = data.Float("walkChance", 15f) / 100f;
        WalkIntervalMin = data.Float("walkIntervalMin", 0.5f);
        WalkIntervalMax = data.Float("walkIntervalMax", 2.5f);
        WalkDistance = data.Float("walkDistance", 8f);
        PlayerLove = (data.Float("playerLove", 0f) / 200f) + 0.5f;
        InteractFlag = data.String("flag");
        BounceFlag = data.String("bounceFlag");
        TouchFlag = data.String("touchFlag");
        InteractMove = data.Bool("interactMove", true);
        GiveEffect = data.String("giveEffect");
        Tint = data.HexColor("tint", Color.White);
        InteractSound = data.String("sound", "");
        Outline = data.Bool("outline", true);
        Killable = data.Bool("killable", true);
        HasGravity = data.Bool("hasGravity", true);
        Gazpacho = data.Bool("gazpacho", false);
        HitPetals = data.Bool("petals", false);
        DespawnFlag = data.String("despawnFlag", "");
        InteractShake = data.Float("interactShake", -1f);
        DontMoveFlag = data.String("dontMoveFlag");
        if (HitPetals)
        {
            Color[] colors = [.. data.String("petalColors", "e880b2,a1354c").Split(',').Select(Calc.HexToColor)];

            Petals = new ParticleType(Blood)
            {
                Size = 1.1f,
                LifeMin = 1f,
                LifeMax = 2f,
                Color = colors[0],
                Color2 = colors[1],
                SourceChooser = new Chooser<MTexture>(GFX.Game["particles/petal"], GFX.Game["particles/shard"]),
                RotationMode = ParticleType.RotationModes.Random,
                SpinMin = -6f,
                SpinMax = 6f,
                ScaleOut = true,
                Acceleration = new Vector2(0f, 180f),
                Friction = 175f,
                SpeedMultiplier = 0.78f,
                DirectionRange = 360f,
            };

            PetalsMinor = new ParticleType(BloodMinor)
            {
                LifeMin = 0.5f,
                LifeMax = 2f,
                Color = colors[0],
                Color2 = colors[1],
                Acceleration = new Vector2(0f, 180f),
                Friction = 155f,
                SpeedMultiplier = 0.76f,
                DirectionRange = 360f,
            };
        }

        if (!HasGravity) TreatNaive = true;
        Scale = Vector2.One;
        SFX = new SoundSource(new Vector2(data.Width / 2, data.Height / 2), "");
        Add(SFX);

        if (data.Bool("talker", false))
        {
            Add(Talker = new TalkComponent(new Rectangle(-4, 0, data.Width + 8, data.Height), new Vector2(Width / 2, -4), player =>
            {

                if (!string.IsNullOrWhiteSpace(GiveEffect))
                {
                    EffectComponent.GiveEffect(GiveEffect, player);
                    GiveEffect = null;
                }
                else
                {
                    if (!string.IsNullOrEmpty(InteractSound))
                    {
                        SFX.Play(InteractSound);
                    }

                    if (InteractShake > 0)
                    {
                        DeathShaker.ShakeFor(InteractShake, false);
                    }

                    if (InteractMove)
                    {
                        WalkNow = true;
                        Logger.Debug(nameof(sunset_dream), "wa");
                    }
                }

                if (!string.IsNullOrWhiteSpace(InteractFlag))
                {
                    (player.Scene as Level).Session.SetFlag(InteractFlag, true);
                    Alarm.Set(this, 0f, () => (Scene as Level).Session.SetFlag(InteractFlag, false));
                }
            }));
            Talker.UI = new UpCloseTalkUI(Talker);
        }

        CharacterSprite = new Sprite(GFX.Game, SpritePath = data.String("sprite", "objects/sunsetquasar/dreammap/npc/a"))
        {
            Position = new(Width / 2f, Height)
        };
        CharacterSprite.AddLoop("idle", "_idle", 0.2f);
        CharacterSprite.AddLoop("walk", "_walk", Gazpacho ? 0.025f : 0.2f);
        Add(CharacterSprite);
        CharacterSprite.Play("idle");
        CharacterSprite.Origin = new Vector2(CharacterSprite.Width / 2, CharacterSprite.Height);
        CharacterSprite.Color = Tint;

        TransitionChoices = data.String("transitionSprites", "").Split(',');

        Add(new PlayerCollider(OnBounce, new Hitbox(Width - 2, Height / 2f, 1, 0)));

        Add(WalkingSequence = new Coroutine(Sequence()));

        Component collider = sunset_dreamModule.KelperInterop.CreateNailColliderDelegate?.Invoke((Player player, Vector2 nailDir) =>
        {
            if (player.Scene is Level level)
            {
                if (level.Session.GetFlag("chill_with_the_nail")) return;

                level.Session.SetFlag("chill_with_the_nail", true);
                level.OnEndOfFrame += () =>
                {
                    level.Session.SetFlag("chill_with_the_nail", false);
                };

                if (!Dying && !NotMoving && Killable)
                {
                    Dying = true;
                    if (Gazpacho)
                    {
                        Add(new Coroutine(GazpachoSequence()));
                    }
                    else
                    {
                        Add(new Coroutine(Die()));
                    }
                }
                sunset_dreamModule.KelperInterop.ConsumeNailSwing?.Invoke();
            }
        });

        if (collider is not null) Add(collider);

        Add(DeathShaker = new Shaker(false));
    }

    private void Level_OnEndOfFrame()
    {
        throw new NotImplementedException();
    }

    public IEnumerator Transition(string[] choices)
    {
        string choice = Calc.Random.Choose(choices);
        CharacterSprite.Play("idle");
        TransitionSprite = new Sprite(GFX.Game, choice)
        {
            Position = new(Width / 2f, Height)
        };
        TransitionSprite.AddLoop("idle", "_idle", 0.2f);
        TransitionSprite.AddLoop("walk", "_walk", Gazpacho ? 0.025f : 0.2f);
        Add(TransitionSprite);
        TransitionSprite.Play("idle");
        TransitionSprite.Origin = new Vector2(TransitionSprite.Width / 2, TransitionSprite.Height);
        TransitionSprite.Color = Color.Transparent;

        Tween.Set(this, Tween.TweenMode.Oneshot, 1f, Ease.SineIn, t =>
        {
            TransitionSprite.Color = Tint * t.Eased;
            TransitionSprite.Scale = CharacterSprite.Scale;
        });

        yield return 1f;

        TransitionSprite.CloneInto(CharacterSprite);
        SpritePath = choice;
        Remove(TransitionSprite);
        Dying = false;
        WalkingSequence.Active = true;
        WalkingTween?.Active = true;
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);

        if (!string.IsNullOrWhiteSpace(DespawnFlag) && (scene as Level).Session.GetFlag(DespawnFlag))
        {
            RemoveSelf();
        }

        // hardcode it like a beast
        if ((Scene as Level).Session.GetFlag("sunset_dream_many_npc_kills") && (Scene as Level).Session.Level.StartsWith("bright-"))
        {
            RemoveSelf();
        }

        scene.Add(JumpThruLeft = new SidewaysJumpThru(Position, (int)Height, false, "MaxHelpingHand/invisible", 0f, false, false, false, 32, true, false));
        scene.Add(JumpThruRight = new SidewaysJumpThru(Position + Vector2.UnitX * (Width - 8), (int)Height, true, "MaxHelpingHand/invisible", 0f, false, false, false, 32, true, false));

        if (Talker != null)
        {
            scene.Add(Talker.UI);
        }

        if (string.IsNullOrWhiteSpace(InteractFlag)) return;
        (scene as Level).Session.SetFlag(InteractFlag, false);
    }

    public override void Removed(Scene scene)
    {
        base.Removed(scene);
        JumpThruLeft.RemoveSelf();
        JumpThruRight.RemoveSelf();
    }

    public void OnCollideV(CollisionData data)
    {
        if (VerticalSpeed > 0f) VerticalSpeed = 0f;
    }

    public override void Update()
    {
        if (!string.IsNullOrWhiteSpace(DontMoveFlag))
        {
            if ((Scene as Level).Session.GetFlag(DontMoveFlag) && !NotMoving)
            {
                NotMoving = true;
                WalkingSequence.Active = false;
                WalkingTween?.Active = false;
            }
            else if (NotMoving && !(Scene as Level).Session.GetFlag(DontMoveFlag))
            {
                NotMoving = false;
                WalkingSequence.Active = true;
                WalkingTween?.Active = true;
            }
        }

        base.Update();
        if (!OnGround() && HasGravity && !Dying && !NotMoving)
        {
            VerticalSpeed += Gravity * Engine.DeltaTime;
        }
        MoveV(VerticalSpeed * Engine.DeltaTime, OnCollideV);
        Scale = Calc.Approach(Scale, Vector2.One, Engine.DeltaTime * 4);

        foreach (DreamNPCCollider component in base.Scene.Tracker.GetComponents<DreamNPCCollider>())
        {
            component.Check(this);
        }

        // hardcode it like a beast
        if ((Scene as Level).Session.GetFlag("sunset_dream_many_npc_kills") && (Scene as Level).Session.Level.StartsWith("bright-"))
        {
            RemoveSelf();
        }
    }
    [OnLoad]
    public static void Load()
    {
        On.Celeste.Spring.ctor_Vector2_Orientations_bool += Spring_ctor_Vector2_Orientations_bool;
    }
    [OnUnload]
    public static void Unload()
    {
        On.Celeste.Spring.ctor_Vector2_Orientations_bool -= Spring_ctor_Vector2_Orientations_bool;
    }

    private static void Spring_ctor_Vector2_Orientations_bool(On.Celeste.Spring.orig_ctor_Vector2_Orientations_bool orig, Spring self, Vector2 position, Spring.Orientations orientation, bool playerCanUse)
    {
        orig(self, position, orientation, playerCanUse);

        if (self.Orientation != Spring.Orientations.Floor) return;

        var collider = new DreamNPCCollider((p) =>
        {
            if (p.HitSpring(self))
            {
                self.BounceAnimate();
            }
        })
        {
            Collider = new Hitbox(16f, 10f, -8f, -10f)
        };

        self.Add(collider);
    }


    public bool HitSpring(Spring spring)
    {
        if (spring.Orientation == Spring.Orientations.Floor && VerticalSpeed >= 0f)
        {
            VerticalSpeed = -160f;
            return true;
        }
        return false;
    }

    public void OnBounce(Player player)
    {
        if (player.Speed.Y < 0) return;

        player.Bounce(Math.Max(player.Y - 4f, Top));
        Audio.Play(Gazpacho ? "event:/modded/sunset_dream/gazpacho" : "event:/game/general/thing_booped", Position);
        Celeste.Freeze(0.02f);
        Scale = new Vector2(1.25f, 0.75f);

        if (!string.IsNullOrWhiteSpace(BounceFlag))
        {
            (player.Scene as Level).Session.SetFlag(BounceFlag, true);
            Alarm.Set(this, 0f, () => (Scene as Level).Session.SetFlag(BounceFlag, false));
        }
    }

    public void OnPlayer(Player player)
    {
        if (!string.IsNullOrWhiteSpace(TouchFlag))
        {
            (player.Scene as Level).Session.SetFlag(TouchFlag, true);
            Alarm.Set(this, 0f, () => (Scene as Level).Session.SetFlag(TouchFlag, false));
        }
    }

    public new void MoveV(float moveV, Collision onCollide = null, Solid pusher = null)
    {
        if (Dying) return;
        float oldY = Y;
        if (HasGravity)
        {
            base.MoveV(moveV, onCollide, pusher);
        }
        else
        {
            base.NaiveMove(Vector2.UnitY * moveV);
        }
        int delta = (int)(Y - oldY); //this includes all the subpixel stuff, pass it onto the platform instead of the decimal moveV
        JumpThruLeft.Position.Y += delta;
        JumpThruRight.Position.Y += delta;
    }

    public new void MoveH(float moveH, Collision onCollide = null, Solid pusher = null)
    {
        if (Dying) return;

        float oldX = X;
        if (HasGravity)
        {
            base.MoveH(moveH, onCollide, pusher);
        }
        else
        {
            base.NaiveMove(Vector2.UnitX * moveH);
        }
        int delta = (int)(X - oldX); //this includes all the subpixel stuff, pass it onto the platform instead of the decimal moveH

        if (Math.Sign(delta) < 0)
        {
            CharacterSprite.FlipX = true;
        }
        else if (Math.Sign(delta) > 0)
        {
            CharacterSprite.FlipX = false;
        }

        if (Scene.Tracker.GetEntity<Player>() is { } player)
        {
            if (Collidable && player.Collidable && CollideCheck(player))
            {
                OnPlayer(player);
            }
            if (JumpThruLeft is not null && JumpThruLeft.Scene is not null && JumpThruLeft.CollideCheckOutside<Player>(JumpThruLeft.Position + new Vector2(delta, 0)) && Math.Sign(delta) == (JumpThruLeft.AllowLeftToRight ? 1 : -1))
            {

                Solid fake = new(JumpThruLeft.Position, JumpThruLeft.Width, JumpThruLeft.Height, false)
                {
                    AllowStaticMovers = false,
                    Scene = Scene
                };
                fake.Added(Scene);
                fake.Awake(Scene);

                Collision backup = player.SquishCallback;

                try
                {
                    AllowPushing = false;
                    player.SquishCallback = player.OnCollideH;
                    fake.MoveHExact(delta);
                }
                finally
                {
                    AllowPushing = true;
                    player.SquishCallback = backup;
                }
            }

            else if (JumpThruRight is not null && JumpThruRight.Scene is not null && JumpThruRight.CollideCheckOutside<Player>(JumpThruRight.Position + new Vector2(delta, 0)) && Math.Sign(delta) == (JumpThruRight.AllowLeftToRight ? 1 : -1))
            {

                Solid fake = new(JumpThruRight.TopRight - Vector2.UnitX * JumpThruRight.Width, JumpThruRight.Width, JumpThruRight.Height, false)
                {
                    AllowStaticMovers = false,
                    Scene = Scene
                };
                fake.Added(Scene);
                fake.Awake(Scene);

                Collision backup = player.SquishCallback;

                try
                {
                    AllowPushing = false;
                    player.SquishCallback = player.OnCollideH;
                    fake.MoveHExact(delta);
                }
                finally
                {
                    AllowPushing = true;
                    player.SquishCallback = backup;
                }
            }
        }

        JumpThruLeft.Position.X += delta;
        JumpThruRight.Position.X += delta;
    }

    public new void MoveToX(float toX, Collision onCollide = null)
    {
        MoveH((float)((double)toX - (double)Position.X - (double)movementCounter.X), onCollide);
    }

    public new void MoveToY(float toY, Collision onCollide = null)
    {
        MoveV((float)((double)toY - (double)Position.Y - (double)movementCounter.Y), onCollide);
    }

    public IEnumerator GazpachoSequence()
    {
        WalkingSequence.Active = false;
        WalkingTween?.Active = false;
        DeathShaker.ShakeFor(0.25f, false);

        Level level = Scene as Level;

        if (level.Tracker.GetEntity<Player>() is Player player)
        {
            player.StateMachine.State = Player.StDummy;
            player.DummyAutoAnimate = true;
            Audio.Play("event:/modded/sunset_dream/npc_hit_nouse", Center);
            Celeste.Freeze(0.1f);

            Alarm.Set(player, 0.5f, () =>
            {
                player.StateMachine.State = Player.StNormal;
            });
        }

        level.Add(new GazpachoHat(CharacterSprite.RenderPosition + new Vector2((CharacterSprite.Width / 2f) - 8f - 4f, -(CharacterSprite.Height + 2f)), Calc.AngleToVector(random.Range(-180, 0) * Calc.DegToRad, random.Range(70f, 180f))));

        yield return 0.5f;

        Dying = false;
        WalkingSequence.Active = true;
        WalkingTween?.Active = true;
    }

    public IEnumerator Die()
    {
        SFX?.Stop(false);

        WalkingSequence.Active = false;
        WalkingTween?.Active = false;
        Level level = Scene as Level;

        level.ParticlesFG.Emit(HitPetals ? Petals : Blood, Calc.Random.Range(9, 12), Center, new Vector2(2, 2));
        level.ParticlesFG.Emit(HitPetals ? PetalsMinor : BloodMinor, Calc.Random.Range(14, 20), Center, new Vector2(4, 4));

        string[] choices = [.. TransitionChoices.Where(c => !c.Equals(SpritePath))];

        if (choices.Length < 1 || string.IsNullOrWhiteSpace(choices[0]))
        {
            Color currentTint = Tint;
            Color newTint = Tint.Multiply(Color.Red);
            Tween.Set(this, Tween.TweenMode.Oneshot, 0.5f, Ease.SineInOut, (t) =>
            {
                CharacterSprite.Color = Color.Lerp(currentTint, newTint, t.Eased);
            });
        }

        DeathShaker.ShakeFor(0.5f, false);
        if (Scene.Tracker.GetEntity<Player>() is Player player)
        {
            player.StateMachine.State = Player.StDummy;
            player.DummyAutoAnimate = true;
            Audio.Play("event:/modded/sunset_dream/npc_death", Center);
            Celeste.Freeze(0.1f);

            Alarm.Set(player, 0.5f, () =>
            {
                player.StateMachine.State = Player.StNormal;
            });

            yield return 0.5f;

            if (choices.Length >= 1 && !string.IsNullOrWhiteSpace(choices[0]))
            {
                Audio.Play("event:/modded/sunset_dream/morph", Center);
                yield return Transition(choices);
            }
            else
            {
                Entity entity = new(Position);
                DeathEffect component = new(new Color(Calc.Random.Next(255), Calc.Random.Next(255), Calc.Random.Next(255), Calc.Random.Next(255)), Center - Position)
                {
                    OnEnd = entity.RemoveSelf
                };
                entity.Add(component);
                entity.Depth = -1000000;
                Scene.Add(entity);
                RemoveSelf();
                (Scene as Level).Displacement.AddBurst(Center, 0.5f, 0, 32, 1f, Ease.CubeOut, Ease.CubeOut);

                Audio.Play("event:/game/05_mirror_temple/seeker_death", Position);

                sunset_dreamModule.Session.UniqueNPCsKilled.Add(SourceId);
                //Logger.Debug(nameof(sunset_dream), $"Unique NPCs killed: {sunset_dreamModule.Session.UniqueNPCsKilled.Count}");
                level.Session.SetCounter("sunset_dream_npc_kills", sunset_dreamModule.Session.UniqueNPCsKilled.Count);
            }


        }
    }
    public IEnumerator Sequence()
    {
        while (true)
        {
            float interval = random.Range(WalkIntervalMin, WalkIntervalMax);
            float wait = 0f;
            while (wait < interval)
            {
                if (WalkNow)
                {
                    break;
                }
                yield return null;
                wait += Engine.DeltaTime;
            }

            RandomTimer = 0.1f;
            while (true)
            {
                if (WalkNow)
                {
                    break;
                }
                if (RandomTimer >= 0.1f)
                {
                    RandomTimer = 0;
                    if (random.Chance(WalkChance))
                    {
                        break;
                    }
                }
                RandomTimer += Engine.DeltaTime;
                yield return null;
            }

            bool shouldMove = true;
            float distance = 0f;
            while (true)
            {
                bool wasPlayerLove = false;
                shouldMove = true;
                distance = random.Choose(-WalkDistance, WalkDistance);

                if (Scene.Tracker.GetEntity<Player>() is { } player)
                {
                    if (random.Chance(PlayerLove))
                    {
                        if (PlayerLove > 0.5)
                        {
                            wasPlayerLove = true;
                        }
                        distance = WalkDistance;
                    }
                    else
                    {
                        distance = -WalkDistance;
                    }
                    if (player.Center.X < Center.X) distance *= -1;
                }
                TargetX = X + distance;

                // check if movement is valid
                float oldX = X;
                X = TargetX ?? X + distance;

                // if enabled, don't move off ledges
                // don't try to move where the player is
                if ((StayOnLedge && !OnGround()))
                {
                    //Logger.Debug(nameof(sunset_dream), "i'd fall down a ledge");
                    shouldMove = false;
                }
                else if (CollideCheck<Player>() && !wasPlayerLove && !Gazpacho)
                {
                    //Logger.Debug(nameof(sunset_dream), "there was a player in the way");
                    shouldMove = false;
                }
                else
                {
                    // don't try to move where other NPCs are or will move to
                    foreach (DreamNPC npc in Scene.Tracker.GetEntities<DreamNPC>())
                    {
                        if (npc == this) continue;

                        if (npc.TargetX.HasValue)
                        {
                            float oldOtherX = npc.X;
                            npc.X = npc.TargetX.Value;

                            if (CollideCheck(npc))
                            {
                                //Logger.Debug(nameof(sunset_dream), "there will be an npc in the way");
                                shouldMove = false;
                            }

                            npc.X = oldOtherX;
                        }
                        else if (CollideCheck(npc))
                        {
                            //Logger.Debug(nameof(sunset_dream), "there was an npc in the way");
                            shouldMove = false;
                        }

                        if (!shouldMove) break;
                    }
                }

                X = oldX;

                if (shouldMove)
                {
                    break;
                }
                yield return 0.05f;
            }

            //Logger.Debug(nameof(sunset_dream), $"distance: {distance}");
            if (distance != 0)
            {
                WalkNow = false;
                yield return new SwapImmediately(Walk(distance, WalkDuration));
            }

            TargetX = null;
        }
    }

    public IEnumerator Walk(float move, float duration)
    {
        (Talker?.UI as UpCloseTalkUI)?.HideTalker = true;
        CharacterSprite.Play("walk");
        float initialX = X;
        float targetX = X + move;
        WalkingTween = Tween.Set(this, Tween.TweenMode.Oneshot, duration, Ease.Linear, (t) =>
        {
            float target = Calc.LerpClamp(initialX, targetX, t.Eased);
            MoveToX(target);
        });
        yield return duration;
        CharacterSprite.Play("idle");
        WalkNow = false;
        (Talker?.UI as UpCloseTalkUI)?.HideTalker = false;
    }

    public override void Render()
    {
        Vector2 prev = Position;
        Position += DeathShaker.Value;
        CharacterSprite.Scale = Scale;
        if (Outline) CharacterSprite.DrawSimpleOutline();
        base.Render();
        Position = prev;
    }

    [OnLoadContent]
    public static void LoadContent(bool firstLoad)
    {
        Blood = new ParticleType()
        {
            Color = Calc.HexToColor("CC0000") * 0.8f,
            Color2 = Calc.HexToColor("440000") * 0.8f,
            ColorMode = ParticleType.ColorModes.Fade,
            SourceChooser = new Chooser<MTexture>(GFX.Game["particles/blob"], GFX.Game["particles/fire"]),
            FadeMode = ParticleType.FadeModes.Late,
            SpeedMin = 40f,
            SpeedMax = 120f,
            SpeedMultiplier = 0.84f,
            Acceleration = new Vector2(0f, 320f),
            Friction = 75f,
            Direction = 0f,
            DirectionRange = 180f,
            LifeMin = 0.5f,
            LifeMax = 1f,
            Size = 0.8f,
            SizeRange = 0.5f,
            SpinMin = -10,
            SpinMax = 10,
            SpinFlippedChance = true,
            RotationMode = ParticleType.RotationModes.Random,
            ScaleOut = true,
        };

        BloodMinor = new ParticleType()
        {
            Color = Calc.HexToColor("BB0000") * 0.8f,
            Color2 = Calc.HexToColor("440000") * 0.8f,
            ColorMode = ParticleType.ColorModes.Fade,
            Source = Draw.Pixel,
            FadeMode = ParticleType.FadeModes.Late,
            SpeedMin = 10f,
            SpeedMax = 180f,
            SpeedMultiplier = 0.8f,
            Acceleration = new Vector2(0f, 320f),
            Friction = 65f,
            Direction = 0f,
            DirectionRange = 180f,
            LifeMin = 0.1f,
            LifeMax = 1f,
            Size = 1f,
            SizeRange = 0f,
            SpinMin = 0,
            SpinMax = 0,
            SpinFlippedChance = false,
            RotationMode = ParticleType.RotationModes.None,
            ScaleOut = false,
        };
    }
}
