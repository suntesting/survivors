# Takes a burst of screenshots, to spot flicker, z-fighting, popping and bad
# animation. Needs a window, so don't add --headless.
#   godot --path . --script res://Tests/capture.gd -- --save-file=user://capture.json --out=C:/some/folder
#     --click="START,CHOOSE"   press these buttons in order first (text, any case)
#     --wait=2.0               seconds to wait before the first picture
#     --frames=8 --every=0.12  how many pictures, and the seconds between them
#     --spawn=20               put this many enemies in the round first
#     --keys=Q,E               tap these keys before the pictures
extends SceneTree


func _initialize() -> void:
	_run()


func _run() -> void:
	if _option("save-file", "").is_empty() or _option("out", "").is_empty():
		printerr("ERROR: [capture] needs --save-file= and --out=")
		quit(1)
		return
	await process_frame
	var main: Node = load("res://Main.tscn").instantiate()
	root.add_child(main)
	await create_timer(1.5).timeout
	for text in _option("click", "").split(",", false):
		if not _press(main, text.strip_edges()):
			printerr("ERROR: [capture] no visible button called " + text)
			quit(1)
			return
		await create_timer(0.4).timeout
	var spawner := _with_property(main, "SpawnRadius")
	if spawner != null:
		for i in int(_option("spawn", "0")):
			spawner.Spawn(i % 3)
	for key in _option("keys", "").split(",", false):
		for pressed in [true, false]:
			var event := InputEventKey.new()
			event.keycode = OS.find_keycode_from_string(key)
			event.pressed = pressed
			Input.parse_input_event(event)
	await create_timer(float(_option("wait", "1.0"))).timeout
	DirAccess.make_dir_recursive_absolute(_option("out", ""))
	for i in int(_option("frames", "8")):
		await RenderingServer.frame_post_draw
		root.get_texture().get_image().save_png("%s/frame_%02d.png" % [_option("out", ""), i])
		await create_timer(float(_option("every", "0.12"))).timeout
	print("[capture] done, %d fps" % Engine.get_frames_per_second())
	quit(0)


func _press(main: Node, text: String) -> bool:
	for button: Button in main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and not button.disabled and button.text.to_lower().begins_with(text.to_lower()):
			button.pressed.emit()
			return true
	return false


func _with_property(main: Node, property: String) -> Node:
	for node in main.find_children("*", "Node3D", true, false):
		if property in node:
			return node
	return null


func _option(name: String, fallback: String) -> String:
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--" + name + "="):
			return arg.substr(name.length() + 3)
	return fallback
