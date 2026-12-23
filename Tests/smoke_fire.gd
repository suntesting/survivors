# In-engine check: starts a run, holds left click, and confirms shots are fired.
# Run headless by test-smoke.ps1 and CI, which also fail on any ERROR: output:
#   godot --path . --headless --script res://Tests/smoke_fire.gd
extends SceneTree

const MAX_PHYSICS_FRAMES := 120 # 2 seconds; the fire cooldown is 0.35s
const SHOTS_WANTED := 3


func _initialize() -> void:
	_run()


func _run() -> void:
	var main: Node = load("res://Main.tscn").instantiate()
	root.add_child(main)
	await process_frame

	var start: Button = null
	for button: Button in main.find_children("*", "Button", true, false):
		if button.text == "Start Run":
			start = button
	if start == null:
		_finish("Start Run button not found")
		return
	start.pressed.emit()

	var click := InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_LEFT
	click.pressed = true
	Input.parse_input_event(click)

	# Projectiles are the only Area3D nodes in the game; ids count each one once.
	var shots := {}
	for i in MAX_PHYSICS_FRAMES:
		await physics_frame
		for area in main.find_children("*", "Area3D", true, false):
			shots[area.get_instance_id()] = true
		if shots.size() >= SHOTS_WANTED:
			break

	if shots.size() < SHOTS_WANTED:
		_finish("expected %d shots, saw %d" % [SHOTS_WANTED, shots.size()])
	else:
		_finish("")


func _finish(problem: String) -> void:
	if problem.is_empty():
		print("[smoke_fire] OK")
		quit(0)
	else:
		printerr("ERROR: [smoke_fire] " + problem)
		quit(1)
