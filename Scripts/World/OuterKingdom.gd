@tool
extends Node3D
## The bake is a separate PackedScene. Manual children of this node are independent.

const BAKE_PATH = "res://Assets/Levels/CliffsideArenaHollowCourt/Landscape/HollowCourtLandscape.scn"
const SURFACE = preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/KingdomSurface.tres")
const VEGETATION = preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/UpperForestLane/WoodlandFoliage.gdshader")
const NATURE = "res://Assets/Environment/Vegetation/Quaternius/StylizedNatureMegaKit/glTF/"
const CENTER = Vector2(16, 16)
const CHUNK = 30
const STEP = 2
const CELLS = CHUNK / STEP
const LANDFORM_VERSION = 5
const SCENERY_TONES = {
	"Leaves_Pine": [Color("#11272b"), Color("#41634e"), 0.42],
	"Bark_NormalTree": [Color("#282522"), Color("#6d6756"), 0.24],
	"Rocks": [Color("#26343e"), Color("#6b766f"), 0.0],
	"Grass": [Color("#343b2a"), Color("#92954f"), 1.0],
	"Leaves_TwistedTree": [Color("#2b3427"), Color("#879049"), 0.42],
	"Leaves": [Color("#29382b"), Color("#758662"), 0.62],
	"Flowers": [Color("#8d5835"), Color("#f2c570"), 0.52],
}

@export_group("Landforms")
@export var world_seed: int = 18475
@export var protected_area := Rect2(-2.75, 3.5, 37.5, 25.0)
@export_range(3, 8) var chunk_radius: int = 5
@export_range(0.005, 0.075, 0.001) var terrain_noise_scale: float = 0.023
@export_range(0, 50, 0.5) var mountain_amplitude: float = 20.5
@export_range(0.2, 1, 0.01) var northern_woodland_bias: float = 0.77
@export_group("Decorative scenery")
@export var placement_exclusions: Array[Rect2] = [
	Rect2(-25, 12, 18, 9), Rect2(35, 12, 19, 9), Rect2(1, -5, 30, 8)
]
@export_range(0, 1, 0.01) var forest_density: float = 0.69
@export_range(0, 1, 0.01) var rock_density: float = 0.39
@export_range(0,1,0.01) var cluster_strength: float = 0.78
@export var pine_scene: PackedScene = preload(NATURE + "Pine_2.gltf")
@export var stone_scene: PackedScene = preload(NATURE + "Rock_Medium_2.gltf")
@export var grass_scene: PackedScene = preload(NATURE + "Grass_Wispy_Tall.gltf")
@export var bush_scene: PackedScene = preload(NATURE + "Bush_Common.gltf")
@export var flower_scene: PackedScene = preload(NATURE + "Flower_3_Group.gltf")
@export_range(0.0, 1.0, 0.01) var verge_cover_density: float = 0.78
@export_node_path("Node3D") var meadow_terrain_path: NodePath = ^"../LowerMeadow/MeadowTerrain"
@export_range(0, 1, 0.01) var ruin_weight: float = 0.75
@export_range(30, 220, 1) var scenery_lod_distance: float = 124.0
@export_group("Editor")
@export var region_to_regenerate: Vector2i
@export_tool_button("Generate Surrounding World") var generate_button = generate
@export_tool_button("Regenerate Selected Region") var region_button = regenerate_region
@export_tool_button("Rebuild Decorative Instances") var decoration_button = rebuild_decoration
@export_tool_button("Preview Biome Masks") var preview_button = toggle_mask_preview
@export_tool_button("Clear Generated Scenery Only") var clear_button = clear_bake

