extends SceneTree

func _initialize():
	review.call_deferred()

func review():
	var legacy := "--legacy" in OS.get_cmdline_user_args()
	var beta := "res://Scenes/Battlefields/MobaBeta/MobaBetaBattlefield.tscn"
	change_scene_to_file(beta if legacy else "res://Scenes/CliffsideArenaHollowCourt.tscn")
	await scene_changed
	for i in 5: await process_frame
	var folder := "res://artifacts/equipment/legacy/" if legacy else "res://artifacts/equipment/"
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(folder))
	current_scene.set_process(false)
	var viewport := current_scene.find_child("TacticalWorld",true,false) as Viewport
	if not viewport: viewport = root
	var original := viewport.get_camera_3d()
	print("CAM ",original.global_transform,original.size,original.fov)
	var camera := Camera3D.new()
	viewport.add_child(camera)
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 2.9
	camera.near = 3.85
	var checks := 0
	var units := current_scene.get_node("CharacterFixtures")
	if not legacy and "--weaver" in OS.get_cmdline_user_args():
		# Borrow the authored fixture for preview only. No domain or deployment changes.
		var staging = load(beta).instantiate()
		var weaver = staging.get_node("CharacterFixtures/time_weaver")
		weaver.get_parent().remove_child(weaver)
		staging.free()
		units.add_child(weaver)
		weaver.global_transform = units.get_node("gentle_guardian").global_transform
		weaver.SyncEquipment(4)
		await process_frame
	for unit in units.get_children():
		if "--weaver" in OS.get_cmdline_user_args() and unit.name not in ["time_weaver","hooded_assassin"]: continue
		if "--weaver" in OS.get_cmdline_user_args() and unit.name=="hooded_assassin": units.get_node("time_weaver").hide()
		if not unit.has_node("Facing/Model"): continue
		unit.show()
		var model = unit.get_node("Facing/Model")
		var sk = model.find_children("*","Skeleton3D",true,false)[0]
		var player = model.find_children("*","AnimationPlayer",true,false)[0]
		var sockets = sk.find_children("*","BoneAttachment3D",true,false)
		var expected = 2 if unit.DefinitionId in ["hooded_assassin","gravebound_colossus"] else 1
		if sockets.size() != expected:
			push_error("Unexpected equipment on "+str(unit.name))
			quit(1)
			return
		if DisplayServer.get_name()=="headless":
			for clip in player.get_animation_list():
				player.play(clip,0)
				for fraction in [0.0,0.35,0.75]:
					player.seek(player.get_animation(clip).length*fraction,true)
					player.pause()
					await process_frame
					await process_frame
					for socket in sockets:
						var bone = sk.find_bone(socket.bone_name)
						var hand = sk.global_transform*sk.get_bone_global_pose(bone)
						var prop = socket.get_child(0)
						if not socket.global_transform.is_equal_approx(hand) or prop.global_position.distance_to(hand.origin)>0.27 or not prop.find_children("*","CollisionObject3D",true,false).is_empty():
							push_error(str(unit.name)+" invalid attachment "+str(socket.name)+" "+clip)
							quit(1)
							return
						checks += 1
			continue
		player.play("Idle",0)
		player.seek(0,true)
		player.pause()
		print(unit.name," ",sk.find_children("*","BoneAttachment3D",true,false).size()," ",model.visible)
		if unit.name.begins_with("red_") or unit.name.begins_with("blue_"): continue
		for side in ["Right","Left"]:
			var bone = sk.find_bone("mixamorig_"+side+"Hand")
			if bone < 0: bone = sk.find_bone(side+"Hand")
			var t = model.global_transform.affine_inverse()*sk.global_transform*sk.get_bone_global_pose(bone)
			print(side," ",t)
		camera.make_current()
		camera.size = 3.25 if unit.name=="gravebound_colossus" else 2.65
		var center = unit.global_position + Vector3.UP*1.03
		var front = model.global_basis.z.normalized()
		for view in ["front","side","rear","attack","attack_side","walk","hit","death","game"]:
			for other in units.get_children():
				if other is Node3D: other.visible = other == unit or (view == "game" and not (unit.name=="time_weaver" and other.name=="gentle_guardian"))
			camera.near = 2.2 if view.begins_with("attack") else 3.55
			if view in ["walk","hit","death"]:
				var clip = {"walk":"Walk","hit":"HitReaction","death":"Death"}[view]
				player.play(clip,0)
				player.seek(player.get_animation(clip).length * (0.86 if view=="death" else 0.32),true)
				player.pause()
			if view.begins_with("attack"):
				var attack = "Attack_Basic" if player.has_animation("Attack_Basic") else "Attack"
				player.play(attack,0)
				player.seek(0.78 if attack=="Attack_Basic" else player.get_animation("Attack").length*19/54,true)
				player.pause()
			if view=="game":
				player.play("Idle",0)
				player.seek(0,true)
				player.pause()
				original.make_current()
				original.global_position = center + original.global_basis.z * (original.global_position.y-center.y)/original.global_basis.z.y
			else:
				var dir = front if view in ["front","attack","walk","hit","death"] else -front if view=="rear" else model.global_basis.x.normalized()
				var focus = center
				if view=="attack_side":
					focus += front*0.36
					dir = (dir+front*.42).normalized() if unit.name!="hooded_assassin" else (-dir+front*.12).normalized()
				camera.global_position = focus+dir*5+Vector3.UP*0.55
				camera.look_at(focus)
			for frame in 2: await process_frame
			await RenderingServer.frame_post_draw
			viewport.get_texture().get_image().save_png(folder+str(unit.name)+"_"+view+".png")
	print("Equipment pose checks: ", checks)
	quit()

