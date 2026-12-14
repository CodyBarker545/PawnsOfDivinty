@tool
extends Node3D

enum Quality { LOW, MEDIUM, HIGH }

@export var graphics_profile: Quality = Quality.HIGH
@export_range(0.0, 2.0, 0.01) var key_energy: float = 1.04
@export_range(0.0, 2.0, 0.01) var ambient_energy: float = 0.57
@export var fog_color := Color(0.385, 0.465, 0.625)
@export_range(0.0, 1.0, 0.01) var fog_density: float = 0.93
@export_tool_button("Reapply Visual Environment Settings") var apply_button = apply_profile
@export_tool_button("Restore Default Visual Settings") var reset_button = restore_defaults

func _ready() -> void:
	if not Engine.is_editor_hint():
		for arg in OS.get_cmdline_user_args():
			match arg:
				"--world-quality=low": graphics_profile = Quality.LOW
				"--world-quality=medium": graphics_profile = Quality.MEDIUM
				"--world-quality=high": graphics_profile = Quality.HIGH
		apply_profile.call_deferred()

func apply_profile() -> void:
	var env: Environment = $WorldEnvironment.environment
	var key: DirectionalLight3D = $OvercastKey
	var high := graphics_profile == Quality.HIGH
	var low := graphics_profile == Quality.LOW
	env.ambient_light_energy = ambient_energy
	env.fog_light_color = fog_color
	env.fog_density = fog_density
	env.fog_height_density = 0.0 if low else 0.035
	env.glow_enabled = high
	env.glow_hdr_threshold = 1.38
	env.glow_intensity = 0.12
	# Compatibility uses the authored depth/height atmosphere. Forward+ can add a light volume.
	var forward_plus := RenderingServer.get_current_rendering_method() == "forward_plus"
	env.volumetric_fog_enabled = high and forward_plus
	env.volumetric_fog_density = 0.004
	env.volumetric_fog_length = 64.0
	key.light_energy = key_energy
	key.shadow_enabled = not low
	key.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS if high else DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	key.directional_shadow_max_distance = 69.0 if high else 58.0
	if not Engine.is_editor_hint():
		var tactical := get_parent().find_child("TacticalWorld", true, false) as SubViewport
		if tactical:
			tactical.msaa_3d = Viewport.MSAA_2X if high else Viewport.MSAA_DISABLED
		var effects := get_parent().get_node_or_null("WorldEffects")
		if effects:
			effects.apply_quality(graphics_profile)

func restore_defaults() -> void:
	graphics_profile = Quality.HIGH
	key_energy = 1.04
	ambient_energy = 0.57
	fog_color = Color(0.385, 0.465, 0.625)
	fog_density = 0.93
	apply_profile()