var land := FastNoiseLite.new()
var ridges := FastNoiseLite.new()
var moisture := FastNoiseLite.new()
var palette := ShaderMaterial.new()
var mask_preview := false
var pine_parts: Array[Dictionary]
var stone_parts: Array[Dictionary]
var grass_parts: Array[Dictionary]
var bush_parts: Array[Dictionary]
var flower_parts: Array[Dictionary]
var meadow_data: Object
# Positions in field space. The third coordinate is yaw.
const SITES = {
	"Beacon": [Vector3(-17,30,-0.47), Vector3(12,-17,2.55)],
	"Aqueduct": [Vector3(47,5,-0.68), Vector3(30,45,-0.34)],
	"Wayshrine": [Vector3(0,43,0.53)],
}
const MARCH_STONE = preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/MarchStone.gdshader")
const BANK = preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/SouthBank.glb")
const RUINS = {
	"Beacon": preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/Beacon.glb"),
	"Aqueduct": preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/Aqueduct.glb"),
	"Wayshrine": preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/Wayshrine.glb"),
}

func generate() -> Error:
	var world := Node3D.new()
	world.name = "BakedLandscape"
	world.set_meta("surface_settings", surface_settings())
	prepare_generation()
	for z in range(-chunk_radius, chunk_radius):
		for x in range(-chunk_radius, chunk_radius):
			build_chunk(world, Vector2i(x, z))
	return save_bake(world)

func regenerate_region() -> void:
	var limits := Rect2i(-chunk_radius, -chunk_radius, chunk_radius * 2, chunk_radius * 2)
	if not limits.has_point(region_to_regenerate):
		push_warning("Selected chunk is outside the configured bake")
		return
	var world := load_matching_bake()
	if not world:
		return
	var previous := world.get_node_or_null(chunk_name(region_to_regenerate))
	if previous:
		previous.free()
	prepare_generation()
	build_chunk(world, region_to_regenerate)
	save_bake(world)

func rebuild_decoration() -> void:
	var world := load_matching_bake()
	if not world:
		return
	prepare_generation()
	for chunk in world.get_children():
		chunk.get_node("Scenery").free()
		build_scenery(world, chunk, chunk.get_meta("coordinate"))
	save_bake(world)

func clear_bake() -> void:
	var empty := Node3D.new()
	empty.name = "BakedLandscape"
	save_bake(empty)

func surface_settings() -> Array:
	return [LANDFORM_VERSION, world_seed, protected_area, chunk_radius, terrain_noise_scale, mountain_amplitude, northern_woodland_bias]

func load_matching_bake() -> Node3D:
	var packed := ResourceLoader.load(BAKE_PATH, "PackedScene", ResourceLoader.CACHE_MODE_IGNORE) as PackedScene
	if not packed:
		push_warning("Generate the surrounding world first")
		return null
	var world := packed.instantiate() as Node3D
	if world.get_meta("surface_settings", []) != surface_settings():
		world.free()
		push_warning("Landform settings changed. Generate the full world to keep chunk borders continuous.")
		return null
	return world

func save_bake(world: Node3D) -> Error:
	var packed := PackedScene.new()
	var error := packed.pack(world)
	if error == OK:
		error = ResourceSaver.save(packed, BAKE_PATH, ResourceSaver.FLAG_COMPRESS)
	world.free()
	if error != OK:
		push_error("Saving the exterior bake failed: " + error_string(error))
		return error
	print("Saved exterior landscape: ", BAKE_PATH)
	if Engine.is_editor_hint() and is_inside_tree():
		# Leave the authored scene instance in place. Reload the scene to view the updated bake.
		EditorInterface.get_resource_filesystem().scan()
		print("Reload the battlefield scene to view the updated bake.")
	return OK

func toggle_mask_preview() -> void:
	mask_preview = not mask_preview
	palette = SURFACE.duplicate()
	palette.set_shader_parameter("preview_masks", mask_preview)
	for mesh in find_children("Landform", "MeshInstance3D"):
		mesh.material_override = palette if mask_preview else null

