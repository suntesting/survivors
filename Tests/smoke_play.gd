# In-engine check of a run's main moments: shooting, killing, taking an upgrade,
# dodging and dying. Run headless by test-smoke.ps1 and CI, which also fail on
# any ERROR: output, so broken models, animations and effects show up here too:
#   godot --path . --headless --script res://Tests/smoke_play.gd -- --save-file=user://smoke-play.json
extends SceneTree

const SAVE_FILE := "user://smoke-play.json"
const SHOTS_WANTED := 3

var main: Node


func _initialize() -> void:
	_run()


func _run() -> void:
	if not OS.get_cmdline_user_args().has("--save-file=" + SAVE_FILE):
		_finish("refusing to run without --save-file=" + SAVE_FILE)
		return
	await process_frame
	main = load("res://Main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	var problem := await _play()
	DirAccess.remove_absolute(SAVE_FILE)
	_finish(problem)


func _play() -> String:
	var start := _visible_button("Start Run")
	if start == null:
		return "Start Run button not found"
	start.pressed.emit()

	var click := InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_LEFT
	click.pressed = true
	Input.parse_input_event(click)

	# Projectiles are the only Area3D nodes in the game; ids count each one once.
	var shots := {}
	for i in 120: # 2 seconds; the fire cooldown is 0.35s
		await physics_frame
		for area in main.find_children("*", "Area3D", true, false):
			shots[area.get_instance_id()] = true
	if shots.size() < SHOTS_WANTED:
		return "expected %d shots, saw %d" % [SHOTS_WANTED, shots.size()]

	# Kill a zombie, and wait for it to be removed.
	var xp := root.get_node("XPManager")
	var xp_before: int = xp.SharedRoundXP
	_find("SpawnRadius").SpawnOne()
	var zombie := _find("XPReward")
	zombie.TakeDamage(1.0)
	zombie.TakeDamage(99999.0)
	zombie.TakeDamage(99999.0) # a second hit in the same frame must not pay out twice
	if xp.SharedRoundXP != xp_before + 5:
		return "a kill should give 5 XP, gave %d" % (xp.SharedRoundXP - xp_before)
	await _wait(10)
	if is_instance_valid(zombie):
		return "the dead zombie was not removed"

	# Every upgrade effect, then a real pick through the UI.
	var upgrades := root.get_node("UpgradeManager")
	for id in ["move_speed", "max_health", "damage", "fire_rate", "dodge_cooldown", "heal"]:
		upgrades.emit_signal("UpgradeApplied", id)
	upgrades.OnTimerTimeout()
	if not paused:
		return "the upgrade choice did not pause the game"
	var choice := _visible_button("")
	if choice == null:
		return "no upgrade choices shown"
	choice.pressed.emit()
	if paused:
		return "still paused after choosing an upgrade"

	var space := InputEventKey.new()
	space.keycode = KEY_SPACE
	space.pressed = true
	Input.parse_input_event(space)
	await _wait(30)

	# Dying plays out for a moment, then returns to the skill tree.
	var round_manager := root.get_node("RoundManager")
	_find("IsDead").Stats.TakeDamage(99999.0)
	await _wait(10)
	if not round_manager.IsRoundActive:
		return "the round ended before the death animation could play"
	await _wait(120)
	if round_manager.IsRoundActive or _visible_button("Start Run") == null:
		return "dying did not return to the skill tree"
	return ""


func _wait(frames: int) -> void:
	for i in frames:
		await physics_frame


# The first 3D node that has the given property.
func _find(property: String) -> Node:
	for node in main.find_children("*", "Node3D", true, false):
		if property in node:
			return node
	return null


# The first visible button with this text, or any visible button if empty.
func _visible_button(text: String) -> Button:
	for button: Button in main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and (text.is_empty() or button.text == text):
			return button
	return null


func _finish(problem: String) -> void:
	if problem.is_empty():
		print("[smoke_play] OK")
		quit(0)
	else:
		printerr("ERROR: [smoke_play] " + problem)
		quit(1)
