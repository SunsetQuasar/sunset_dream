using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[CustomEntity("sunset_dream/WarpTrigger")]
public class WarpTrigger : Trigger
{
    public bool NeedsGrounded, PassThrough;
    public bool HasTalker = false;
    public TalkComponent Talker;
    public bool Teleported = false;
    public string Destination;
    public int SpawnIndex;
    public bool Sine, Melt, Fade;
    public float Duration, DummyTime;
    public string Sound;
    public Vector2? RelativeOffset = null;

    public bool Blocked = false;

    public float? BlockySize; 
    public WarpTrigger(EntityData data, Vector2 offset) : base(data, offset)
    {
        NeedsGrounded = data.Bool("needsGrounded", false);
        Destination = data.String("destination", "");
        SpawnIndex = data.Int("spawnIndex", 0);
        Sine = data.Bool("sine", false);
        Melt = data.Bool("melt", false);
        Fade = data.Bool("fade", true);
        Duration = data.Float("duration", 1f);
        Sound = data.String("sound", "");
        PassThrough = data.Bool("passthrough", false);
        DummyTime = data.Float("dummyTime", 1f);

        BlockySize = data.Float("blockySize", -1);
        if (BlockySize < 0) BlockySize = null;

        if (data.Bool("relative", true))
        {
            RelativeOffset = data.Vector2("relativeOffsetX", "relativeOffsetY", Vector2.Zero);
        }
        if (data.Bool("talker", false))
        {
            HasTalker = true;
            Add(Talker = new TalkComponent(new Rectangle(0, 0, data.Width, data.Height), new Vector2(data.Width / 2f, data.Height / 2f) + data.Vector2("talkOffsetX", "talkOffsetY", new Vector2(0, -16)), OnTalk)
            {
                PlayerMustBeFacing = data.Bool("needsFacing", false)
            });
        }
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        SnapshotManager.Get(scene);
    }

    public override void OnEnter(Player player)
    {
        if (player.StateMachine.State == Player.StDummy)
        {
            Blocked = true;
        }
        base.OnEnter(player);
    }

    public override void OnStay(Player player)
    {
        if (Blocked || HasTalker || Teleported || player.StateMachine.State == Player.StDummy || (NeedsGrounded && !player.OnGround()))
        {
            return;
        }

        if (PassThrough && !player.CollideLine(TopCenter, BottomCenter)) return;
        Teleport(player);
    }

    public override void OnLeave(Player player)
    {
        base.OnLeave(player);
        Blocked = false;
    }

    public void OnTalk(Player player)
    {
        Teleport(player);
        Remove(Talker);
    }

    public void Teleport(Player player)
    {
        Teleported = true;
        SnapshotManager.Get(Scene as Level).Alpha = 1;
        SnapshotManager.RenderToBuffer(Scene as Level);
        if (!string.IsNullOrWhiteSpace(Sound)) Audio.Play(Sound, player.Center);
        player.Add(new Coroutine(Teleportation.FadeWarp(player, Destination, Sine, Melt, Fade, SpawnIndex, Duration, RelativeOffset, DummyTime, BlockySize))
        {
            UseRawDeltaTime = true
        });
    }
}
