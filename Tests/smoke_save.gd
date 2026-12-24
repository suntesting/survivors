# In-engine check that progress survives a restart. Needs two launches sharing a
# throwaway save file, so the player's real save is never touched:
#   godot --path . --headless --script res://Tests/smoke_save.gd -- --save-file=user://smoke-save.json --round-seconds=2 --phase=play
#   (same again with --phase=reload)
extends SceneTree

const SAVE_FILE := "user://smoke-save.json"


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
	else:
		problem = await _reload()
		DirAccess.remove_absolute(SAVE_FILE)
	_finish(problem)


# Earn XP, let the round time out, then buy one rank of Vitality through the UI.
func _play() -> String:
	var save := root.get_node("SaveManager")
	if save.AvailableSkillPoints != 0 or save.LifetimeXPEarned != 0:
		DirAccess.remove_absolute(SAVE_FILE)
		return "found a leftover test save; removed it, run again"
	var main := await _open_main()
	_press(main, "Start Run")
	root.get_node("XPManager").AddXP(50)
	var round_manager := root.get_node("RoundManager")
	for i in 600:
		await physics_frame
		if not round_manager.IsRoundActive:
			break
	if round_manager.IsRoundActive:
		return "round did not end"
	if save.AvailableSkillPoints != 5:
		return "expected 5 skill points from 50 XP, got %d" % save.AvailableSkillPoints
	var text := main.find_children("*", "Label", true, false).filter(
		func(l): return l.is_visible_in_tree()).map(func(l): return l.text)
	if not text.has("You survived!") or not text.has("+5 (5 to spend)"):
		return "the summary does not show a win worth 5 skill points: %s" % [text]
	_press(main, "Continue")
	_press(main, "+") # first node in the list is Vitality
	return _check(save)


# A fresh process must see the same points, and the bonus must reach the HUD.
func _reload() -> String:
	var problem := _check(root.get_node("SaveManager"))
	if not problem.is_empty():
		return problem
	var main := await _open_main()
	_press(main, "Start Run")
	await process_frame
	for label: Label in main.find_children("*", "Label", true, false):
		if label.text == "HP: 115 / 115":
			return ""
	return "HUD does not show the Vitality bonus (HP: 115 / 115)"


func _check(save: Node) -> String:
	if save.AvailableSkillPoints != 4 or save.GetRank("vitality") != 1 or save.LifetimeXPEarned != 50:
		return "expected 4 points, Vitality 1, 50 XP; got %d, %d, %d" % [
			save.AvailableSkillPoints, save.GetRank("vitality"), save.LifetimeXPEarned]
	return ""


func _open_main() -> Node:
	var main: Node = load("res://Main.tscn").instantiate()
	root.add_child(main)
	await process_frame
	return main


func _press(main: Node, text: String) -> void:
	for button: Button in main.find_children("*", "Button", true, false):
		if button.text == text:
			button.pressed.emit()
			return
	printerr("ERROR: [smoke_save] no button named " + text)


func _finish(problem: String) -> void:
	if problem.is_empty():
		print("[smoke_save] OK")
		quit(0)
	else:
		printerr("ERROR: [smoke_save] " + problem)
		quit(1)