func prepare_generation() -> void:
	if is_inside_tree():
		var meadow := get_node_or_null(meadow_terrain_path)
		meadow_data = meadow.call("get_data") if meadow else null
	land.seed = world_seed
	land.frequency = terrain_noise_scale
	land.fractal_octaves = 4
	ridges.seed = world_seed + 31
	ridges.frequency = terrain_noise_scale * 1.43
	ridges.fractal_octaves = 3
	moisture.seed = world_seed + 471
	moisture.frequency = 0.071
	moisture.fractal_octaves = 3
	pine_parts = mesh_parts(pine_scene)
	stone_parts = mesh_parts(stone_scene)
	grass_parts = mesh_parts(grass_scene)
	bush_parts = mesh_parts(bush_scene)
	flower_parts = mesh_parts(flower_scene)

func height_at(p: Vector2) -> float:
	var edge := distance_from_arena(p)
	var q := p - CENTER
	var distance := q.length()
	var hill := land.get_noise_2dv(p) * 8.0
	var ridge := pow(1.0 - absf(ridges.get_noise_2dv(Vector2(p.x * 0.58, p.y * 0.79))), 2.7)
	var flank := 0.67 + 0.33 * sin(q.angle() * 3.0 + 0.8)
	# Foothills leave a breathing space before the more distant broken ridge.
	var shoulder_line := 0.5 + 0.5 * land.get_noise_2dv(p * 0.46)
	var mountain := smoothstep(38.0, 96.0, distance) * (ridge * 0.76 + shoulder_line * 0.44) * flank * mountain_amplitude
	var valley := exp(-pow(absf(q.y - sin(q.x * 0.073) * 8.0) / 12.0, 2.0))
	var bank := lerpf(-0.7, -0.24, smoothstep(0.0, 9.0, edge))
	var landscape := bank + smoothstep(4.0, 30.0, edge) * (hill + mountain - valley * 2.6)
	# The overlap sits beneath the existing board. The canopy bank and the
	# open meadow rise to meet the painted shelves while the bridge gullies cut away.
	var inner_edge := (p - protected_area.get_center()).abs() - protected_area.size * 0.5
	var south := smoothstep(0.0, 2.6, p.y - protected_area.end.y)
	var overlap := smoothstep(-3.5, 0.0, maxf(inner_edge.x, inner_edge.y))
	var channel := exp(-pow((absf(q.x) - 25.0) / 6.5, 2.0)) * exp(-pow(q.y / 4.6, 2.0))
	var north_bank := smoothstep(0.0, 14.0, protected_area.position.y - p.y) * 2.1
	var shoulder := clampf(0.25 + hill * 0.12, 0.08, 0.44) * smoothstep(1.0, 6.0, edge)
	var knolls := moisture.get_noise_2d(p.x * 3.1, p.y * 3.1) * 0.46
	knolls *= smoothstep(0.5, 3.5, edge) * (1.0 - smoothstep(9.0, 30.0, edge)) * (1.0 - channel)
	return landscape - (1.0 - overlap) * 1.7 + south * 0.27 - channel * 2.8 + north_bank + shoulder + knolls

func distance_from_arena(p: Vector2) -> float:
	var gap := (p - protected_area.get_center()).abs() - protected_area.size * 0.5
	return gap.max(Vector2.ZERO).length()

