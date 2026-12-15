extends RefCounted
## Output guard for Godot-side pipeline tools (same rules as Pipeline/asset_paths.py guard_output).
## const Guard = preload("res://Pipeline/output_guard.gd")
## var path := Guard.check("res://Assets/Characters/Nigel/Animations/Cinematic/N64Nigel.scn")
## Returns "" (and prints why) when the write is refused.

static func allow_overwrite() -> bool:
	return "--allow-overwrite" in OS.get_cmdline_user_args()


static func check(res_path: String) -> String:
	if not res_path.begins_with("res://"):
		printerr("refusing non-res:// output: ", res_path)
		return ""
	var rel := res_path.trim_prefix("res://")
	if rel.begins_with("SourceAssets/"):
		printerr("refusing to write into SourceAssets: ", rel)
		return ""
	if not (rel.begins_with("Assets/") or rel.begins_with("artifacts/")):
		printerr("refusing to write outside Assets/ and artifacts/: ", rel)
		return ""
	if rel.begins_with("Assets/") and FileAccess.file_exists(res_path) and not allow_overwrite():
		printerr(rel, " exists; pass --allow-overwrite (after --) to replace it")
		return ""
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(res_path.get_base_dir()))
	return res_path
