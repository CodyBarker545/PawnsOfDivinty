using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PawnsOfDivinity.Gameplay.Levels;

/// <summary>Standalone Godot integration check and rendered pose gallery.</summary>
public partial class CharacterAnimationVerification : Node3D
{
    public override async void _Ready()
    {
        try
        {
            var requested=OS.GetCmdlineUserArgs().Where(a=>a.StartsWith("--verify-model=",StringComparison.Ordinal))
                .Select(a=>a["--verify-model=".Length..]).ToArray();
            var paths=requested.Length>0?requested:new[]{"N64HoodedAssassin","N64GentleGuardian","N64Nigel","N64GraveboundColossus","N64BeothukSpiritGuardian"}
                .Select(name=>CharacterAnimationController.PlaybackPath($"res://Assets/Characters/Generated/{name}.glb")).ToArray();
            var models=new List<(Node3D Model,CharacterAnimationController Controller,Skeleton3D Skeleton,AnimationPlayer Player)>();
            var camera=new Camera3D {Position=new(3.2f,7,14),Projection=Camera3D.ProjectionType.Orthogonal,Size=9,Current=true};
            AddChild(camera);camera.LookAt(new(3.2f,1,-2.3f));
            var environment=new WorldEnvironment {Environment=new Godot.Environment {BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new(.12f,.14f,.18f),AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.2f}};
            AddChild(environment);
            var light=new DirectionalLight3D {RotationDegrees=new(-40,-30,0),LightEnergy=.7f};AddChild(light);
            AddChild(new MeshInstance3D {Position=new(3.2f,-.035f,-2.3f),Mesh=new BoxMesh {Size=new(13,.05f,13)},MaterialOverride=new StandardMaterial3D {AlbedoColor=new(.23f,.26f,.3f)}});
            for(int i=0;i<paths.Length;i++)
            {
                var name=System.IO.Path.GetFileNameWithoutExtension(paths[i]);
                var model=GD.Load<PackedScene>(paths[i]).Instantiate<Node3D>();
                model.Position=new(i%3*3.2f,0,-(i/3)*4.6f);AddChild(model);
                var controller=new CharacterAnimationController();AddChild(controller);
                Require(controller.Initialize(model),$"{name} controller initializes");
                var skeleton=model.FindChildren("*","Skeleton3D",true,false).OfType<Skeleton3D>().Single();
                var player=model.FindChildren("*","AnimationPlayer",true,false).OfType<AnimationPlayer>().Single();
                if (model.HasMeta("cinematic"))
                {
                    Require(player.GetAnimationList().Length == 16, $"{name}: complete library");
                    foreach (var key in player.GetAnimationList())
                    {
                        var clip = player.GetAnimation(key);
                        var root = player.GetNode(player.RootNode);
                        for (int j=0;j<clip.GetTrackCount();j++)
                        {
                            var track = clip.TrackGetPath(j);
                            var node = root.GetNodeOrNull(new NodePath(track.GetConcatenatedNames()));
                            Require(node != null && clip.TrackGetKeyCount(j)>0, $"{name}: {key} binds {track}");
                            if (node is Skeleton3D rig)
                                Require(rig.FindBone(track.GetSubName(0))>=0, $"{name}: {key} bone {track}");
                        }
                    }
                }
                Require(player.GetAnimation("Idle").LoopMode==Animation.LoopModeEnum.Linear &&
                    player.GetAnimation("Walk").LoopMode==Animation.LoopModeEnum.Linear,$"{name}: locomotion loops");
                var cues = new List<string>();
                controller.PresentationCue += cues.Add;
                controller.Request(CharacterAnimationState.Attack_Counter);
                controller.Request(CharacterAnimationState.Attack_FollowUp);
                var duration = controller.ClipLength(CharacterAnimationState.Attack_Counter);
                var impact = controller.ImpactTime(CharacterAnimationState.Attack_Counter);
                Require(impact > 0 && impact < duration, $"{name}: contact inside clip");
                player.Advance(impact+.01);
                controller._Process(0);
                controller._Process(0);
                Require(cues.Count(c => c=="Impact")==1, $"{name}: exactly one impact cue");
                player.Advance(duration);
                Require(controller.State is CharacterAnimationState.Attack or CharacterAnimationState.Attack_Basic,
                    $"{name}: queued follow-up");
                player.Advance(duration+.1);
                Require(controller.State==CharacterAnimationState.Idle, $"{name}: finished exchange");
                controller.PresentationCue -= cues.Add;
                models.Add((model,controller,skeleton,player));
                AddChild(new Label3D {Position=model.Position+new Vector3(0,3,0),Text=name,FontSize=32,PixelSize=.006f,Billboard=BaseMaterial3D.BillboardModeEnum.Enabled});
            }
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
            foreach(var state in new[] { CharacterAnimationState.Idle, CharacterAnimationState.Walk, CharacterAnimationState.Attack, CharacterAnimationState.HitReaction, CharacterAnimationState.Death })
            {
                foreach(var (model,controller,skeleton,player) in models)
                {
                    controller.Reset();
                    if(state==CharacterAnimationState.Walk)controller.SetMoving(true);
                    else if(state!=CharacterAnimationState.Idle)controller.Request(state);
                    var expected=state switch
                    {
                        CharacterAnimationState.Attack when !player.HasAnimation("Attack") => CharacterAnimationState.Attack_Basic,
                        CharacterAnimationState.HitReaction when !player.HasAnimation("HitReaction") => CharacterAnimationState.Hit_Reaction,
                        _ => state
                    };
                    Require(controller.State==expected,$"{model.SceneFilePath}: selects {expected}");
                    var transform=model.Transform;
                    player.Advance(.2);
                    var bone=skeleton.FindBone("mixamorig_LeftArm");
                    if(bone<0)bone=skeleton.FindBone("LeftArm");
                    Require(bone>=0,"Verification requires a mapped upper arm");
                    var before=skeleton.GetBonePoseRotation(bone);
                    player.Advance(.35);
                    Require(before.AngleTo(skeleton.GetBonePoseRotation(bone))>.00001f,$"{state}: skeletal pose advances");
                    Require(model.Transform==transform,$"{state}: model transform preserved");
                    if(state==CharacterAnimationState.Death)player.Advance(1.9);
                    // Freeze the sampled pose while rendering; no direct edits to skeleton or mesh.
                    player.SpeedScale=0;
                }
                if(DisplayServer.GetName()!="headless")
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    GetViewport().GetTexture().GetImage().SavePng($"res://artifacts/animation_{state}.png");
                }
                foreach(var (_,controller,skeleton,player) in models)
                {
                    player.SpeedScale=1;
                    if(state is CharacterAnimationState.Attack or CharacterAnimationState.HitReaction)
                    {player.Advance(5);Require(controller.State==CharacterAnimationState.Idle,$"{state}: returns to Idle");}
                    if(state==CharacterAnimationState.Death)
                    {
                        player.Advance(5);
                        var finalPose=skeleton.GetBoneGlobalPose(0);
                        player.Advance(1);
                        Require(controller.State==CharacterAnimationState.Death && skeleton.GetBoneGlobalPose(0)==finalPose,"Death holds final pose");
                    }
                }
            }
            GD.Print($"CHARACTER ANIMATION VERIFICATION PASS: {paths.Length} models, five states, skeletal motion, action completion, transform isolation.");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    private static void Require(bool condition,string message)
    {if(!condition)throw new InvalidOperationException(message);}
}
