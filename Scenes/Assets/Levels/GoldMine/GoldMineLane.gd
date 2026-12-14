extends Node3D

# The tactical HUD reparents this camera into its own SubViewport during setup.
func _ready() -> void:
	var camera := get_parent().get_node_or_null("Camera3D") as Camera3D
	if camera:
		$MineTerrain.set_camera(camera)
