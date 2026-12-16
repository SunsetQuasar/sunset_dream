using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Celeste.Mod.sunset_dream.Entities;

[Tracked(false)]
public class CreditsDialogCutscene : CutsceneEntity
{
    private Player player;

    private string dialogID;

    public CreditsDialogCutscene(string dialogID, Player player)
    {
        this.dialogID = dialogID;
        this.player = player;
    }

    public override void OnBegin(Level level)
    {
        Add(new Coroutine(Cutscene(level)));
    }

    private IEnumerator Cutscene(Level level)
    {
        player.StateMachine.State = 11;
        player.StateMachine.Locked = true;
        player.ForceCameraUpdate = true;
        yield return Textbox.Say(dialogID);
        EndCutscene(level);
    }

    public override void OnEnd(Level level)
    {
        level.Session.SetFlag("npc_dont_move_thx", false);

        foreach (CreditsDialog credits in level.Tracker.GetEntities<CreditsDialog>())
        {
            credits.Triggered = false;
        }

        player.StateMachine.Locked = false;
        player.StateMachine.State = 0;
        player.ForceCameraUpdate = false;
        if (WasSkipped)
        {
            level.Camera.Position = player.CameraTarget;
        }
    }
}


[Tracked(false)]
[CustomEntity("sunset_dream/CreditsDialog")]
public class CreditsDialog : Entity
{
    private string dialogEntry;

    public bool Triggered;

    private bool ignoreIntroState;

    private int deathCount;

    public CreditsDialog(EntityData data, Vector2 offset)
        : base(data.Position + offset)
    {
        dialogEntry = data.Attr("dialogId");
        ignoreIntroState = data.Bool("ignoreIntroState");
        deathCount = data.Int("deathCount", -1);
        Triggered = false;
    }

    public override void Update()
    {
        base.Update();
        if ((Scene as Level).Session.GetFlag("npc_dont_move_thx") && Scene.Tracker.GetEntity<Player>() is Player player)
        {
            TriggerCutscene(player);
        }
    }

    private void TriggerCutscene(Player player)
    {
        if (Scene is Level level && !Triggered && (deathCount < 0 || level.Session.DeathsInCurrentLevel == deathCount) && (!ignoreIntroState || !player.IsIntroState))
        {
            Triggered = true;
            Scene.Add(new CreditsDialogCutscene(dialogEntry, player));
        }
    }
}
