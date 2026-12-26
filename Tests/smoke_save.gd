# In-engine check that progress survives a restart, and that a save from before
# classes existed is converted. Needs three launches sharing a
# throwaway save file, so the player's real save is never touched:
#   godot --path . --headless --script res://Tests/smoke_save.gd -- --save-file=user://smoke-save.json --round-seconds=2 --phase=play
#   (same again with --phase=reload, then --phase=upgrade)
extends SceneTree

const SAVE_FILE := "user://smoke-save.json"
const BACKUP := SAVE_FILE + ".v1-backup"
const OLD_SAVE := "{\"AvailableSkillPoints\":85,\"LifetimeXPEarned\":900,\"NodeRanks\":{\"vitality\":3,\"scholar\":1}}"


func _initialize() -> void:
	_run()


func _run() -> void:
	var args := OS.get_cmdline_user_args()
	if not args.has("--save-file=" + SAVE_FILE):
		_finish("refusing to run without --save-file=" + SAVE_FILE)
		return
	await process_frame # autoloads only load the save once the tree is running
	var problem: String
	if args.has("--phase=play"):
		problem = await _play()
	elif args.has("--phase=reload"):
		problem = await _reload()
		var file := FileAccess.open(SAVE_FILE, FileAccess.WRITE)
		file.store_string(OLD_SAVE)
		file.close()
	else:
		problem = _upgraded()
		DirAccess.remove_absolute(SAVE_FILE)
		DirAccess.remove_absolute(BACKUP)
	_finish(problem)


# Survive a short round, then buy one rank of Vitality through the UI.
func _play() -> String:
	var save := root.get_node("SaveManager")
	if save.AvailableSkillPoints != 0 or save.PointsInvested != 0:
		DirAccess.remove_absolute(SAVE_FILE)
		return "found a leftover test save; removed it, run again"
	var main := await _open_main()
	await _start_round(main)
	var round_manager := root.get_node("RoundManager")
	for i in 600:
		await physics_frame
		if not round_manager.IsRoundActive:
			break
	if round_manager.IsRoundActive:
		return "round did not end"
	if save.AvailableSkillPoints != 5:
		return "expected 5 skill points for a win, got %d" % save.AvailableSkillPoints
	var text := main.find_children("*", "Label", true, false).filter(
		func(l): return l.is_visible_in_tree()).map(func(l): return l.text)
	if not text.has("YOU SURVIVED!") or not text.has("+5 (5 to spend)"):
		return "the summary does not show a win worth 5 skill points: %s" % [text]
	await _press(main, "Continue")
	await process_frame
	await _press(main, "Vitality")
	return _check(save)


# A fresh process must see the same points, and the bonus must reach the HUD.
func _reload() -> String:
	var problem := _check(root.get_node("SaveManager"))
	if not problem.is_empty():
		return problem
	var main := await _open_main()
	await _start_round(main)
	await process_frame
	for label: Label in main.find_children("*", "Label", true, false):
		if label.text == "HP: 115 / 115":
			return ""
	return "HUD does not show the Vitality bonus (HP: 115 / 115)"


# Bought ranks move to the Soldier, unspent points do not, and the old file is kept.
func _upgraded() -> String:
	var save := root.get_node("SaveManager")
	if save.AvailableSkillPoints != 0 or save.GetRank("vitality") != 3 or save.PointsInvested != 5:
		return "the old save became %d points, Vitality %d, %d invested" % [
			save.AvailableSkillPoints, save.GetRank("vitality"), save.PointsInvested]
	if FileAccess.get_file_as_string(BACKUP) != OLD_SAVE:
		return "the old save was not backed up"
	return ""


func _check(save: Node) -> String:
	if save.AvailableSkillPoints != 4 or save.GetRank("vitality") != 1:
		return "expected 4 points and Vitality 1; got %d and %d" % [save.AvailableSkillPoints, save.GetRank("vitality")]
	if not FileAccess.get_file_as_string(SAVE_FILE).contains("Zombies"):
		return "the win on the first stage was not saved"
	return ""


func _open_main() -> Node:
	var main: Node = load("res://Main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	return main


func _start_round(main: Node) -> void:
	for text in ["Start", "Choose Stage", "Start Show"]:
		await _press(main, text)
		await process_frame


# Presses a button once it is there and enabled.
func _press(main: Node, text: String) -> void:
	for i in 180:
		for button: Button in main.find_children("*", "Button", true, false):
			if button.is_visible_in_tree() and not button.disabled and button.text.begins_with(text):
				button.pressed.emit()
				return
		await process_frame
	printerr("ERROR: [smoke_save] no button named " + text)


func _finish(problem: String) -> void:
	if problem.is_empty():
		print("[smoke_save] OK")
		quit(0)
	else:
		printerr("ERROR: [smoke_save] " + problem)
		quit(1)