func surface_masks(p: Vector2, y: float) -> Color:
	var slope := Vector2(height_at(p + Vector2(1, 0)) - height_at(p - Vector2(1, 0)),
			height_at(p + Vector2(0, 1)) - height_at(p - Vector2(0, 1))).length() * 0.5
	var north := 1.0 - smoothstep(-20.0, 29.0, p.y)
	var wet := moisture.get_noise_2dv(p) * 0.5 + north * northern_woodland_bias
	var woods := smoothstep(0.12, 0.73, wet) * (1.0 - smoothstep(14.0, 27.0, y))
	var rock := maxf(smoothstep(0.23, 0.82, slope), smoothstep(9.0, 23.0, y))
	var road_z := 16.625 + sin((p.x - CENTER.x) * 0.078) * smoothstep(23.0, 45.0, absf(p.x - CENTER.x)) * 10.0
	var road := (1.0 - smoothstep(0.6, 2.5, absf(p.y - road_z))) * smoothstep(7.0, 12.0, distance_from_arena(p))
	# Broken pilgrimage road between the shrine and the surviving arch.
	var track := 43.0 + p.x*0.067 + 1.55*sin((p.x-30.0)*0.21)
	var path_mask := (1.0-smoothstep(0.55,2.1,absf(p.y-track))) * smoothstep(-10.0,0.0,p.x) * (1.0-smoothstep(30.0,41.0,p.x))
	road = maxf(road, path_mask * clampf(0.78 + wet*0.63,0.2,1.0))
	# Continue the meadow's worn ground into an irregular fringe beyond the painted shelf.
	var south_edge := p.y - protected_area.end.y
	var field_end := absf(p.x - protected_area.get_center().x) - protected_area.size.x * 0.5
	var fringe_width := 3.7 + sin(p.x * 0.62) * 0.65 + wet * 1.2
	var fringe := smoothstep(-0.5, 0.7, south_edge) * (1.0 - smoothstep(1.25, fringe_width, south_edge))
	fringe *= 1.0 - smoothstep(-1.5, 4.2, field_end)
	road = maxf(road, fringe * 0.57)
	var verge := 1.0 - smoothstep(0.0, 11.0 + wet * 4.0, distance_from_arena(p))
	return Color(woods * (1.0 - rock), rock, road * (1.0 - rock), verge)

func chunk_name(id: Vector2i) -> String:
	return "Region_%s_%s" % [id.x, id.y]

func build_chunk(world: Node3D, id: Vector2i) -> void:
	var chunk := Node3D.new()
	chunk.name = chunk_name(id)
	chunk.set_meta("coordinate", id)
	chunk.position = Vector3(CENTER.x + id.x * CHUNK, 0, CENTER.y + id.y * CHUNK)
	add_owned(world, world, chunk)
	var mesh := MeshInstance3D.new()
	mesh.name = "Landform"
	mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	mesh.mesh = build_landform(Vector2(chunk.position.x, chunk.position.z))
	add_owned(world, chunk, mesh)
	build_scenery(world, chunk, id)

func build_landform(origin: Vector2) -> ArrayMesh:
	var builder := SurfaceTool.new()
	builder.begin(Mesh.PRIMITIVE_TRIANGLES)
	builder.set_material(SURFACE)
	var vertices := PackedVector3Array()
	var masks := PackedColorArray()
	for z in CELLS + 1:
		for x in CELLS + 1:
			var local := Vector2(x, z) * STEP
			var p := origin + local
			var elevation := height_at(p)
			vertices.append(Vector3(local.x, elevation, local.y))
			masks.append(surface_masks(p, elevation))
	for z in CELLS:
		for x in CELLS:
			var a := z * (CELLS + 1) + x
			var b := a + 1
			var c := a + CELLS + 1
			var d := c + 1
			for i in [a, b, c, b, d, c]:
				builder.set_smooth_group(-1)
				builder.set_color(masks[i])
				builder.add_vertex(vertices[i])
	builder.generate_normals()
	return builder.commit()

func ground_at(p: Vector2, origin: Vector2) -> float:
	var grid := (p - origin) / STEP
	var base := origin + grid.floor() * STEP
	var part := grid - grid.floor()
	var b := height_at(base + Vector2(STEP, 0))
	var c := height_at(base + Vector2(0, STEP))
	if part.x + part.y <= 1.0:
		return height_at(base) * (1.0 - part.x - part.y) + b * part.x + c * part.y
	return height_at(base + Vector2(STEP, STEP)) * (part.x + part.y - 1.0) + b * (1.0 - part.y) + c * (1.0 - part.x)

