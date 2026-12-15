extends SceneTree
## Re-save a resource in another format or place, unchanged in content.
## godot --headless --path . --script res://Pipeline/resave_resource.gd -- res://in.scn res://out.tscn
## Used to move binary scenes whose dependencies are stored by path only: save as text, let
## move_assets.py rewrite the text, then save back to binary. Ext-resource UIDs are added where known.

func _init() -> void:
	var args := OS.get_cmdline_user_args()
	if args.size() != 2:
		printerr("usage: -- res://in res://out")
		quit(2)
		return
	var res := ResourceLoader.load(args[0], "", ResourceLoader.CACHE_MODE_IGNORE)
	if res == null:
		printerr("cannot load ", args[0])
		quit(1)
		return
	var err := ResourceSaver.save(res, args[1])
	if err != OK:
		printerr("save failed ", error_string(err))
		quit(1)
		return
	print("saved ", args[0], " -> ", args[1])
	quit(0)
