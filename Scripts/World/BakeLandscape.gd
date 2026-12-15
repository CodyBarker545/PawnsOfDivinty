extends SceneTree
## Run via the editor tool buttons, or with --script and a real rendering driver.

func _initialize() -> void:
	bake.call_deferred()

func bake() -> void:
	if DisplayServer.get_name() == "headless":
		push_error("Bake with a rendering driver so Godot can serialize MultiMesh transforms.")
		quit(ERR_UNAVAILABLE)
		return
	var meadow := preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/LowerMeadow/LowerMeadow.tscn").instantiate()
	var terrain := meadow.get_node("MeadowTerrain")
	terrain.set("collision_mode", 0)
	root.add_child(meadow)
	var camera := Camera3D.new()
	root.add_child(camera)
	terrain.call("set_camera", camera)
	await process_frame
	var tool := preload("res://Scripts/World/OuterKingdom.gd").new()
	tool.meadow_data = terrain.call("get_data")
	var error := tool.generate()
	if error == OK and "--verify-determinism" in OS.get_cmdline_user_args():
		var first := fingerprint(tool.BAKE_PATH)
		error = tool.generate()
		if error == OK and (first.is_empty() or first != fingerprint(tool.BAKE_PATH)):
			push_error("Identical landscape settings produced different bakes.")
			error = ERR_INVALID_DATA
		if error == OK:
			print("Deterministic landscape bake verified: ", first)
	tool.free()
	meadow.queue_free()
	camera.queue_free()
	quit(error)

func fingerprint(path: String) -> String:
	# PackedScene serialization assigns internal resource identifiers. Compare the
	# persisted geometry and MultiMesh buffers without those identifiers.
	var packed := ResourceLoader.load(path, "PackedScene", ResourceLoader.CACHE_MODE_IGNORE) as PackedScene
	if not packed:
		return ""
	var world := packed.instantiate()
	var digest := HashingContext.new()
	digest.start(HashingContext.HASH_SHA256)
	for chunk: Node3D in world.get_children():
		digest.update(var_to_bytes([chunk.name, chunk.position]))
		var landform: ArrayMesh = chunk.get_node("Landform").mesh
		digest.update(var_to_bytes(landform.surface_get_arrays(0)))
		for batch: MultiMeshInstance3D in chunk.get_node("Scenery").get_children():
			digest.update(var_to_bytes([batch.name, batch.multimesh.buffer]))
	world.free()
	return digest.finish().hex_encode()
