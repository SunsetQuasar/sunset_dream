using Celeste.Mod.MaxHelpingHand.Entities;
using Celeste.Mod.sunset_dream.Effects;
using MonoMod.Utils;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[Tracked]
[CustomEntity("sunset_dream/DreamNPC")]
public class DreamNPC : Actor
{
    public class UpCloseTalkUI : TalkComponent.TalkComponentUI
    {
        public UpCloseTalkUI(TalkComponent handler) : base(handler)
        {

        }

        public override void Update()
        {
            base.Update();
            Visible = Handler == TalkComponent.PlayerOver;
        }
    }

    private Random random;
    public const float Gravity = 360f;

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
    public bool InteractMove, WalkNow;
    public string GiveEffect;
    public Vector2 Offset;

    public Vector2 Scale;

    public Sprite CharacterSprite;

    public TalkComponent Talker;

    public SidewaysJumpThru JumpThruLeft, JumpThruRight;
    public DreamNPC(EntityData data, Vector2 offset) : base(data.Position + offset)
    {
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
        InteractFlag = data.String("flag");
        InteractFlag = data.String("flag");
        InteractMove = data.Bool("interactMove", true);
        GiveEffect = data.String("giveEffect");

        if (data.Bool("talker", false))
        {
            Add(Talker = new TalkComponent(new Rectangle(-4, 0, data.Width + 8, data.Height), new Vector2(Width / 2, -4), player =>
            {
                if (!string.IsNullOrWhiteSpace(GiveEffect))
                {
                    EffectComponent.GiveEffect(GiveEffect, player);
                    GiveEffect = null;
                }
                else if (InteractMove)
                {
                    WalkNow = true;
                }

                if (!string.IsNullOrWhiteSpace(InteractFlag))
                {
                    (player.Scene as Level).Session.SetFlag(InteractFlag, true);
                    Alarm.Set(this, 0f, () => (Scene as Level).Session.SetFlag(InteractFlag, false));
                }
            }));
            Talker.UI = new UpCloseTalkUI(Talker);
        }

        CharacterSprite = new Sprite(GFX.Game, data.String("sprite", "objects/sunsetquasar/dreammap/npc/a"))
        {
            Position = new(Width / 2f, Height)
        };
        CharacterSprite.AddLoop("idle", "_idle", 1f);
        CharacterSprite.AddLoop("walk", "_walk", 0.2f);
        Add(CharacterSprite);
        CharacterSprite.Play("idle");
        CharacterSprite.Origin = new Vector2(CharacterSprite.Width / 2, CharacterSprite.Height);

        Add(new PlayerCollider(OnBounce, new Hitbox(Width - 2, Height / 2f, 1, 0)));

        Add(new Coroutine(Sequence()));
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);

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
        base.Update();
        if (!OnGround())
        {
            VerticalSpeed += Gravity * Engine.DeltaTime;
            MoveV(VerticalSpeed * Engine.DeltaTime, OnCollideV);
        }
        Scale = Calc.Approach(Scale, Vector2.One, Engine.DeltaTime * 4);
    }

    public void OnBounce(Player player)
    {
        if (player.Speed.Y < 0) return;

        player.Bounce(Math.Max(player.Y - 4f, Top));
        Audio.Play("event:/game/general/thing_booped", Position);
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
        float oldY = Y;
        base.MoveV(moveV, onCollide, pusher);
        int delta = (int)(Y - oldY); //this includes all the subpixel stuff, pass it onto the platform instead of the decimal moveV
        JumpThruLeft.Position.Y += delta;
        JumpThruRight.Position.Y += delta;
    }

    public new void MoveH(float moveH, Collision onCollide = null, Solid pusher = null)
    {
        CharacterSprite.FlipX = Math.Sign(moveH) < 0;

        float oldX = X;
        base.MoveH(moveH, onCollide, pusher);
        int delta = (int)(X - oldX); //this includes all the subpixel stuff, pass it onto the platform instead of the decimal moveH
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

    public IEnumerator Sequence()
    {
        while (true)
        {
            bool shouldMove = true;
            float distance = 0f;
            while (true)
            {
                shouldMove = true;
                distance = random.Choose(-WalkDistance, WalkDistance);

                if (Scene.Tracker.GetEntity<Player>() is { } player)
                {
                    distance = random.Chance(PlayerLove) ? WalkDistance : -WalkDistance;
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
                else if (CollideCheck<Player>())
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
        }
    }

    public IEnumerator Walk(float move, float duration)
    {
        Talker?.Enabled = false;
        CharacterSprite.Play("walk");
        float currentX = X;
        float targetX = X + move;
        Tween.Set(this, Tween.TweenMode.Oneshot, duration, Ease.Linear, (t) =>
        {
            float target = Calc.LerpClamp(currentX, targetX, t.Eased);
            MoveToX(target);
        });
        yield return duration;
        CharacterSprite.Play("idle");
        WalkNow = false;
        Talker?.Enabled = true;
    }

    public override void Render()
    {
        CharacterSprite.Scale = Scale;
        CharacterSprite.DrawSimpleOutline();
        base.Render();
    }
}
