extends SceneTree
## Run with --script res://Scripts/World/ReviewBattlefield.gd -- --review-output=<directory>.

const BATTLEFIELD = "res://Scenes/CliffsideArenaHollowCourt.tscn"
const VIEWS = {
	"forest": [Vector3(16, 0, 5), 22.0, 0.0],
	"crater": [Vector3(16, 0, 17), 13.0, 0.25],
	"meadow": [Vector3(16, 0, 25), 22.0, 0.0],
	"blue_spawn": [Vector3(-0.25, 0, 16), 16.0, -0.35],
	"red_spawn": [Vector3(32.25, 0, 16), 16.0, 0.35],
	"blue_forward": [Vector3(8, 0, 16), 15.0, 0.25],
	"red_forward": [Vector3(24, 0, 16), 15.0, -0.25],
	"maximum_zoom": [Vector3(16, 0, 16), 67.5, 2.55],
}

func _initialize() -> void:
	review.call_deferred()

func review() -> void:
	var output := "res://artifacts/world-pass/review"
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--review-output="):
			output = arg.get_slice("=", 1)
	output = ProjectSettings.globalize_path(output)
	DirAccess.make_dir_recursive_absolute(output)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	if "--review-native" in OS.get_cmdline_user_args():
		root.content_scale_size = root.size
	var result := change_scene_to_file(BATTLEFIELD)
	if result != OK:
		quit(result)
		return
	await scene_changed
	var exterior := current_scene.get_node_or_null("ProceduralWorld/BakedLandscape")
	if exterior:
		var batches := exterior.find_children("*", "MultiMeshInstance3D", true, false)
		var examples := batches.filter(func(batch: MultiMeshInstance3D) -> bool: return batch.name.begins_with("Woodland"))
		print("Exterior: ", exterior.get_child_count(), " chunks, ", batches.size(), " instance batches")
		if not examples.is_empty():
			var sample: MultiMesh = examples[0].multimesh
			print("Forest instance sample: ", sample.instance_count, ", ", sample.get_instance_transform(0))
		if "--review-terrain" in OS.get_cmdline_user_args():
			for prefix in ["GroundTufts", "Understory", "Wildflowers"]:
				var count := 0
				for batch: MultiMeshInstance3D in batches:
					if batch.name.begins_with(prefix):
						count += batch.multimesh.instance_count
				print(prefix, ": ", count)
	if "--review-surface-heights" in OS.get_cmdline_user_args():
		review_surface_heights()
		quit()
		return
	var viewport := current_scene.find_child("TacticalWorld", true, false) as SubViewport
	if not viewport or not viewport.get_camera_3d():
		push_error("Tactical viewport was not initialized")
		quit(1)
		return
	var camera := viewport.get_camera_3d()
	RenderingServer.viewport_set_measure_render_time(viewport.get_viewport_rid(), true)
	await frames(90)
	var start := Time.get_ticks_usec()
	var previous := start
	var durations: Array[float] = []
	var cpu := 0.0
	var gpu := 0.0
	for frame in 120:
		await process_frame
		var now := Time.get_ticks_usec()
		durations.append((now - previous) * 0.001)
		previous = now
		cpu += RenderingServer.viewport_get_measured_render_time_cpu(viewport.get_viewport_rid())
		gpu += RenderingServer.viewport_get_measured_render_time_gpu(viewport.get_viewport_rid())
	var frame_ms := (previous - start) / 120000.0
	durations.sort()
	print("WORLD REVIEW %s %s (%s tactical), %.2f ms/frame mean, %.2f ms p95, %.2f ms viewport CPU, %.2f ms viewport GPU" % [
		RenderingServer.get_video_adapter_name(), root.size, viewport.size, frame_ms, durations[113], cpu / 120.0, gpu / 120.0])
	for pass_name in ["visible", "shadow"]:
		var pass_id := Viewport.RENDER_INFO_TYPE_VISIBLE if pass_name == "visible" else Viewport.RENDER_INFO_TYPE_SHADOW
		print("%s: %s draws, %s primitives" % [pass_name,
			viewport.get_render_info(pass_id, Viewport.RENDER_INFO_DRAW_CALLS_IN_FRAME),
			viewport.get_render_info(pass_id, Viewport.RENDER_INFO_PRIMITIVES_IN_FRAME)])
	await capture(output, "overview")
	if not "--review-overview-only" in OS.get_cmdline_user_args():
		# Hold the gameplay camera controller while using the real scene and tactical viewport.
		current_scene.set_process(false)
		for label in VIEWS:
			var view: Array = VIEWS[label]
			await capture_view(camera, output, label, view[0], view[1], view[2])
		if "--review-valley" in OS.get_cmdline_user_args():
			for i in 24:
				await capture_view(camera, output, "orbit_%02d" % i, Vector3(16,0,27), 42, TAU*i/24)
			var data: Object = current_scene.get_node("LowerMeadow/MeadowTerrain").call("get_data")
			var world := current_scene.get_node("ProceduralWorld")
			world.call("prepare_generation")
			var samples := FileAccess.open(output.path_join("bank.csv"),FileAccess.WRITE)
			for x in range(-32,161):
				for z in range(79,141):
					var p := Vector3(x*0.25,0,z*0.25)
					var h: float = world.call("ground_at",Vector2(p.x,p.z),Vector2(16,16))
					samples.store_csv_line([str(p.x),str(p.z),str(data.call("get_surface_height",p)),str(h)])
			samples.close()
			camera.projection = Camera3D.PROJECTION_PERSPECTIVE
			camera.keep_aspect = Camera3D.KEEP_HEIGHT
			camera.fov = 45
			for side in [-1,1]:
				var target := Vector3(16 + side*23,0.8,16.625)
				camera.global_position = target + Vector3(6*side,6,7)
				camera.look_at(target)
				await frames(8)
				await capture(output,"west_bridge" if side < 0 else "east_bridge")
			camera.global_position = Vector3(3,9,44)
			camera.look_at(Vector3(16,0,26))
			await frames(8)
			await capture(output,"south")
			for shot in [[Vector3(22,12,62),Vector3(18,2,39)], [Vector3(-3,7,39),Vector3(-14,3,30)], [Vector3(31,9,17),Vector3(47,3,5)]]:
				camera.global_position = shot[0]
				camera.look_at(shot[1])
				await frames(8)
				await capture(output,"ruins_%d" % shot[1].x)
			for unit in current_scene.get_node("CharacterFixtures").get_children():
				if not unit is Node3D or not unit.visible:
					continue
				var old: Transform3D = unit.global_transform
				unit.global_position = Vector3(16,0,24)
				var aim := Vector3(16,1.15,24)
				camera.global_position = aim + Vector3(3.15 if old.origin.x < 16 else -3.15,0.65,1.8)
				camera.look_at(aim)
				await frames(8)
				await capture(output,"portrait_" + str(unit.name))
				unit.global_transform = old
		for unit in current_scene.get_node("CharacterFixtures").get_children():
			if unit is Node3D and unit.visible and not str(unit.name).begins_with("red_") and not str(unit.name).begins_with("blue_"):
				var focus: Vector3 = unit.global_position + Vector3.UP * 1.15
				camera.projection = Camera3D.PROJECTION_PERSPECTIVE
				camera.keep_aspect = Camera3D.KEEP_HEIGHT
				camera.fov = 42.0
				camera.global_position = focus + Vector3(2.6 if focus.x < 16 else -2.6, 1.3, 2.5)
				camera.look_at(focus)
				await frames(10)
				await capture(output, str(unit.name))
		camera.projection = Camera3D.PROJECTION_PERSPECTIVE
		camera.keep_aspect = Camera3D.KEEP_HEIGHT
		camera.fov = 43.0
		camera.global_position = Vector3(19.8, 3.2, 21.4)
		camera.look_at(Vector3(16, 0.9, 17.14))
		await frames(10)
		await capture(output, "crystal_detail")
		if "--review-states" in OS.get_cmdline_user_args():
			# Exercise only the presentation in this isolated photo run.
			var effects := current_scene.get_node("WorldEffects")
			for state in [1, 2, 3, 0]:
				effects.call("set_center_control", state if state < 3 else 0, state == 3)
				await frames(6)
				var materials: Array = effects.get("center_surfaces")
				if materials.is_empty() or materials[0].get_shader_parameter("disputed") != (state == 3):
					push_error("Impact material is missing or showing the wrong capture state")
					quit(1)
					return
				await capture(output, ["neutral","blue","red","contested"][state] + "_center")
		camera.fov = 46.0
		camera.global_position = Vector3(39, 12, 54)
		camera.look_at(Vector3(14, 1.8, 10))
		await frames(10)
		await capture(output, "sky_review")
		camera.global_position = Vector3(9, 9, 26)
		camera.look_at(Vector3(-6, 1.1, 13))
		await frames(10)
		await capture(output, "west_ridge")
		if "--audit-materials" in OS.get_cmdline_user_args():
			var counts := {}
			for node in current_scene.find_children("*","MeshInstance3D",true,false):
				if not node.mesh or not node.is_visible_in_tree():
					continue
				for i in node.mesh.get_surface_count():
					var mat: Material = node.get_active_material(i)
					var id := "empty"
					if mat is ShaderMaterial:
						id = mat.shader.resource_path if mat.shader else "missing"
					elif mat is StandardMaterial3D:
						id = str(mat.resource_name," ",mat.albedo_texture.resource_path.get_file() if mat.albedo_texture else "solid"," ",mat.transparency," ",mat.shading_mode)
					if "CharacterFixtures" in str(node.get_path()) and "/Facing/" in str(node.get_path()):
						print("UNIT ",node.get_path()," ",id)
					counts[id] = counts.get(id, 0) + 1
			for id in counts:
				print("MATERIAL ",counts[id]," ",id)
		if "--review-terrain" in OS.get_cmdline_user_args():
			camera.fov = 48.0
			camera.global_position = Vector3(22, 3.4, 34.5)
			camera.look_at(Vector3(17, -0.25, 27.5))
			await frames(10)
			await capture(output, "meadow_verge")
			camera.global_position = Vector3(4.5, 3.2, 9.0)
			camera.look_at(Vector3(0.5, 0.25, 2.5))
			await frames(10)
			await capture(output, "woodland_verge")
	quit()

