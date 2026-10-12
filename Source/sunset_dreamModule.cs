global using Monocle;
global using Celeste.Mod.Entities;
global using Microsoft.Xna.Framework;

using Celeste.Mod.Helpers;
using Celeste.Mod.sunset_dream.Effects;
using Mono.Cecil;
using MonoMod.Cil;
using MonoMod.ModInterop;
using MonoMod.RuntimeDetour;
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Collections.Generic;

namespace Celeste.Mod.sunset_dream;

public class StupidBullshitEntity : Entity
{
    public class DelayedCameraRequest(Player player, bool error) : Entity(Vector2.Zero)
    {
        public readonly Player Player = player;
        public readonly bool Error = error;

        public override void Awake(Scene scene)
        {
            base.Awake(scene);
            //(Scene as Level)?.DoScreenWipe(wipeIn: true);
            (Scene as Level).Camera.Position = Player.CameraTarget;
            Add(new Coroutine(TASHelperCameraPatch()));
            Player.StateMachine.State = 0;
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
            level.Zoom = 40;
            level.ZoomFocusPoint = player.Center - level.Camera.Position;
            yield return null;
            level.Camera.Position = Player.CameraTarget;
            player.StateMachine.state = Player.StDummy;
            yield return level.ZoomBack(1.5f);
            player.StateMachine.state = Player.StNormal;
        }

        public override void Render()
        {
            base.Render();
        }
    }

    public StupidBullshitEntity(Player player) : base()
    {
        player.Add(new Coroutine(WakeUpRoutine(player))
        {
            UseRawDeltaTime = true
        });
    }

    public IEnumerator WakeUpRoutine(Player player)
    {
        Level level = player.SceneAs<Level>();
        player.StateMachine.state = Player.StDummy;
        if(EffectComponent.Get(player) is { } ec && ec.Effect is not null)
        {
            //wait a frame because bullshit :middle_finger: fuck youuuu "look at my lock modes!"
            yield return null;
            ec.ApplyEffect(null);
            yield return 1.5f;
        }
        const float timeFactor = 0.0005f;

        TimeRateModifier timeRateModifier = new(timeFactor, true);
        player.Add(timeRateModifier);
        Audio.Play("event:/modded/sunset_dream/wakeup");
        level.PauseLock = true;
        yield return level.ZoomTo(player.Center - level.Camera.Position, 40, 1.5f / (1 / timeFactor));
        Tp(timeRateModifier);//level.DoScreenWipe(wipeIn: false, new Action(Tp));
        level.PauseLock = false;

        yield return null;
    }

    public void Tp(TimeRateModifier timeRateModifier)
    {
        Player player = Scene.Tracker.GetEntity<Player>();
        if (player == null || Scene == null) return;
        timeRateModifier.Multiplier = 1f;
        player.Remove(timeRateModifier);
        Level level = Scene as Level;
        level.Session.Dreaming = false;
        level.OnEndOfFrame += () =>
        {
            string RoomName = "center-" + sunset_dreamModule.SaveData.DreamCount.ToString();
            int SpawnIndex = 0;
            sunset_dreamModule.SaveData.DreamCount++;
            if (level.Session.MapData.Get("center-" + sunset_dreamModule.SaveData.DreamCount.ToString()) == null) sunset_dreamModule.SaveData.DreamCount = 0;

            Vector2 pos, playerDelta;
            Leader leader;

            //what is this?
            //new Vector2(level.LevelOffset.X + level.Bounds.Width - player.X, player.Y - level.LevelOffset.Y);
            Vector2 levelOffset = level.LevelOffset;
            Vector2 vector2 = level.Camera.Position - level.LevelOffset;
            pos = player.Position;

            leader = player.Get<Leader>();
            foreach (Follower item in leader.Followers.Where(f => f.Entity != null))
            {
                item.Entity.AddTag(Tags.Global);
                level.Session.DoNotLoad.Add(item.ParentEntityID);
            }

            Holdable hold = player.Holding;

            player.Drop();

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
            level.LoadLevel(Player.IntroTypes.Transition);


            player.Position = level.Session.RespawnPoint.Value;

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

            foreach (Follower item2 in leader.Followers.Where(f => f.Entity != null))
            {
                item2.Entity.Position += playerDelta;
                item2.Entity.RemoveTag(Tags.Global);
                level.Session.DoNotLoad.Remove(item2.ParentEntityID);
            }
            for (int i = 0; i < leader.PastPoints.Count; i++)
            {
                leader.PastPoints[i] += playerDelta;
            }
            leader.TransferFollowers();
            level.Session.SetFlag("transition_assist", true);
            player.Speed = Vector2.Zero;
            //level.DoScreenWipe(wipeIn: true);
            level.Zoom = 40;
            level.ZoomFocusPoint = player.Center - level.Camera.Position;
            level.Add(new DelayedCameraRequest(player, error));
        };
    }
}
public class sunset_dreamModule : EverestModule
{
    [ModImportName("ExtendedVariantMode")]
    public static class ExtendedVariantInterop
    {
        public static Func<string, object> GetCurrentVariantValue;

        public static Action<string, int, bool> TriggerIntegerVariant;

        public static Action<string, bool, bool> TriggerBooleanVariant;

        public static Action<string, float, bool> TriggerFloatVariant;

        public static Action<string, object, bool> TriggerVariant;

        public static Action<int> SetJumpCount;

        public static Action<int> CapJumpCount;

        public static Func<int> GetJumpCount;
    }

    public static sunset_dreamModule Instance { get; private set; }

    public override Type SettingsType => typeof(sunset_dreamModuleSettings);
    public static sunset_dreamModuleSettings Settings => (sunset_dreamModuleSettings)Instance._Settings;