func build_scenery(world: Node3D, chunk: Node3D, id: Vector2i) -> void:
	var scenery := Node3D.new()
	scenery.name = "Scenery"
	add_owned(world, chunk, scenery)
	var origin := Vector2(chunk.position.x, chunk.position.z)
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(Vector3i(id.x, id.y, world_seed))
	var pines: Array[Transform3D] = []
	var stones: Array[Transform3D] = []
	var grasses: Array[Transform3D] = []
	var companions := RandomNumberGenerator.new()
	companions.seed = hash(Vector3i(id.x, id.y, world_seed + 981))
	var stride := 3.0 if origin.distance_to(CENTER) < 82.0 else 6.0
	for z in int(CHUNK / stride):
		for x in int(CHUNK / stride):
			var local := (Vector2(x, z) + Vector2(rng.randf_range(0.25, 0.75), rng.randf_range(0.25, 0.75))) * stride
			var p := origin + local
			if excluded(p, 2.5):
				continue
			var y := ground_at(p, origin)
			var masks := surface_masks(p, y)
			var position := Vector3(local.x, y - 0.075, local.y)
			var heading := rng.randf_range(0.0, TAU)
			var forest_cluster := maxf(masks.r, smoothstep(0.2, 0.62, moisture.get_noise_2dv(p)) * 0.5)
			var clearance := distance_from_arena(p)
			var chance := rng.randf()
			var copse := smoothstep(-0.24, 0.35, moisture.get_noise_2dv(p * 0.49))
			forest_cluster = maxf(forest_cluster, copse * 0.67)
			if near_monument(p):
				continue
			if clearance > 8.5 and chance < forest_density * forest_cluster * (1.0 - masks.b) * (1.0 - masks.g):
				var size := rng.randf_range(0.42, 0.99) * lerpf(1.0, 1.37, smoothstep(18.0, 64.0, clearance))
				pines.append(Transform3D(Basis(Vector3.UP, heading).scaled(Vector3.ONE * size), position))
				if clearance < 44.0 and companions.randf() < cluster_strength * 0.62:
					var sapling := local + Vector2.from_angle(heading) * 1.86
					var at := origin + sapling
					if not excluded(at, 8.0) and surface_masks(at, ground_at(at, origin)).b < 0.15:
						add_tuft(pines, sapling, ground_at(at, origin)-0.06, heading + 1.7, size * 0.62)
			elif rng.randf() < rock_density * (masks.g * 0.48 + 0.18) * (1.0 - masks.b):
				var size := rng.randf_range(0.38, 1.06)
				stones.append(Transform3D(Basis(Vector3.UP, heading).scaled(Vector3(size, size * 0.64, size * 0.83)), position - Vector3.UP * size * 0.075))
				if clearance < 56.0 and companions.randf() < cluster_strength:
					for j in 2:
						var shard := local + Vector2.from_angle(heading + j * 1.97) * size * (1.06 + 0.28*j)
						var at := origin + shard
						var h := ground_at(at, origin)
						if excluded(at, 2.0) or surface_masks(at, h).b > 0.16:
							continue
						add_tuft(stones, shard, h - 0.08, heading + j, size * (0.52 - 0.22*j))
						if clearance > 7.0 and j == 0 and masks.g < 0.3:
							add_tuft(grasses, shard, h, heading, size * 0.74)
			elif clearance > 13.0 and clearance < 27.0 and chance < (0.23 + forest_cluster * 0.35) * (1.0 - masks.b):
				var size := rng.randf_range(0.22, 0.58)
				grasses.append(Transform3D(Basis(Vector3.UP, heading).scaled(Vector3(size * 1.4, size, size)), position))
	place_parts(world, scenery, "Woodland", pine_parts, pines, scenery_lod_distance)
	place_parts(world, scenery, "Scree", stone_parts, stones, scenery_lod_distance * 0.84)
	place_parts(world, scenery, "Verge", grass_parts, grasses, scenery_lod_distance * 0.52)
	place_ruins(world, scenery, id, origin)
	build_verge_cover(world, scenery, id, origin)

