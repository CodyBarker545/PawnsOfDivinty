
@tool
extends Node3D

# Pawns of Divinity - Terrain3D 1.1 elevation generator
# Run manually in the Godot editor.
# Requires an existing Terrain3D node and terrain region.

@export var terrain: Node3D

@export_group("Playable Battlefield")
@export var half_width: int = 30
@export var half_depth: int = 20

@export_group("Zone Heights")
@export var forest_height: float = 8.0
@export var middle_height: float = 4.0
@export var mine_height: float = 0.0

@export_group("Zone Boundaries")
@export var forest_boundary_z: float = -8.0
@export var mine_boundary_z: float = 10.0
@export_range(1.0, 12.0, 0.5) var transition_width := 4.0

@export_group("Generation")
@export_tool_button("Generate Battlefield Elevations")
var generate_button = generate_battlefield


func generate_battlefield() -> void:
	if not Engine.is_editor_hint():
		return

	if terrain == null:
		push_error("Assign the Terrain3D node first.")
		return

	if terrain.get_class() != "Terrain3D" and not terrain.is_class("Terrain3D"):
		push_error("The assigned node must be Terrain3D.")
		return

	if terrain.rotation.length() > 0.001 \
	or terrain.scale.distance_to(Vector3.ONE) > 0.001:
		push_error("Terrain3D must have zero rotation and unit scale.")
		return

	var data = terrain.get("data")
	if data == null:
		push_error("Terrain3D data is unavailable.")
		return

	if transition_width <= 0.0:
		push_error("Transition width must be positive.")
		return

	if forest_boundary_z >= mine_boundary_z:
		push_error("Forest boundary must precede mine boundary.")
		return

	var changed_regions: Dictionary = {}
	var count := 0

	for x in range(-half_width, half_width + 1):
		for z in range(-half_depth, half_depth + 1):
			var position := Vector3(float(x), 0.0, float(z))
			var region = data.get_regionp(position)

			if region == null or region.is_deleted():
				continue

			# Do not modify terrain holes or undefined samples.
			var original_height: float = data.get_height(position)
			if is_nan(original_height):
				continue

			var height := calculate_height(float(z))

			data.set_height(position, height)
			changed_regions[region.get_instance_id()] = region
			count += 1

	if count == 0:
		push_error("No existing terrain region found in the playable area.")
		return

	for region in changed_regions.values():
		region.set_edited(true)

	# TYPE_HEIGHT = 0 in Terrain3D 1.1.
	data.update_maps(0, false)

	for region in changed_regions.values():
		region.set_edited(false)

	print("Battlefield elevations generated.")
	print("Terrain samples changed: ", count)
	print("Regions updated: ", changed_regions.size())
	print("Save the scene and Terrain3D data.")


func calculate_height(z: float) -> float:
	var half_transition := transition_width * 0.5

	# Forest plateau and transition into the middle.
	if z < forest_boundary_z - half_transition:
		return forest_height

	if z <= forest_boundary_z + half_transition:
		var t := (z - forest_boundary_z + half_transition) \
			/ transition_width
		t = smoothstep(0.0, 1.0, t)
		return lerpf(forest_height, middle_height, t)

	# Central battlefield plateau.
	if z < mine_boundary_z - half_transition:
		return middle_height

	# Transition from central battlefield to lower mine.
	if z <= mine_boundary_z + half_transition:
		var t := (z - mine_boundary_z + half_transition) \
			/ transition_width
		t = smoothstep(0.0, 1.0, t)
		return lerpf(middle_height, mine_height, t)

	return mine_height
