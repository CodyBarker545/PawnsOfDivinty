using Godot;
using PawnsOfDivinity.Gameplay.Levels;

/// <summary>Displays authoritative control over one courtyard on its four crown stones.</summary>
public partial class CourtOwnership : Node3D
{
    [Export] public string ZoneId { get; set; } = "";
    private MobaBetaBattlefield _battlefield = null!;
    private ShaderMaterial _crystal = null!;
    private int _lastOwner = -1;
    private double _elapsed;

    public override void _Ready()
    {
        _battlefield = GetParent().GetParent<MobaBetaBattlefield>();
        var crystals = FindChildren("Crystal", "MeshInstance3D", true, false);
        var first = (MeshInstance3D)crystals[0];
        _crystal = (ShaderMaterial)first.MaterialOverride.Duplicate();
        foreach (MeshInstance3D crystal in crystals)
            crystal.MaterialOverride = _crystal;
    }

    public override void _Process(double delta)
    {
        _elapsed += delta;
        if (_lastOwner >= 0 && _elapsed < 0.10) return;
        _elapsed = 0;
        if (_battlefield.Session is null) return;
        var control = _battlefield.Session.Control;
        var zone = ZoneId == control.ObjectiveId ? control.Objective : control.Castle(ZoneId);
        int owner = zone.OwnerTeamId ?? 0;
        if (owner == _lastOwner) return;
        _lastOwner = owner;
        var color = owner switch
        {
            1 => new Color("43c9ff"),
            2 => new Color("ff4944"),
            _ => new Color("d7d3ba")
        };
        _crystal.SetShaderParameter("tint", color);
    }
}