    public override Type SessionType => typeof(sunset_dreamModuleSession);
    public static sunset_dreamModuleSession Session => (sunset_dreamModuleSession)Instance._Session;

    public override Type SaveDataType => typeof(sunset_dreamModuleSaveData);
    public static sunset_dreamModuleSaveData SaveData => (sunset_dreamModuleSaveData)Instance._SaveData;

    public sunset_dreamModule()
    {
        Instance = this;
#if DEBUG
        // debug builds use verbose logging
        Logger.SetLogLevel(nameof(sunset_dreamModule), LogLevel.Verbose);
#else
        // release builds use info logging to reduce spam in log files
        Logger.SetLogLevel(nameof(sunset_dreamModule), LogLevel.Info);
#endif
    }

    public static ILHook hook_orig_Pause;

    public override void LoadContent(bool firstLoad)
    {
        EffectComponent.LoadContent();
    }

    public override void Load()
    {
#if DEBUG 
        Everest.Events.Player.OnSpawn += Player_OnSpawn;
#endif
        hook_orig_Pause = new ILHook(typeof(Level).GetMethod("orig_Pause", BindingFlags.Public | BindingFlags.Instance), modOrigPause);
        On.Celeste.Level.Pause += Level_Pause;

        EffectComponent.Load();
        IPlayerEffect.Load();
        EffectStorage.Load();
        Ethereal.Load();

        typeof(ExtendedVariantInterop).ModInterop();
    }

    private void Player_OnSpawn(Player obj)
    {
        EffectComponent.GetEffect();
    }

    private void Level_Pause(On.Celeste.Level.orig_Pause orig, Level self, int startIndex, bool minimal, bool quickReset)
    {
        orig(self, startIndex, minimal, quickReset);
        if(self.Entities.ToAdd.FirstOrDefault(e => e is TextMenu) is TextMenu textMenu && _tempButton is { } b)
        {
            b.Pressed(() =>
            {
                textMenu.RemoveSelf();
                self.PauseMainMenuOpen = false;
                DreamMenu(textMenu.IndexOf(b), self);
            });
        }
    }

    public static void modOrigPause(ILContext il)
    {
        ILCursor cursor = new(il);

        if (cursor.TryGotoNextBestFit(MoveType.After, (instr) => instr.MatchStloc(1)))
        {
            cursor.EmitLdarg0();
            cursor.EmitDelegate(ReturnButtonReplacement);
            //Console.WriteLine(il);
        }
    }

    private static TextMenu.Button _tempButton;
    public static TextMenu.Item ReturnButtonReplacement(TextMenu.Item orig, Level level)
    {
        if (level.Session.GetFlag("sunset_dream_wakeup_menu") && level.Session.Dreaming)
        {
            _tempButton = new TextMenu.Button(Dialog.Clean("sunsetquasar_dreammap_menu"));
            return (TextMenu.Item)_tempButton;
        }
        return orig;
    }

    public static void DreamMenu(int returnIndex, Level level)
    {
        level.Paused = true;
        TextMenu menu = [];
        menu.Add(new TextMenu.Header(Dialog.Clean("sunsetquasar_dreammap_menu_title")));
        menu.Add(new TextMenu.Button(Dialog.Clean("sunsetquasar_dreammap_menu_wakeup")).Pressed(() =>
        {
            level.Unpause();
            Player player = level.Tracker.GetEntity<Player>();
            if (player == null) return;
            level.Add(new StupidBullshitEntity(player));
        }));

        menu.Add(new TextMenu.SubHeader(Dialog.Clean("sunsetquasar_dreammap_menu_sub_effects"), topPadding: true));

        foreach(KeyValuePair<string, Type> kvp in IPlayerEffect._effectGenerators)
        {
            Player player = level.Tracker.GetEntity<Player>();
            EffectComponent ec = EffectComponent.Get(player);
            string name = kvp.Key;
            string buttonName = Dialog.Clean($"sunsetquasar_dreammap_menu_effects_{name}");
            Color buttonColor = Color.White;
            if((ec.Effect?.Name ?? "") == name)
            {
                buttonName += " " + Dialog.Clean("sunsetquasar_dreammap_menu_remove");
                buttonColor = Color.Goldenrod;
            }
            menu.Add(new TextMenuExt.ButtonExt(buttonName) { TextColor = buttonColor }.Pressed(() =>
            {
                level.Unpause();
                
                if (player == null) return;
                if (ec is not null)
                {
                    if (ec.Effect?.Name == name)
                    {
                        ec.ApplyEffect(null);
                    }
                    else
                    {
                        ec.ApplyEffect(name);
                    }
                }
            }));
        }

        menu.OnESC = (menu.OnCancel = [MethodImpl(MethodImplOptions.NoInlining)] () =>
        {
            Audio.Play("event:/ui/main/button_back");
            level.Pause(returnIndex, false);
            menu.Close();
        });
        menu.OnPause = [MethodImpl(MethodImplOptions.NoInlining)] () =>
        {
            Audio.Play("event:/ui/main/button_back");
            level.Paused = false;
            level.unpauseTimer = 0.15f;
            menu.Close();
        };

        level.Add(menu);
    }

    public override void Unload()
    {
#if DEBUG
        Everest.Events.Player.OnSpawn -= Player_OnSpawn;
#endif
        hook_orig_Pause?.Dispose();
        On.Celeste.Level.Pause -= Level_Pause;

        EffectComponent.Unload();
        IPlayerEffect.Unload();
        EffectStorage.Unload();
        Ethereal.Unload();
    }
}