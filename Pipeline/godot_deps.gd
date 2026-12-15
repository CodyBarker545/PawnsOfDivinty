# Print Godot's own dependency list for resources (works for compressed binary .scn/.res).
# Usage: godot --headless --path . --script res://Pipeline/godot_deps.gd -- res://a.scn res://b.tres
# Output: one JSON object per line: {"path": ..., "deps": [{"uid": ..., "type": ..., "path": ...}]}
# Pipeline/ has a .gdignore, but --script loads the file directly, so it still runs.
extends SceneTree

func _init() -> void:
	for p in OS.get_cmdline_user_args():
		var out := []
		for d in ResourceLoader.get_dependencies(p):
			var parts := String(d).split("::")
			var uid := parts[0] if parts.size() > 2 else ""
			var typ := parts[1] if parts.size() > 2 else ""
			var path := parts[parts.size() - 1]
			out.append({"uid": uid, "type": typ, "path": path,
				"exists": ResourceLoader.exists(path) or (uid != "" and ResourceUID.text_to_id(uid) != ResourceUID.INVALID_ID and ResourceUID.has_id(ResourceUID.text_to_id(uid)))})
		print(JSON.stringify({"path": p, "deps": out}))
	quit()