func build_verge_cover(world: Node3D, scenery: Node3D, id: Vector2i, origin: Vector2) -> void:
	var chunk_bounds := Rect2(origin, Vector2.ONE * CHUNK)
	var wanted := protected_area.grow(17.0).intersection(chunk_bounds)
	if not wanted.has_area() or verge_cover_density <= 0.0:
		return
	var rng := RandomNumberGenerator.new()
	rng.seed = hash(Vector3i(id.x, id.y, world_seed + 7324))
	var grasses: Array[Transform3D] = []
	var bushes: Array[Transform3D] = []
	var flowers: Array[Transform3D] = []
	var meadow_band := Rect2(
		Vector2(protected_area.position.x + 0.52, protected_area.end.y - 5.65),
		Vector2(protected_area.size.x - 1.04, 5.42))
	const STRIDE := 1.25
	for z in int(CHUNK / STRIDE):
		for x in int(CHUNK / STRIDE):
			var local := (Vector2(x, z) + Vector2(rng.randf_range(0.16, 0.84), rng.randf_range(0.16, 0.84))) * STRIDE
			var p := origin + local
			if not wanted.has_point(p):
				continue
			var patch := smoothstep(-0.34, 0.55, moisture.get_noise_2d(p.x * 2.25, p.y * 2.25))
			if rng.randf() > patch * verge_cover_density:
				continue
			var heading := rng.randf_range(0.0, TAU)
			var choice := rng.randf()
			if meadow_band.has_point(p):
				var y := meadow_cover_height(p)
				if is_finite(y):
					add_tuft(grasses, local, y, heading, rng.randf_range(0.06, 0.16))
					if choice > 0.91 and p.y > protected_area.end.y - 1.8:
						add_tuft(flowers, local + Vector2(0.07, 0.02), y, heading, rng.randf_range(0.08, 0.13))
				continue
			if excluded(p, 0.8):
				continue
			var y := ground_at(p, origin)
			var surface := surface_masks(p, y)
			if surface.g > 0.50 or surface.b > 0.56:
				continue
			var woody := p.y < protected_area.get_center().y
			if choice > 0.9 and woody and distance_from_arena(p) > 2.9:
				add_tuft(bushes, local, y, heading, rng.randf_range(0.27, 0.59))
			elif choice > (0.83 if woody else 0.88) and patch > 0.35:
				add_tuft(flowers, local, y, heading, rng.randf_range(0.13, 0.25))
			else:
				add_tuft(grasses, local, y, heading, rng.randf_range(0.13, 0.36))
	place_parts(world, scenery, "GroundTufts", grass_parts, grasses, 75.0)
	place_parts(world, scenery, "Understory", bush_parts, bushes, 81.0)
	place_parts(world, scenery, "Wildflowers", flower_parts, flowers, 70.0)

func meadow_cover_height(p: Vector2) -> float:
	if not is_instance_valid(meadow_data):
		return NAN
	var point := Vector3(p.x, 0.0, p.y)
	var height: float = meadow_data.call("get_surface_height", point)
	if not is_finite(height) or meadow_data.call("get_control_hole", point):
		return NAN
	# Texture ID 1 is the authored trail in both Terrain3D lanes.
	var paint: Vector3 = meadow_data.call("get_texture_id", point)
	var track := (1.0 - paint.z if int(paint.x) == 1 else 0.0) + (paint.z if int(paint.y) == 1 else 0.0)
	if track > 0.55:
		return NAN
	return height

func add_tuft(poses: Array[Transform3D], p: Vector2, y: float, heading: float, size: float) -> void:
	var pose := Basis(Vector3.UP, heading).scaled(Vector3.ONE * size)
	poses.append(Transform3D(pose, Vector3(p.x, y - 0.008, p.y)))

func near_monument(p: Vector2) -> bool:
	for sites in SITES.values():
		for site: Vector3 in sites:
			if p.distance_to(Vector2(site.x, site.y)) < 6.8:
				return true
	return false

func dressed_mesh(scene: PackedScene, material: Material) -> Mesh:
	var instance := scene.instantiate()
	var model := instance.find_children("*","MeshInstance3D",true,false)[0] as MeshInstance3D
	var mesh := model.mesh.duplicate() as Mesh
	mesh.surface_set_material(0,material)
	instance.free()
	return mesh

