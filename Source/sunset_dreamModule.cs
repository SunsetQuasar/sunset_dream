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

    [ModImportName("KelperAPI")]
    public static class KelperInterop
    {
        public delegate Component CreateNailColliderDelegateDelegate(Delegate action, params object[] parameters);
        public static CreateNailColliderDelegateDelegate CreateNailColliderDelegate;
        public static Action ConsumeNailSwing;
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
        Logger.SetLogLevel(nameof(sunset_dream), LogLevel.Verbose);
#else
        // release builds use info logging to reduce spam in log files
        Logger.SetLogLevel(nameof(sunset_dream), LogLevel.Info);
#endif
    }

    public static ILHook hook_orig_Pause;

    public override void LoadContent(bool firstLoad)
    {
        LifecycleMethods.OnLoadContent(firstLoad);
    }

#if DEBUG
    [Command("sunset_dream_reload_shaders", "reload sunset_dream shaders")]
    public static void ReloadShaders()
    {
        EffectComponent.effectShader?.Dispose();
        EffectComponent.effectShader = null;

        SnapshotManager.snapshotShader?.Dispose();
        SnapshotManager.snapshotShader = null;

        LifecycleMethods.OnLoadContent(false);
    }
#endif

    public override void Load()
    {
#if DEBUG 
        Everest.Events.Player.OnSpawn += Player_OnSpawn;
#endif

        hook_orig_Pause = new ILHook(typeof(Level).GetMethod("orig_Pause", BindingFlags.Public | BindingFlags.Instance), modOrigPause);
        On.Celeste.Level.Pause += Level_Pause;

        IL.Celeste.Postcard.BeforeRender += Postcard_BeforeRender;

        On.Celeste.Strawberry.Added += Strawberry_Added;

        EffectComponent.Load();
        IPlayerEffect.Load();
        EffectStorage.Load();
        Ethereal.Load();

        LifecycleMethods.OnLoad();

        typeof(ExtendedVariantInterop).ModInterop();
        typeof(KelperInterop).ModInterop();
    }

    //don't spawn another golden if the player is already holding one. abysmal
    private static void Strawberry_Added(On.Celeste.Strawberry.orig_Added orig, Strawberry self, Scene scene)
    {
        orig(self, scene);

        Console.WriteLine((scene as Level).Session.Area.SID);
        if (self.Golden && scene is Level level && level.Session.Area.SID.Equals("sunsetquasar/dreammap/map"))
        {
            scene.OnEndOfFrame += () =>
            {
                if (scene.Tracker.GetEntity<Player>() is Player player && player.Get<Leader>() is Leader leader)
                {
                    foreach(Follower f in leader.Followers)
                    {
                        if (f.Entity is Strawberry s)
                        {
                            if (s == self)
                            {
                                //all good, you're the safe golden
                                return;
                            }
                            else if (s.Golden)
                            {
                                //
                                self.RemoveSelf();
                                break;
                            }
                        }
                    }
                }
            };
        }
    }

    private static void Postcard_BeforeRender(ILContext il)
    {
        ILCursor cursor = new(il);

        if (cursor.TryGotoNext(MoveType.After, instr => instr.MatchCallOrCallvirt<Color>("get_Black")))
        {
            cursor.EmitLdarg0();
            cursor.EmitDelegate(ModPostcardNameColor);
        }
    }

    public static Color ModPostcardNameColor(Color orig, Postcard self)
    {
        if (self.postcard.AtlasPath.Equals("sunsetquasar/dreammap/postcard"))
        {
            return Color.Pink;
        } 
        else
        {
            return orig;
        }
    }

    private static void Player_OnSpawn(Player obj)
    {
        EffectComponent.GetEffect();
    }

    private static void Level_Pause(On.Celeste.Level.orig_Pause orig, Level self, int startIndex, bool minimal, bool quickReset)
    {
        orig(self, startIndex, minimal, quickReset);
        if (self.Entities.ToAdd.FirstOrDefault(e => e is TextMenu) is TextMenu textMenu && _tempButton is { } b)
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
        TextMenu.Item wakeUpButton = null;
        menu.Add(wakeUpButton = new TextMenu.Button(Dialog.Clean("sunsetquasar_dreammap_menu_wakeup")).Pressed(() =>
        {
            menu.RemoveSelf();
            WakeUpConfirm(menu.IndexOf(wakeUpButton), level);
        }));
        (wakeUpButton as TextMenu.Button).ConfirmSfx = "event:/ui/main/message_confirm";

        menu.Add(new TextMenu.SubHeader(Dialog.Clean("sunsetquasar_dreammap_menu_sub_effects"), topPadding: true));

        bool hasAnyEffect = false;
        foreach (var (name, _) in IPlayerEffect._effectGenerators)
        {
            if (!Session.UnlockedEffects.Contains(name)) continue;
            hasAnyEffect = true;
            Player player = level.Tracker.GetEntity<Player>();
            EffectComponent ec = EffectComponent.Get(player);
            string buttonName = Dialog.Clean($"sunsetquasar_dreammap_menu_effects_{name}");
            Color buttonColor = Color.White;
            if ((ec.Effect?.Name ?? "") == name)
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

        if (!hasAnyEffect)
        {
            menu.Add(new TextMenu.Button(Dialog.Clean("sunsetquasar_dreammap_menu_no_effects"))
            {
                Disabled = true
            });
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

    public static void WakeUpConfirm(int returnIndex, Level level)
    {
        TextMenu menu = [];
        menu.Add(new TextMenu.Header(Dialog.Clean("sunsetquasar_dreammap_menu_wakeupconfirm_header")));
        menu.Add(new TextMenu.Button(Dialog.Clean("sunsetquasar_dreammap_menu_wakeupconfirm_confirm")).Pressed(() =>
        {
            level.Unpause();
            Player player = level.Tracker.GetEntity<Player>();
            if (player == null) return;
            Audio.SetMusic(null);
            player.Add(new Coroutine(Teleportation.ZoomTeleport(player, null))
            {
                UseRawDeltaTime = true
            });
        }));

        menu.Add(new TextMenu.Button(Dialog.Clean("sunsetquasar_dreammap_menu_wakeupconfirm_cancel")).Pressed(() =>
        {
            menu.OnCancel();
        }));
        menu.OnCancel = () =>
        {
            Audio.Play("event:/ui/main/button_back");
            menu.RemoveSelf();
            DreamMenu(returnIndex, level);
        };

        menu.OnPause = (menu.OnESC = () =>
        {
            menu.RemoveSelf();
            level.Paused = false;
            level.unpauseTimer = 0.15f;
            Audio.Play("event:/ui/game/unpause");
        });

        level.Add(menu);
    }

    public override void Unload()
    {
#if DEBUG
        Everest.Events.Player.OnSpawn -= Player_OnSpawn;
#endif
        hook_orig_Pause?.Dispose();
        On.Celeste.Level.Pause -= Level_Pause;

        IL.Celeste.Postcard.BeforeRender -= Postcard_BeforeRender;

        On.Celeste.Strawberry.Added -= Strawberry_Added;

        EffectComponent.Unload();
        IPlayerEffect.Unload();
        EffectStorage.Unload();
        Ethereal.Unload();

        LifecycleMethods.OnUnload();
    }
}