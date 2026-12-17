using Celeste.Mod.sunset_dream.Effects;
using MonoMod.Cil;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream;

public static class Teleportation
{
    public class AfterTeleport(Player player, bool error) : Entity(Vector2.Zero)
    {
        public readonly Player Player = player;
        public readonly bool Error = error;

        public override void Awake(Scene scene)
        {
            base.Awake(scene);
            //(Scene as Level)?.DoScreenWipe(wipeIn: true);
            Logger.Debug(nameof(sunset_dream), $"Player: {(Player == null ? "null" : Player.ToString())}, Level: {(Player.level == null ? "null" : Player.level.ToString())}");
            Player.Scene = Player.level = (Scene as Level);
            (Scene as Level).Camera.Position = Player.CameraTarget;
            Add(new Coroutine(TASHelperCameraPatch()));
            //Player.StateMachine.State = 0;
            if (Error)
            {
                Scene.Add(new MiniTextbox("FEMTOHELPER_ERRORHANDLER_INVALID_ROOM"));
            }
        }

        public IEnumerator TASHelperCameraPatch()
        {
            Player player = Scene.Tracker.GetEntity<Player>();
            if (player == null) yield break;
            Level level = Scene as Level;
            level.Camera.Position = Player.CameraTarget;
            yield return null;
            level.Camera.Position = Player.CameraTarget;
        }

        public override void Render()
        {
            base.Render();
        }
    }

    public class AfterZoomTeleport() : Entity()
    {
        public override void Awake(Scene scene)
        {
            base.Awake(scene);
            Add(new Coroutine(PostTeleport()));
        }

        public IEnumerator PostTeleport()
        {
            Player player = Scene.Tracker.GetEntity<Player>();
            if (player == null) yield break;
            Level level = Scene as Level;
            level.Zoom = 40;
            level.ZoomFocusPoint = Vector2.Clamp(player.Center - level.Camera.Position + new Vector2(0, -4), Vector2.Zero, new Vector2(Utils.GameplayWidth, Utils.GameplayHeight));
            player.StateMachine.State = Player.StDummy;
            yield return null;
            yield return SnapshotManager.Get(Scene).FadeOut(0.25f);

            yield return level.ZoomBack(1.5f);

            player.StateMachine.State = Player.StNormal;
        }
    }

    public static IEnumerator FadeWarp(Player player, string roomName, bool sine, bool melt, bool fade, int index = 0, float duration = 1f, Vector2? relativeOffset = null, float dummyTime = 1f, float? blockySize = null)
    {
        IEnumerator after()
        {
            if (Engine.Scene is not Level level) yield break;
            Player player = Engine.Scene.Tracker.GetEntity<Player>();
            if (player == null) yield break;
            player.StateMachine.State = Player.StDummy;
            yield return null;
            Alarm.Set(player, Math.Min(dummyTime, duration), () =>
            {
                player.StateMachine.State = Player.StNormal;
            });
            yield return SnapshotManager.Get(level).FadeOut(duration, fade ? 0f : 1f, sine, melt, blockySize);
        }
        Level level = player.Scene as Level;
        level.PauseLock = true;
        player.StateMachine.State = Player.StDummy;
        yield return null;
        TeleportPlayer(player, roomName, index, null, relativeOffset);
        level.OnEndOfFrame += () =>
        {
            player?.Add(new Coroutine(after()));
        };
        level.PauseLock = false;
        yield return null;
    }

