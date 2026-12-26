# In-engine check that every stage plays without errors: each one is opened from
# the menus, its three enemies are sent at the player, killed and paid for.
# Needs --unlock-all, which opens every stage without changing the save.
#   godot --path . --headless --fixed-fps 60 --script res://Tests/smoke_stages.gd -- --save-file=user://smoke-stages.json --unlock-all
extends SceneTree

const SAVE_FILE := "user://smoke-stages.json"
const STAGES := ["Dead City", "Nightfall Manor", "Scrap Works", "Slime Kingdom", "Area 52", "The Drowned Deep"]

var main: Node


func _initialize() -> void:
	_run()


func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if not args.has("--save-file=" + SAVE_FILE) or not args.has("--unlock-all"):
		_finish("needs --unlock-all and --save-file=" + SAVE_FILE)
		return
	await process_frame
	main = load("res://Main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	var problem := await _press("Start")
	if problem.is_empty():
		problem = await _press("Choose Stage")
	for stage in STAGES:
		if problem.is_empty():
			problem = await _play(stage)
			if not problem.is_empty():
				problem = stage + ": " + problem
	DirAccess.remove_absolute(SAVE_FILE)
	_finish(problem)


func _play(stage: String) -> String:
	for text in [stage, "Start Show"]:
		var missing := await _press(text)
		if not missing.is_empty():
			return missing
	var round_manager := root.get_node("RoundManager")
	if root.get_node("GameModeConfig").CurrentStage != STAGES.find(stage) or not round_manager.IsRoundActive:
		return "the round did not start on this stage"
	root.get_node("UpgradeManager").StopForRoundEnd() # coins must not open the popup here
	var player := _with_property("IsDead")
	var spawner := _with_property("SpawnRadius")
	spawner.set_process(false) # only the enemies below
	player.Stats.IncreaseMaxHealth(1000000.0)
	var problem := await _shoot_everything(spawner)
	if not problem.is_empty():
		return problem
	for kind in 3:
		for i in 3:
			spawner.Spawn(kind)
	if get_nodes_in_group("enemies").size() != 9:
		return "expected 9 enemies, saw %d" % get_nodes_in_group("enemies").size()
	var health: float = player.Stats.CurrentHealth
	await _wait(60 * 14) # long enough to walk in from a gate
	if player.Stats.CurrentHealth >= health:
		return "no enemy managed to hurt a player standing still"

	# Clear the stage, including anything that splits, and pick up the money.
	for i in 5:
		for enemy in get_nodes_in_group("enemies"):
			enemy.TakeDamage(1e9)
		await _wait(5)
	if not get_nodes_in_group("enemies").is_empty():
		return "some enemies could not be killed"
	await _wait(120)
	if root.get_node("XPManager").Cash <= 0:
		return "no money was picked up"

	player.Stats.TakeDamage(1e9)
	await _wait(150)
	if round_manager.IsRoundActive:
		return "the round did not end"
	for text in ["Continue", "Done"]:
		problem = await _press(text)
		if not problem.is_empty():
			return problem
	return ""


# Real bullets must hit each kind of enemy, and anything it splits into.
func _shoot_everything(spawner: Node) -> String:
	var kills: int = root.get_node("RoundManager").Kills
	for kind in 3:
		spawner.Spawn(kind)
		var left := get_nodes_in_group("enemies")
		for round in 2:
			for enemy in left:
				if not await _can_shoot(enemy):
					return "bullets do not hit enemy %d (split: %s)" % [kind, round == 1]
				enemy.TakeDamage(1e9)
			await _wait(5)
			left = get_nodes_in_group("enemies")
	if root.get_node("RoundManager").Kills != kills + 3:
		return "3 enemies counted as %d kills" % (root.get_node("RoundManager").Kills - kills)
	return ""


func _can_shoot(enemy: Node3D) -> bool:
	enemy.set_physics_process(false)
	enemy.global_position = Vector3(0, 0, -4)
	await _wait(3)
	var shot: Node3D = load("res://Scripts/Combat/Projectile.cs").new()
	shot.Direction = Vector3.FORWARD
	shot.Damage = 1.0
	enemy.get_parent().add_child(shot)
	shot.global_position = Vector3(0, 0.9, -1.5)
	var health: float = enemy.CurrentHealth
	await _wait(20)
	return enemy.CurrentHealth < health


# Presses a button once it is there and enabled.
func _press(text: String) -> String:
	for i in 180:
		for button: Button in main.find_children("*", "Button", true, false):
			if button.is_visible_in_tree() and not button.disabled and button.text.begins_with(text):
				button.pressed.emit()
				await process_frame
				return ""
		await process_frame
	return "no working button called " + text


func _with_property(property: String) -> Node:
	for node in main.find_children("*", "Node3D", true, false):
		if property in node and not node.is_queued_for_deletion():
			return node
	return null


func _wait(frames: int) -> void:
	for i in frames:
		await physics_frame


func _finish(problem: String) -> void:
	if problem.is_empty():
		print("[smoke_stages] OK")
		quit(0)
	else:
		printerr("ERROR: [smoke_stages] " + problem)
		quit(1)
