using System.Collections;
using System.Runtime.CompilerServices;
using Celeste;
using FMOD.Studio;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.sunset_dream.Entities;

public class CampfireSleep : CutsceneEntity
{
    private Player player;
    CampfireSleepTrigger trigger;

    private Bonfire bonfire;

    public bool Teleport = false;

    InvisibleBarrier barrier;

    public CampfireSleep(Player player, CampfireSleepTrigger trigger)
        : base(fadeInOnSkip: false, endingChapterAfter: true)
    {
        this.player = player;
        this.trigger = trigger;
    }

    public override void OnBegin(Level level)
    {
        bonfire = level.Tracker.GetEntity<Bonfire>();
        Add(new Coroutine(Cutscene()));
        level.Add(barrier = new InvisibleBarrier(new Vector2(872, -272), 8, 80));
    }

    private IEnumerator Cutscene()
    {
        player.StateMachine.State = Player.StDummy;
        Level level = player.Scene as Level;
        SnapshotManager.Get(level);
        if (bonfire != null && bonfire.mode == Bonfire.Mode.Unlit)
        {
            yield return 0.1f;
            yield return player.DummyWalkTo(bonfire.X - 12f);
            Logger.Debug(nameof(sunset_dream), $"{player.CenterX}, {bonfire.X}");
            yield return 0.1f;
            player.Facing = Facings.Right;
            player.DummyAutoAnimate = false;
            player.Sprite.Play("duck");
            yield return 0.25f;
            bonfire.SetMode(Bonfire.Mode.Lit);
            yield return 0.75f;
        }
        player.Sprite.Play("idle");
        yield return 0.3f;
        player.DummyAutoAnimate = true;
        yield return player.DummyWalkTo(bonfire.X - 24f);
        yield return 0.3f;
        player.DummyAutoAnimate = false;
        player.Facing = Facings.Right;
        player.Sprite.Play("sleep");
        EventInstance sound = Audio.Play("event:/char/madeline/campfire_sit", player.Position);

        float timer = 0;
        while (timer < 4f && !Input.MenuCancel.Pressed && !Input.MenuConfirm.Pressed && !Input.Dash.Pressed && !Input.Jump.Pressed)
        {
            timer += Engine.DeltaTime;
            yield return null;
        }

        if (timer >= 4f) Teleport = true;

        if (!Teleport)
        {
            sound?.stop(STOP_MODE.ALLOWFADEOUT);
            player.DummyAutoAnimate = true;
            player.Jump();
            yield return 0.2f;
            player.StateMachine.State = Player.StNormal;
        }
        EndCutscene(level);
    }

    public override void OnEnd(Level level)
    {
        barrier?.RemoveSelf();

        Get<Coroutine>()?.RemoveSelf();
        if (WasSkipped) Teleport = true;
        player.DummyAutoAnimate = false;
        if (Teleport)
        {
            player.Add(new Coroutine(Teleportation.PixelateTeleport(player, "a_00", true, 0, true)));
        } else
        {
            player.StateMachine.State = Player.StNormal;
            trigger.Collidable = trigger.Active = true;
        }
        
        if (WasSkipped && bonfire != null) {
            player.MoveToX(bonfire.X - 24f);
            player.Y = bonfire.Y;
            player.Speed = Vector2.Zero;
            player.DummyGravity = true;
            player.DummyFriction = true;
            player.DummyAutoAnimate = false;
            player.Sprite.Play("sleep");
            player.Sprite.SetAnimationFrame(player.Sprite.CurrentAnimationTotalFrames - 1);
            player.Facing = Facings.Right;
        }
    }
}

[CustomEntity("sunset_dream/CampfireSleepTrigger")]
public class CampfireSleepTrigger : Trigger
{
    public bool PlayerInside = false;
    public CampfireSleep cutscene;
    public CampfireSleepTrigger(EntityData data, Vector2 offset) : base(data, offset) 
    {

    }

    public override void OnEnter(Player player)
    {
        base.OnEnter(player);
    }

    public override void OnStay(Player player)
    {
        base.OnStay(player);
        if (cutscene is not null && cutscene.Running) return;
        if (!player.OnGround() || PlayerInside) return;
        PlayerInside = true;

        Scene.Add(cutscene = new CampfireSleep(player, this));
        Collidable = Active = false;
    }

    public override void Update()
    {
        base.Update();
        if (!CollideCheck<Player>())
        {
            PlayerInside = false;
        }
    }

    public override void OnLeave(Player player)
    {
        base.OnLeave(player);
        PlayerInside = false;
    }
}