    public static IEnumerator ZoomTeleport(Player player, string roomName)
    {
        Level level = player.SceneAs<Level>();
        SnapshotManager.Get(level);
        player.StateMachine.state = Player.StDummy;
        //kill all talk component UI but it's okay because we're leaving anyway
        level.Entities.FindAll<TalkComponent.TalkComponentUI>().ForEach(t => t.RemoveSelf());
        if (EffectComponent.Get(player) is { } ec && ec.Effect is not null)
        {
            //wait a frame because bullshit :middle_finger: fuck youuuu "look at my lock modes!"
            yield return null;
            ec.ApplyEffect(null, fast_particles: true);
            yield return 0.3f;
            player.Drop();
            yield return 0.35f;
        }
        const float timeFactor = 0.0005f;

        TimeRateModifier timeRateModifier = new(timeFactor, true);
        player.Add(timeRateModifier);
        Audio.Play("event:/modded/sunset_dream/wakeup");
        level.PauseLock = true;
        yield return level.ZoomTo(Vector2.Clamp(player.Center - level.Camera.Position + new Vector2(0, -4), Vector2.Zero, new Vector2(Utils.GameplayWidth, Utils.GameplayHeight)), 40, 1.5f / (1 / timeFactor));
        SnapshotManager.RenderToBuffer(level);
        SnapshotManager.Get(level).Alpha = 1f;
        yield return null; // wait a frame so you don't get garbage rendering
        TeleportPlayer(player, roomName, 0, false, null, timeRateModifier, false);//level.DoScreenWipe(wipeIn: false, new Action(Tp));
        level.OnEndOfFrame += () =>
        {
            if (player is Player)
            {
                player.level.Add(new AfterZoomTeleport());
            }
        };
        level.PauseLock = false;
        yield return null;
    }

    public static IEnumerator PixelateTeleport(Player player, string roomName, bool increment = false, int index = 0, bool? setDreaming = null)
    {
        Level level = player.Scene as Level;
        level.PauseLock = true;
        player.StateMachine.State = Player.StDummy;
        SnapshotManager manager = SnapshotManager.Get(level);
        yield return null;
        SnapshotManager.RenderToBuffer(level);
        manager.Alpha = 1f;
        yield return manager.EasePixelation(1f, 40, (t) =>
        {
            TeleportPlayer(player, roomName, index, setDreaming);
            level.OnEndOfFrame += () =>
            {
                player.DummyAutoAnimate = true;
                manager.Add(new Coroutine(manager.EasePixelation(1f, 0, (t) =>
                {
                    player.StateMachine.State = Player.StNormal;
                    manager.Alpha = 0f;
                }, true)));
            };
            level.PauseLock = false;
        }, true);
    }

