using Godot;
using PawnsOfDivinity.Gameplay.Levels;

/// <summary>Read-only inspection card for the unit under the cursor. It never blocks input or picking.</summary>
public partial class MobaTacticalHud
{
    private PanelContainer? _hoverCard;
    private Label _hoverName=null!,_hoverTeam=null!,_hoverHealth=null!,_hoverStats=null!,_hoverEffects=null!;
    private ProgressBar _hoverBar=null!;
    public bool HoverCardVisible=>_hoverCard?.Visible==true;
    public string HoverCardName=>_hoverCard is null?"":_hoverName.Text;

    private void BuildHoverCard()
    {
        _hoverCard=new PanelContainer {Name="HoverCard",Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore,CustomMinimumSize=new(260,0)};
        _hoverCard.AddThemeStyleboxOverride("panel",new StyleBoxFlat {BgColor=new(.05f,.06f,.09f,.92f),BorderColor=new(.79f,.68f,.45f,.9f),
            BorderWidthLeft=1,BorderWidthRight=1,BorderWidthTop=1,BorderWidthBottom=1,
            CornerRadiusTopLeft=5,CornerRadiusTopRight=5,CornerRadiusBottomLeft=5,CornerRadiusBottomRight=5,
            ContentMarginLeft=10,ContentMarginRight=10,ContentMarginTop=7,ContentMarginBottom=7});
        Root.AddChild(_hoverCard);
        var body=new VBoxContainer {MouseFilter=Control.MouseFilterEnum.Ignore};body.AddThemeConstantOverride("separation",2);_hoverCard.AddChild(body);
        _hoverName=Text(body,"",17);
        _hoverTeam=Text(body,"",MobaHudStyle.Caption);
        _hoverBar=new ProgressBar {MaxValue=1,Step=0,ShowPercentage=false,CustomMinimumSize=new(0,8),MouseFilter=Control.MouseFilterEnum.Ignore};body.AddChild(_hoverBar);
        _hoverHealth=Text(body,"",MobaHudStyle.Caption);
        _hoverStats=Text(body,"",MobaHudStyle.Caption);
        _hoverEffects=Text(body,"",MobaHudStyle.Caption);_hoverEffects.AutowrapMode=TextServer.AutowrapMode.WordSmart;_hoverEffects.CustomMinimumSize=new(240,0);
        _hoverEffects.Modulate=new(.8f,.8f,.85f);
    }

    /// <summary>Shows <paramref name="unit"/> beside <paramref name="cursor"/>, or hides the card when null.</summary>
    public void ShowHoverCard(MobaHudPresentation? unit,int? teamId,Vector2 cursor)
    {
        if(_hoverCard is null)BuildHoverCard();
        var card=_hoverCard!;
        card.Visible=unit is not null&&BattlefieldRect.HasPoint(cursor);
        if(!card.Visible)return;
        _hoverName.Text=unit!.Name;_hoverName.Modulate=TeamColor(teamId);
        _hoverTeam.Text=unit.Team+" · "+unit.Readiness;
        _hoverBar.Value=unit.HealthFraction;_hoverHealth.Text=unit.Health;
        _hoverStats.Text=unit.Stats;_hoverEffects.Text=unit.Effects;
        card.ResetSize();
        var board=BattlefieldRect;var size=card.Size;
        bool flip=cursor.X+18+size.X>board.End.X-4;
        card.Position=new(
            Mathf.Clamp(flip?cursor.X-18-size.X:cursor.X+18,board.Position.X+4,board.End.X-size.X-4),
            Mathf.Clamp(cursor.Y+18,board.Position.Y+4,board.End.Y-size.Y-4));
    }
}
