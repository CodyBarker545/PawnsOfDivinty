using Godot;
using System;
using PawnsOfDivinity.Core.Characters.Definitions;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>Shared match and gallery presentation. All focus positions passed to Play are world coordinates.</summary>
internal static class AbilityVisuals
{
    internal static (string Name, CharacterAnimationState Clip) Describe(string id) => id switch
    {
        HoodedAssassin.SmokeBombId => ("Smoke Bomb", CharacterAnimationState.Ability_SmokeBomb),
        GentleGuardian.HealingLightId => ("Healing Light", CharacterAnimationState.Ability_Healing),
        Nigel.ProvokingRoarId => ("Provoking Roar", CharacterAnimationState.Ability_Taunt),
        GraveboundColossus.WailingRampartId => ("Spectral Wall", CharacterAnimationState.Ability_SpectralWall),
        BeothukSpiritGuardian.SpiritFrostId => ("Spirit Frost", CharacterAnimationState.Ability_IceField),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    private static StandardMaterial3D Overlay(Color color) => new()
    {
        AlbedoColor=color, Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode=BaseMaterial3D.CullModeEnum.Disabled
    };

    private static MeshInstance3D EffectMesh(Node3D parent, Mesh mesh, Color tint, Vector3 offset)
    {
        var node = new MeshInstance3D { Mesh=mesh, MaterialOverride=Overlay(tint), Position=offset,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(node);
        return node;
    }

    internal static void AddShield(Node3D ward)
    {
        EffectMesh(ward,new SphereMesh {Radius=.68f,Height=1.9f},new(.36f,.83f,1,.14f),Vector3.Up*.88f);
        EffectMesh(ward,new TorusMesh {InnerRadius=.64f,OuterRadius=.67f},new(.98f,.84f,.45f,.83f),Vector3.Up*.87f);
    }

    internal static void AddTile(Node3D group, Vector3 position, bool wall, bool vertical=false)
    {
        var tile=new Node3D {Position=position, Rotation=new(0,vertical?Mathf.Pi/2:0,0)};
        group.AddChild(tile);
        if(wall)
        {
            EffectMesh(tile,new BoxMesh {Size=new(1.24f,.85f,.16f)},new(.13f,.79f,.64f,.38f),Vector3.Up*.43f);
            for(int i=-2;i<=2;i++)
            {
                float h=1.1f-.11f*Math.Abs(i);
                EffectMesh(tile,new CylinderMesh {TopRadius=0,BottomRadius=.14f,Height=h,RadialSegments=5},
                    new(.53f,1,.81f,.65f),new(i*.25f,h/2,0));
            }
        }
        else
        {
            EffectMesh(tile,new BoxMesh {Size=new(1.21f,.026f,1.21f)},new(.21f,.66f,1,.46f),Vector3.Zero);
            for(int i=0;i<3;i++)
                EffectMesh(tile,new BoxMesh {Size=new(.035f,.035f,.91f)},new(.77f,.96f,1,.87f),Vector3.Up*.025f).RotateY(i*Mathf.Pi/3);
        }
        tile.Scale=new(1,.01f,1);
        tile.CreateTween().TweenProperty(tile,"scale:y",1f,.36).SetDelay(.18);
    }

    internal static Node3D Play(Node3D parent, StaticTacticalCharacter caster, string id, Vector3 focus, bool self)
    {
        var animation=Describe(id).Clip;
        var (color,radius)=id switch
        {
            GentleGuardian.HealingLightId=> (new Color(1,.84f,.35f),.72f),
            Nigel.ProvokingRoarId=> (new Color(1,.32f,.08f),3.1f),
            GraveboundColossus.WailingRampartId=> (new Color(.44f,1,.75f),1.35f),
            BeothukSpiritGuardian.SpiritFrostId=> (new Color(.55f,.91f,1),1.4f),
            _=> (new Color(.66f,.52f,.93f),1.15f)
        };
        if(id==HoodedAssassin.SmokeBombId||id==Nigel.ProvokingRoarId||self)
            caster.AnimationController.Request(animation);
        else caster.PresentAttack(focus,animation);
        var burst=new Node3D {Name="CastBurst"};
        parent.AddChild(burst);
        burst.GlobalPosition=focus+Vector3.Up*.1f;

        var delay=caster.AnimationController.AbilityCueTime(animation);
        burst.Visible=false;

        var onset=burst.CreateTween();
        onset.TweenInterval(delay);
        onset.TweenCallback(Callable.From(()=>burst.Visible=true));
        for(int i=0;i<2;i++)
        {
            var pulse=EffectMesh(burst,new TorusMesh {InnerRadius=.93f,OuterRadius=1},color,Vector3.Up*i*.16f);
            pulse.Scale=Vector3.One*.08f;
            var t=pulse.CreateTween().SetParallel();
            t.TweenProperty(pulse,"scale",Vector3.One*radius,.62).SetDelay(delay+i*.14).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
            t.TweenProperty(pulse,"transparency",1f,.36).SetDelay(delay+.27+i*.14);
        }
        for(int i=0;i<16;i++)
        {
            float angle=i*Mathf.Tau/16;
            var mote=EffectMesh(burst,new PrismMesh {Size=new(.075f,.19f,.075f)},color,
                new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle))*(.48f+.08f*(i%3)));
            var t=mote.CreateTween().SetParallel();
            t.TweenProperty(mote,"position:y",1.1f+.25f*(i%4),.72).SetDelay(delay+.04*(i%5));
            t.TweenProperty(mote,"transparency",1f,.42).SetDelay(delay+.4+.04*(i%5));
        }
        var lifetime=burst.CreateTween();
        lifetime.TweenInterval(delay+1.2);
        lifetime.TweenCallback(Callable.From(burst.QueueFree));
        return burst;
    }
}