# Sample the same two triangles as ground_at. Importing a plain white GLB
# would reset woodland, road and rock at the intersection with the bake.
func painted_bank() -> Mesh:
	var source := dressed_mesh(BANK,SURFACE)
	var arrays := source.surface_get_arrays(0)
	var paint := PackedColorArray()
	var samples := {}
	for v: Vector3 in arrays[Mesh.ARRAY_VERTEX]:
		var grid := Vector2(v.x,v.z) / STEP
		var f := grid - grid.floor()
		var reverse := f.x+f.y > 1.0
		var corner := grid.ceil() if reverse else grid.floor()
		var axis := -1.0 if reverse else 1.0
		if reverse:
			f = Vector2.ONE - f
		var mask := Color(0,0,0,0)
		for delta in [Vector2.ZERO,Vector2.RIGHT,Vector2.DOWN]:
			var p: Vector2 = (corner+delta*axis)*STEP
			if not samples.has(p):
				samples[p] = surface_masks(p,height_at(p))
			var weight := 1.0-f.x-f.y if delta == Vector2.ZERO else f.dot(delta)
			mask += samples[p]*weight
		paint.append(mask)
	arrays[Mesh.ARRAY_COLOR] = paint
	var result := ArrayMesh.new()
	result.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES,arrays)
	result.surface_set_material(0,SURFACE)
	return result

func place_ruins(world: Node3D, scenery: Node3D, id: Vector2i, origin: Vector2) -> void:
	if id == Vector2i.ZERO:
		add_instances(world, scenery, "SouthBank", painted_bank(),
			[Transform3D(Basis.IDENTITY,Vector3(-origin.x,0,-origin.y))],0.0)
	var bounds := Rect2(origin,Vector2.ONE*CHUNK)
	var stone := ShaderMaterial.new()
	stone.shader = MARCH_STONE
	stone.set_shader_parameter("slate",SURFACE.get_shader_parameter("stone"))
	var rubble: Array[Transform3D] = []
	var shrubs: Array[Transform3D] = []
	var tufts: Array[Transform3D] = []
	for label in SITES:
		for site: Vector3 in SITES[label]:
			var point := Vector2(site.x,site.y)
			if not bounds.has_point(point) or excluded(point,6.0) or ruin_weight <= 0.0:
				continue
			var local := point-origin
			var pose := Transform3D(Basis(Vector3.UP,site.z),Vector3(local.x,ground_at(point,origin),local.y))
			add_instances(world,scenery,label,dressed_mesh(RUINS[label],stone),[pose],0.0)
			for offset in [Vector2(-2.6,1.1),Vector2(2.7,-1.45),Vector2(3.4,0.75)]:
				var at: Vector2 = point + offset.rotated(-site.z)
				place_outcrop(at,origin,ground_at(at,origin),rubble,shrubs,tufts)
	if id == Vector2i.ZERO:
		# Read the fitted Blender surface once at bake time. Never query it for gameplay.
		var bank: Mesh = scenery.get_node("SouthBank").multimesh.mesh
		var heights := {}
		for vertex: Vector3 in bank.surface_get_arrays(0)[Mesh.ARRAY_VERTEX]:
			heights[Vector2(vertex.x,vertex.z).snapped(Vector2.ONE*0.25)] = vertex.y
		for at: Vector2 in [Vector2(-3.5,25),Vector2(2,30),Vector2(10,31.5),Vector2(22,30.5),Vector2(32,31),Vector2(35.75,24)]:
			place_outcrop(at,origin,maxf(ground_at(at,origin),heights[at]),rubble,shrubs,tufts)
	place_parts(world,scenery,"ScreeFooting",stone_parts,rubble,90.0)
	place_parts(world,scenery,"Briar",bush_parts,shrubs,75.0)
	place_parts(world,scenery,"Rushes",grass_parts,tufts,70.0)

