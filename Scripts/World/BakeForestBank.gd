extends SceneTree
## Rebuild after repainting the upper Terrain3D lane or changing the exterior seed.
## godot --headless --path . --script res://Scripts/World/BakeForestBank.gd

const OUTPUT = "res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/ForestBank.res"
const STEP := 0.25
const MARGIN := 16
const OVERLAP := 3
const LAST_ROW := 21.0

func _initialize() -> void:
	bake.call_deferred()

func bake() -> void:
	var lane := preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/UpperForestLane/UpperForestLane.tscn").instantiate()
	var camera := Camera3D.new()
	root.add_child(camera)
	root.add_child(lane)
	lane.get_node("ForestTerrain").set_camera(camera)
	await process_frame
	var terrain = lane.get_node("ForestTerrain").get_data()
	var world := preload("res://Scripts/World/OuterKingdom.gd").new()
	world.prepare_generation()
	var field := world.protected_area
	var start := field.position - Vector2.ONE * MARGIN * STEP
	var width := roundi(field.size.x / STEP) + 2 * MARGIN
	var depth := roundi((LAST_ROW - start.y) / STEP)
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	st.set_material(world.SURFACE)
	var indices := {}
	# Leave the board empty except for a shallow overlap under Terrain3D’s shifting LOD boundary.
	for z in depth:
		for x in width:
			if z >= MARGIN + OVERLAP and x >= MARGIN + OVERLAP and x < width - MARGIN - OVERLAP:
				continue
			for offset in [Vector2i.ZERO, Vector2i.RIGHT, Vector2i.DOWN, Vector2i.RIGHT, Vector2i.ONE, Vector2i.DOWN]:
				var key: Vector2i = Vector2i(x,z) + offset
				if not indices.has(key):
					indices[key] = indices.size()
					add_point(st, terrain, world, field, start + Vector2(key) * STEP)
				st.add_index(indices[key])
	st.generate_normals()
	var result := st.commit()
	print("Forest bank: ",indices.size()," vertices, ",result.surface_get_array_index_len(0)/3," triangles")
	var error := ResourceSaver.save(result, OUTPUT, ResourceSaver.FLAG_COMPRESS)
	world.free()
	lane.queue_free()
	camera.queue_free()
	quit(error)

func add_point(st: SurfaceTool, terrain: Object, world: Node, field: Rect2, p: Vector2) -> void:
	var rim := p.clamp(field.position, field.end)
	var d := p.distance_to(rim)
	var inset := maxf(0.0, minf(minf(p.x-field.position.x, field.end.x-p.x),p.y-field.position.y))
	var sample_at := Vector3(rim.x, 0, minf(rim.y, 13.25))
	var h: float = terrain.get_height(sample_at)
	var paint: Vector3 = terrain.get_texture_id(sample_at)
	var path := (1.0-paint.z if int(paint.x)==1 else 0.0) + (paint.z if int(paint.y)==1 else 0.0)
	var apron := smoothstep(12.75, 13.75, p.y)
	h = lerpf(h, -0.035, apron)
	var gully := 1.0 - smoothstep(0.75, 3.5, absf(p.y - 16.625))
	var wave := sin(p.x*0.94 + p.y*1.2) * 0.22 + sin(p.x*1.78 - p.y*0.77) * 0.14
	var reach := 3.23 + wave*1.55 - gully * 1.15
	var fade := smoothstep(0.0, reach, d)
	var base: float = world.ground_at(p, world.CENTER)
	var y := lerpf(h, base, fade) + (0.12*wave - 0.085)*fade
	y -= 0.009 + 0.025*inset
	# Tuck the ends beneath the existing south bank.
	y = lerpf(y, base - 0.08, smoothstep(19.5, LAST_ROW, p.y))
	var mask: Color = world.surface_masks(p,base)
	st.set_color(mask)
	st.set_uv2(Vector2((1.0-fade)*(1.0-apron),path))
	st.add_vertex(Vector3(p.x,y,p.y))

