extends Node3D

const IMPACT = preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/ImpactCrystal.gdshader")
const SIGIL = preload("res://Assets/Levels/CliffsideArenaHollowCourt/Zones/OuterKingdom/CourtSigil.gdshader")

@export var crystal_model: NodePath
@export var forward_wards: Array[NodePath]
@export_range(0.0, 4.0, 0.01) var crystal_emission: float = 1.25
@export_range(0.0, 2.0, 0.01) var crystal_pulse_speed: float = 0.85
@export_range(0.0, 1.0, 0.01) var particle_density: float = 0.8
@export_range(0.0, 2.0, 0.01) var wind_strength: float = 0.65

@export var neutral := Color("#a38af1")
@export var blue := Color("#4cbaff")
@export var red := Color("#ff5547")
@export var disputed := Color("#ffc367")
@export_range(0.0,0.12,0.005) var float_height := 0.042
var center_surfaces: Array[ShaderMaterial] = []
var control_state := -1
var charge: OmniLight3D
var ward_materials: Array[ShaderMaterial] = []
var wards: Array[MeshInstance3D] = []
var particle_counts := {}
var phase := 0.0
var ward_poll := 0.0

func _ready() -> void:
	charge = $Crystal/Charge
	for i in forward_wards.size():
		var ward := get_node_or_null(forward_wards[i]) as MeshInstance3D
		wards.append(ward)
	for field in find_children("*", "CPUParticles3D", true, false):
		particle_counts[field] = field.amount
	for ward_name in ["BlueForward", "RedForward"]:
		var sigil: MeshInstance3D = get_node(ward_name + "/Inscription")
		var material := ShaderMaterial.new()
		material.shader = SIGIL
		sigil.material_override = material
		ward_materials.append(material)
	RenderingServer.global_shader_parameter_set("world_wind", wind_strength)
	apply_crystal_material.call_deferred()

func apply_crystal_material() -> void:
	var model := get_node_or_null(crystal_model)
	if not model:
		return
	for visual in model.find_children("*", "MeshInstance3D", true, false):
		for i in visual.mesh.get_surface_count():
			var original := visual.get_active_material(i) as StandardMaterial3D
			if not original or not original.albedo_texture:
				continue
			var surface := ShaderMaterial.new()
			surface.shader = IMPACT
			surface.set_shader_parameter("original_albedo", original.albedo_texture)
			surface.set_shader_parameter("emission_strength", crystal_emission)
			surface.set_shader_parameter("pulse_speed", crystal_pulse_speed)
			surface.set_shader_parameter("float_height", float_height)
			visual.set_surface_override_material(i, surface)
			center_surfaces.append(surface)
	var state := maxi(0, control_state)
	control_state = -1
	set_center_control(state, state == 3)

func set_center_control(owner: int, contested: bool) -> void:
	var state := 3 if contested else owner
	if state == control_state:
		return
	control_state = state
	if not charge:
		return
	var tint: Color = [neutral,blue,red,disputed][state]
	charge.light_color = tint
	$Crystal/Motes.color = Color(tint, 0.76)
	for surface in center_surfaces:
		surface.set_shader_parameter("energy_color", tint)
		surface.set_shader_parameter("disputed", contested)
		surface.set_shader_parameter("occupied", state != 0)

func _process(delta: float) -> void:
	phase += delta * crystal_pulse_speed
	charge.light_energy = (1.12 + 0.14 * sin(phase)) * crystal_emission
	ward_poll += delta
	if ward_poll < 0.15:
		return
	ward_poll = 0.0
	for i in mini(wards.size(), ward_materials.size()):
		var ward := wards[i]
		if not ward or not ward.material_override is ShaderMaterial:
			continue
		var tint: Color = ward.material_override.get_shader_parameter("tint")
		if ward.material_override.get_shader_parameter("disputed"):
			tint = disputed
		var active := maxf(tint.r, tint.b) - minf(tint.r, tint.b) > 0.28
		var court: Node3D = $BlueForward if i == 0 else $RedForward
		var light: OmniLight3D = court.get_node("WardLight")
		var sparks: CPUParticles3D = court.get_node("Motes")
		light.light_color = tint
		light.light_energy = 0.35 if active else 0.095
		sparks.color = Color(tint, 0.65 if active else 0.25)
		ward_materials[i].set_shader_parameter("ward_color", tint)
		ward_materials[i].set_shader_parameter("intensity", 0.48 if active else 0.19)

func apply_quality(profile: int) -> void:
	var density := float([0.25, 0.63, 1.0][profile]) * particle_density
	for field: CPUParticles3D in particle_counts:
		field.amount = maxi(1, roundi(particle_counts[field] * density))
		field.emitting = density > 0.0 and (profile > 0 or field.get_parent() == $Crystal)
		field.direction = Vector3(0.32 * wind_strength, 1, 0.12 * wind_strength).normalized()