func place_outcrop(at: Vector2, origin: Vector2, y: float, stones: Array[Transform3D], bushes: Array[Transform3D], grasses: Array[Transform3D]) -> void:
	var p := at-origin
	var angle := at.x*3.7+at.y
	var scale := 0.49 + 0.21*sin(angle)
	var axis := Vector2.from_angle(angle)
	add_tuft(stones,p,y-scale*0.34,angle,scale)
	add_tuft(stones,p+axis*scale,y-scale*0.18,angle+1.1,scale*0.54)
	add_tuft(bushes,p-axis*scale*0.61,y-0.11,angle,0.32+scale*0.49)
	for i in 4:
		add_tuft(grasses,p+axis.rotated(i*0.78)*scale*1.23,y-0.09,angle+i,0.22+0.04*i)

func excluded(p: Vector2, margin: float) -> bool:
	if protected_area.grow(margin).has_point(p):
		return true
	for exclusion in placement_exclusions:
		if exclusion.has_point(p):
			return true
	return false

func mesh_parts(scene: PackedScene) -> Array[Dictionary]:
	var parts: Array[Dictionary] = []
	if scene:
		var root := scene.instantiate()
		collect_mesh_parts(root, Transform3D.IDENTITY, parts)
		root.free()
	return parts

func collect_mesh_parts(node: Node, parent_pose: Transform3D, parts: Array[Dictionary]) -> void:
	var pose: Transform3D = parent_pose * node.transform if node is Node3D else parent_pose
	if node is MeshInstance3D and node.mesh:
		parts.append({"mesh": palette_mesh(node.mesh), "pose": pose})
	for child in node.get_children():
		collect_mesh_parts(child, pose, parts)

func palette_mesh(source_mesh: Mesh) -> Mesh:
	var mesh: Mesh = source_mesh.duplicate()
	for i in mesh.get_surface_count():
		var source := mesh.surface_get_material(i) as StandardMaterial3D
		if not source or not source.albedo_texture or not SCENERY_TONES.has(source.resource_name):
			continue
		var tones: Array = SCENERY_TONES[source.resource_name]
		var material := ShaderMaterial.new()
		material.shader = VEGETATION
		material.set_shader_parameter("surface_texture", source.albedo_texture)
		material.set_shader_parameter("shadow_tint", tones[0])
		material.set_shader_parameter("light_tint", tones[1])
		material.set_shader_parameter("wind_amount", tones[2])
		mesh.surface_set_material(i, material)
	return mesh

func place_parts(world: Node3D, scenery: Node3D, label: String, parts: Array[Dictionary], poses: Array[Transform3D], distance: float) -> void:
	for i in parts.size():
		var local_poses: Array[Transform3D] = []
		for pose in poses:
			local_poses.append(pose * parts[i].pose)
		add_instances(world, scenery, label + str(i), parts[i].mesh, local_poses, distance)

func add_instances(world: Node3D, scenery: Node3D, label: String, mesh: Mesh, poses: Array[Transform3D], distance: float) -> void:
	if poses.is_empty():
		return
	var batch := MultiMesh.new()
	batch.transform_format = MultiMesh.TRANSFORM_3D
	batch.mesh = mesh
	batch.instance_count = poses.size()
	for i in poses.size():
		batch.set_instance_transform(i, poses[i])
	var instance := MultiMeshInstance3D.new()
	instance.name = label
	instance.multimesh = batch
	var corner: Vector3 = scenery.get_parent().position
	var near_bank := (Vector2(corner.x, corner.z) + Vector2.ONE * 15.0).distance_to(CENTER) < 54.0
	instance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON if RUINS.has(label) or (near_bank and (label.begins_with("Woodland") or label.begins_with("Scree"))) else GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	instance.visibility_range_end = distance
	add_owned(world, scenery, instance)

func add_owned(world: Node3D, parent: Node, child: Node) -> void:
	parent.add_child(child)
	child.owner = world
