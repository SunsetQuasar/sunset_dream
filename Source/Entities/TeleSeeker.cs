using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[TrackedAs(typeof(Seeker))]
[CustomEntity("sunset_dream/TeleSeeker")]
public class TeleSeeker : Seeker
{
    public string Destination = "";
    public bool Gotcha = false;
    public readonly int SpawnIndex;
    public readonly string RequiredFlag;
    public TeleSeeker(EntityData data, Vector2 offset) : base(data, offset)
    {
        foreach (PlayerCollider pc in Components.GetAll<PlayerCollider>())
        {
            if (pc.OnCollide == OnAttackPlayer)
            {
                pc.OnCollide = AttackPlayer;
            }
            else if (pc.OnCollide == OnBouncePlayer)
            {
                pc.OnCollide = BouncePlayer;
            }
        }

        Destination = data.String("destination", "");
        SpawnIndex = data.Int("spawnIndex", 0);
        RequiredFlag = data.String("requiredFlag");
    }

    public override void Awake(Scene scene)
    {
        base.Awake(scene);
        SnapshotManager.Get(scene);

        if (!string.IsNullOrWhiteSpace(RequiredFlag) && !(scene as Level).Session.GetFlag(RequiredFlag))
        {
            Visible = Collidable = false;
        }
    }

    public override void Update()
    {
        if (!string.IsNullOrWhiteSpace(RequiredFlag) && !(Scene as Level).Session.GetFlag(RequiredFlag))
        {
            return;
        }
        if (!Visible && !Collidable && (string.IsNullOrWhiteSpace(RequiredFlag) || (Scene as Level).Session.GetFlag(RequiredFlag)))
        {
            Visible = Collidable = true;
        }
        base.Update();
    }

    public void AttackPlayer(Player player)
    {
        if (State.State != 4 && !Gotcha)
        {
            //player.Die((player.Center - Position).SafeNormalize());
            SnapshotManager.Get(Scene as Level).Alpha = 1;
            SnapshotManager.RenderToBuffer(Scene as Level);
            Audio.Play("event:/modded/sunset_dream/seeker_got_you", player.Center);
            player.Add(new Coroutine(Teleportation.FadeWarp(player, Destination, true, false, true, SpawnIndex))
            {
                UseRawDeltaTime = true
            });
            Gotcha = true;
            return;
        }
        Collider collider = Collider;
        Collider = bounceHitbox;
        player.PointBounce(Center);
        Speed = (Center - player.Center).SafeNormalize(100f);
        scaleWiggler.Start();
        Collider = collider;
    }

    public void BouncePlayer(Player player)
    {
        Collider collider = Collider;
        Collider = attackHitbox;
        if (CollideCheck(player))
        {
            AttackPlayer(player);
        }
        else
        {
            player.Bounce(Top);
            GotBouncedOn(player);
        }
        Collider = collider;
    }
}
