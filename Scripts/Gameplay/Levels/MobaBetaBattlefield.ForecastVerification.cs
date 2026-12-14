using Godot;
using System;
using System.Linq;

public partial class MobaBetaBattlefield
{
    /// <summary>Smoke and screenshot setup: puts two units on the open board and previews the attack. Never confirms it.</summary>
    private void StageForecast(string attackerId,string defenderId,int distance)
    {
        ResetMatch();
        while(Session.CurrentPlayer!=Session.Characters[attackerId].TeamId)
        {Session.Select(Session.Characters.Values.First(c=>Session.CanSelect(c.Id)).Id);Session.EndSelectedActivation();}
        Session.Characters[attackerId].SetTacticalPosition(new(14,10));
        Session.Characters[defenderId].SetTacticalPosition(new(14+distance,10));
        foreach(var id in new[]{attackerId,defenderId})_fixtures.Single(f=>f.CharacterId==id).ReconcileToRuntime(Layout.Board);
        RunCommand(()=>Session.Select(attackerId));ToggleAttackMode();_attackTargetId=defenderId;RefreshMatchHud();
    }

    private void VerifyForecastSmoke()
    {
        void Check(bool ok,string why){if(!ok)throw new InvalidOperationException("Forecast: "+why);}
        foreach(var (attacker,defender,blueAttacks) in new[]
            {("hooded_assassin","red_hooded_assassin",true),("red_hooded_assassin","hooded_assassin",false)})
        {
            StageForecast(attacker,defender,1);
            var panel=_hud.Root.GetNode<Control>("BattleForecast");
            var labels=panel.FindChildren("*","Label",true,false).OfType<Label>().ToArray();
            string own=blueAttacks?"BLUE":"RED",other=blueAttacks?"RED":"BLUE";
            Check(panel.IsVisibleInTree()&&_hud.BattlefieldRect.Encloses(panel.GetGlobalRect()),"panel stays on the battlefield");
            foreach(string expected in new[]{$"ATTACKER · {own} TEAM",$"DEFENDER · {other} TEAM",$"{own} attacks {other}",$"{other} counters {own}"})
                Check(labels.Any(label=>label.Text==expected),"shows "+expected);
        }
        ResetMatch();
    }
}