func capture_view(camera: Camera3D, output: String, label: String, focus: Vector3, size: float, yaw: float) -> void:
	camera.size = size
	camera.global_position = focus + Vector3(0, 24, 32).rotated(Vector3.UP, yaw)
	camera.look_at(focus)
	await frames(10)
	await capture(output, label)

func capture(output: String, label: String) -> void:
	await RenderingServer.frame_post_draw
	var source := current_scene.find_child("TacticalWorld", true, false) as Viewport if "--review-valley" in OS.get_cmdline_user_args() and label != "overview" else root
	var error := source.get_texture().get_image().save_png(output.path_join(label + ".png"))
	if error != OK:
		push_error("Could not capture " + label)

func frames(count: int) -> void:
	for frame in count:
		await process_frame

func review_surface_heights() -> void:
	var paths := ["UpperForestLane/ForestTerrain", "LowerMeadow/MeadowTerrain"]
	var rows := [-8.0, -3.0, 3.5, 6.0, 9.0, 14.0, 22.0, 26.0, 28.0, 29.0, 30.0, 33.0]
	for path in paths:
		var terrain: Node3D = current_scene.get_node(path)
		var data: Object = terrain.call("get_data")
		print(path)
		for z: float in rows:
			var heights := []
			for x: float in [-6.0, -3.0, -2.5, -1.0, 6.0, 16.0, 26.0, 34.0, 35.0, 38.0, 42.0]:
				var h: float = data.call("get_height", Vector3(x, 0, z))
				heights.append(snappedf(h, 0.001) if is_finite(h) else "—")
			print(z, ": ", heights)