    public static void TeleportPlayer(Player player, string room, int SpawnIndex = 0, bool? setDreaming = null, Vector2? relativeOffset = null, TimeRateModifier timeRateModifier = null, bool keepHoldables = true)
    {
        if (player == null || player.Scene == null) return;
        if (timeRateModifier != null)
        {
            timeRateModifier.Multiplier = 1f;
            player.Remove(timeRateModifier);
        }
        Level level = player.Scene as Level;

        bool changed_dreaming = setDreaming.HasValue && setDreaming != level.Session.Dreaming;

        if (changed_dreaming)
        {
            // swap hashset elements #scuffed
            EntityID[] keys = new EntityID[level.Session.Keys.Count];
            EntityID[] dreamKeys = new EntityID[sunset_dreamModule.Session.DreamKeys.Count];
            level.Session.Keys.CopyTo(keys);
            sunset_dreamModule.Session.DreamKeys.CopyTo(dreamKeys);
            
            level.Session.Keys.Clear();
            sunset_dreamModule.Session.DreamKeys.Clear();

            foreach (EntityID key in dreamKeys)
            {
                level.Session.Keys.Add(key);
            }
            foreach (EntityID key in keys)
            {
                sunset_dreamModule.Session.DreamKeys.Add(key);
            }
        }
        
        level.OnEndOfFrame += () =>
        {
            string RoomName = room;
            if (room is null)
            {
                RoomName = "center-" + sunset_dreamModule.SaveData.DreamCount.ToString();
                sunset_dreamModule.SaveData.DreamCount++;
                if (level.Session.MapData.Get("center-" + sunset_dreamModule.SaveData.DreamCount.ToString()) == null) sunset_dreamModule.SaveData.DreamCount = 0;
            }

            Vector2 pos, playerDelta;
            Leader leader;

            //what is this?
            //new Vector2(level.LevelOffset.X + level.Bounds.Width - player.X, player.Y - level.LevelOffset.Y);
            Vector2 levelOffset = level.LevelOffset;
            Vector2 vector2 = level.Camera.Position - level.LevelOffset;
            pos = player.Position;

            Vector2 roomRelativePos = player.Position - levelOffset;

            leader = player.Get<Leader>();

            Leader.StoreStrawberries(leader);
            if (changed_dreaming)
            {
                leader.LoseFollowers();
            }
            else
            {

                foreach (Follower item in leader.Followers.Where(f => f.Entity != null))
                {
                    item.Entity.AddTag(Tags.Global);
                    level.Session.DoNotLoad.Add(item.ParentEntityID);
                }

            }

            Holdable hold = player.Holding;
            hold?.Entity.AddTag(Tags.Global);

            Facings lastFacing = player.Facing;

            //player.Drop();

            Vector2 cameraDelta = level.Camera.Position - pos;
            int dashes = player.Dashes;
            level.Remove(player);
            level.UnloadLevel();
            bool error = true;
            LevelData newLevelData = level.Session.MapData.Get(RoomName);
            if (newLevelData != null)
            {
                level.Session.Level = RoomName;
                error = false;
            }
            else
            {
                foreach (var d in level.Session.MapData.Levels.Where(d => d.Name.Trim() == RoomName))
                {
                    level.Session.Level = d.Name;
                    error = false;
                }
            }

            level.Session.RespawnPoint = level.Session.LevelData.Spawns[Calc.Clamp(SpawnIndex, 0, level.Session.LevelData.Spawns.Count - 1)];

            level.Session.FirstLevel = false;
            level.Add(player);
            Logger.Debug(nameof(sunset_dream), level.Session.Keys.Count.ToString());
            level.LoadLevel(Player.IntroTypes.Transition);

            player.Facing = lastFacing;

            if (relativeOffset.HasValue)
            {
                player.Position = level.LevelOffset + roomRelativePos + relativeOffset.Value;
            } 
            else
            {
                player.Position = level.Session.RespawnPoint.Value;
            }
            

            playerDelta = player.Position - pos;
            level.Camera.Position = player.Position + cameraDelta;
            if (level.Camera.Position.X < level.Bounds.Left) level.Camera.Position = new Vector2(level.Bounds.Left, level.Camera.Position.Y);
            if (level.Camera.Position.Y < level.Bounds.Top) level.Camera.Position = new Vector2(level.Camera.Position.X, level.Bounds.Top);
            if (level.Camera.Position.X + 320 > level.Bounds.Right) level.Camera.Position = new Vector2(level.Bounds.Right, level.Camera.Position.Y);
            if (level.Camera.Position.Y + 180 > level.Bounds.Bottom) level.Camera.Position = new Vector2(level.Camera.Position.X, level.Bounds.Bottom);

            //player.Facing = Calc.Random.Choose<Facings>(Facings.Left, Facings.Right);
            player.Hair.MoveHairBy(level.LevelOffset - levelOffset);
            /*
                if (level.Wipe != null)
                {
                    level.Wipe.Cancel();
                }
                */
            player.Visible = true;
            player.Sprite.Visible = true;

            if (hold != null)
            {
                hold.Entity.Position += playerDelta;
                hold.Entity.RemoveTag(Tags.Global);
            }

            Leader.RestoreStrawberries(leader);

            if (changed_dreaming)
            {
                leader.PastPoints.Clear();
                foreach (EntityID key in level.Session.Keys)
                {
                    level.Add(new Key(player, key));
                }
                foreach (Follower item2 in leader.Followers.Where(f => f.Entity != null))
                {
                    leader.PastPoints.Add(item2.Entity.Position);
                }
            } 
            else
            {
                foreach (Follower item2 in leader.Followers.Where(f => f.Entity != null))
                {
                    item2.Entity.Position += playerDelta;
                    item2.Entity.RemoveTag(Tags.Global);
                    level.Session.DoNotLoad.Remove(item2.ParentEntityID);
                }
                leader.TransferFollowers();
            }

            level.Session.SetFlag("transition_assist", true);
            player.Speed = Vector2.Zero;

            level.Session.Dreaming = setDreaming ?? level.Session.Dreaming;
            
            //level.DoScreenWipe(wipeIn: true);
            level.Add(new AfterTeleport(player, error));
        };
    }
}
