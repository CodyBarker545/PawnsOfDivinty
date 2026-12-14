using System;
using System.Linq;
using Godot;
using PawnsOfDivinity.Gameplay.Levels;
using Cell=PawnsOfDivinity.Core.Abilities.GridPosition;

public partial class MobaBetaBattlefield
{
    private MobaMovementPlan? _plannedMove;
    /// <summary>The unit is visibly walking a move the session has not committed yet.</summary>
    private bool StagedWalking => _plannedMove is { } plan&&FindPawn(plan.ActorId)?.Moving==true;

    private StaticTacticalCharacter? FindPawn(string? id) => _fixtures.FirstOrDefault(view =>
        GodotObject.IsInstanceValid(view)&&view.IsInsideTree()&&!view.IsQueuedForDeletion()&&view.CharacterId==id);

    private T FromPlannedCell<T>(Func<T> preview) => Session.PreviewFromPlan(_plannedMove,preview);
    private MobaAttackPreview PreviewPlannedAttack(string id) => FromPlannedCell(()=>Session.PreviewAttack(id));

    private void PlanMove(Cell destination)
    {
        if(Session.SelectedCharacter?.TacticalPosition==destination)
        {
            _plannedMove=null;
            _message.Text="Act from the pawn's current tile.";
        }
        else if(Session.PreviewMovement(destination) is { } plan)
        {
            _plannedMove=plan;
            FindPawn(plan.ActorId)?.PresentStagedMovement(plan.Path,Layout.Board);
            Session.StagedMovementPresenting=StagedWalking;
            _message.Text=$"Moved · {plan.Cost} MOV. Choose an action, or press Backspace to undo the move.";
        }
        else _message.Text="Choose a reachable tile.";
        RefreshMatchHud();
        UpdateMovementOverlay(null);
    }

    private void RefreshPlannedMovement()
    {
        if(_plannedMove is { } stale && (Session.SelectedFixtureId!=stale.ActorId || Session.Round!=stale.Round
            || Session.SelectedCharacter?.TacticalPosition!=stale.Origin || Session.RemainingMovement<=0))
            DropPlannedMove();
    }

    /// <summary>Returns an uncommitted unit to its real tile. Nothing has been spent or captured yet.</summary>
    private void DropPlannedMove()
    {
        if(_plannedMove is not { } plan)return;
        _plannedMove=null;
        Session.StagedMovementPresenting=false;
        FindPawn(plan.ActorId)?.CancelStagedMovement(Layout.Board);
    }

    private void CommitPlanThen(Action action)
    {
        if(Session.IsPresentationBusy||StagedWalking)return;
        if(_plannedMove is not { } plan){action();return;}
        _plannedMove=null;
        var result=Session.CommitMovement(plan);
        // The unit already walked here, so settle the view on the authoritative cell without replaying the route.
        var view=FindPawn(plan.ActorId);
        view?.ReconcileToRuntime(Layout.Board);
        if(Session.PendingVisualMovement is { } move)
            Session.AcknowledgeVisualMovement(move.RequestId,Session.Characters[move.ActorId].TacticalPosition!.Value);
        if(result.Outcome==PawnsOfDivinity.MovementOutcome.Completed&&!Session.IsPresentationBusy&&!Session.RequiresManualRecovery)
        {action();return;}
        _message.Text=$"{result.Outcome}: {result.Reason}";
        RefreshMatchHud();
        UpdateMovementOverlay(null);
    }

    /// <summary>One step back: clear the chosen ability target, leave targeting, undo the move, then deselect.</summary>
    private void GoBack()
    {
        _pendingSelection=null;
        if(Session.IsPresentationBusy||_combatHud.CombatPlaying)return;
        if(_abilityMode&&(_abilityDestination is not null||_abilityTarget is not null))
        {
            _abilityDestination=null;_abilityTarget=null;
            _message.Text="Choice cleared. Pick another highlighted option, or press Backspace again to leave the ability.";
            RefreshMatchHud();
            return;
        }
        if(_attackMode||_transferMode||_abilitiesOpen){BackToPlanning();return;}
        if(_plannedMove is not null){DropPlannedMove();BackToPlanning();_message.Text="Move undone. Choose another tile or action.";return;}
        RunCommand(()=>Session.Select(null));
    }

    private void BackToPlanning()
    {
        _attackMode=false;
        _attackTargetId=null;
        _transferMode=false;
        CancelAbilityUi();
        _message.Text="Choose another destination or action.";
        RefreshMatchHud();
        UpdateMovementOverlay(null);
    }
}
