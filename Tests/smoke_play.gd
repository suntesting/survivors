# In-engine check of a run's main moments: shooting, killing, taking an upgrade,
# dodging, using each skill, meeting each enemy, upgrading the skills and dying. Run headless by test-smoke.ps1 and CI, which also fail on
# any ERROR: output, so broken models, animations and effects show up here too:
# --fixed-fps lets it run faster than real time.
#   godot --path . --headless --fixed-fps 60 --script res://Tests/smoke_play.gd -- --save-file=user://smoke-play.json
extends SceneTree

const SAVE_FILE := "user://smoke-play.json"
const SHOTS_WANTED := 3
const CASH_PER_VALUE := 100 # XPManager.CashPerCoinValue
const SKILL_RANKS := 22 # every rank in SkillUpgrades.All
const SOUNDS_WANTED := ["Click", "Shot", "TurretShot", "EnemyHit", "EnemyDeath", "HeavyStep", "Slam",
	"PlayerHurt", "PlayerDeath", "Dodge", "Deploy", "SpikeStab", "Shockwave", "UpgradeOffer", "UpgradeTaken", "RoundLost"]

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
	var sfx := root.get_node("Sfx")
	while not sfx.IsReady:
		await process_frame
	var problem := await _play()
	if problem.is_empty():
		for sound in SOUNDS_WANTED:
			if sfx.TimesPlayed(sound) == 0:
				problem = "never heard the %s sound" % sound
	DirAccess.remove_absolute(SAVE_FILE)
	_finish(problem)


func _play() -> String:
	for text in ["Start", "Choose Stage", "Start Show"]:
		var button := _visible_button(text)
		if button == null:
			return text + " button not found"
		button.pressed.emit()
		await process_frame
	if not root.get_node("RoundManager").IsRoundActive:
		return "Start Show did not start a round"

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

	# Kill a zombie, wait for it to be removed, and pick up what it drops.
	var xp := root.get_node("XPManager")
	var cash_before: int = xp.Cash
	_find("IsDead").Stats.PickupRange = 6.0 # coins can bounce out of the normal reach
	_find("SpawnRadius").SpawnOne()
	var zombie := await _spawn_zombie(_find("IsDead").global_position + Vector3(0, 0, 1.5))
	zombie.TakeDamage(1.0)
	zombie.TakeDamage(99999.0)
	zombie.TakeDamage(99999.0) # a second hit in the same frame must not pay out twice
	await _wait(150)
	if is_instance_valid(zombie):
		return "the dead zombie was not removed"
	if xp.Cash != cash_before + 5 * CASH_PER_VALUE:
		return "a walker should pay $500 once, paid $%d" % (xp.Cash - cash_before)

	# Every upgrade effect, then a real pick through the UI.
	var upgrades := root.get_node("UpgradeManager")
	for id in ["move_speed", "max_health", "damage", "fire_rate", "dodge_cooldown", "heal"]:
		upgrades.emit_signal("UpgradeApplied", id)
	var level: int = xp.Level
	xp.Collect(20 - xp.CurrentXP)
	if xp.Level != level + 1 or not paused:
		return "filling the XP bar did not freeze the game for a choice"
	if _choices().size() != 3:
		return "expected 3 upgrade choices, saw %d" % _choices().size()
	var choice: Button = null
	for i in 50: # a stat upgrade, so that the skill checks below start from scratch
		for button in _choices():
			if not "(rank " in button.text:
				choice = button
		if choice != null:
			break
		await _offer_upgrade()
	if choice == null:
		return "no stat upgrade was offered"
	await _choose(choice)
	if paused:
		return "still paused after choosing an upgrade"

	_tap(KEY_SPACE)
	await _wait(30)

	click.pressed = false
	Input.parse_input_event(click)
	var problem := await _use_skills()
	if problem.is_empty():
		problem = await _meet_enemies()
	if problem.is_empty():
		problem = await _upgrade_skills()
	if not problem.is_empty():
		return problem

	# Dying plays out for a moment, then leads to the summary and the skill tree.
	var round_manager := root.get_node("RoundManager")
	_find("IsDead").Stats.TakeDamage(1e9)
	var died_at: float = round_manager.ElapsedSeconds
	await _wait(10)
	if not round_manager.IsRoundActive:
		return "the round ended before the death animation could play"
	if round_manager.ElapsedSeconds != died_at:
		return "the clock kept running after death, so it could still turn into a win"
	await _wait(120)
	if round_manager.IsRoundActive or not _visible_text().has("YOU'RE ELIMINATED!"):
		return "dying did not show the round summary"
	return _check_summary()


func _check_summary() -> String:
	var text := _visible_text()
	var cash: int = root.get_node("XPManager").Cash
	if _value_of("Prize money", text).replace(",", "") != "$%d" % cash:
		return "the summary shows %s, expected $%d" % [_value_of("Prize money", text), cash]
	if root.get_node("SaveManager").AvailableSkillPoints != 0:
		return "losing a round paid skill points"
	var by_kind := 0
	for kind in ["Walker", "Runner", "Brute"]:
		var kills := int(_value_of("    " + kind, text))
		if kills < 1:
			return "the summary shows no %s killed" % kind
		by_kind += kills
	if int(_value_of("Enemies destroyed", text)) != by_kind:
		return "the kills by kind do not add up to the total"
	if not text.any(func(t): return "Extra Turret x2" in t):
		return "the summary does not list the upgrades taken"

	var next := _visible_button("Continue")
	if next == null or next.disabled:
		return "the summary has no working Continue button"
	next.pressed.emit()
	if _visible_button("Done") == null or _visible_button("Continue") != null:
		return "Continue did not lead to the skill tree"
	return ""


# The text of every visible label, in order.
func _visible_text() -> Array:
	return main.find_children("*", "Label", true, false).filter(
		func(l): return l.is_visible_in_tree()).map(func(l): return l.text)


# The label that comes after this one.
func _value_of(name: String, text: Array) -> String:
	var at := text.find(name)
	return "" if at < 0 else text[at + 1]


func _use_skills() -> String:
	var player := _find("IsDead")
	player.Stats.IncreaseMaxHealth(100000.0)
	_find("SpawnRadius").set_process(false) # only this test's own zombies

	var zombie := await _spawn_zombie(player.global_position + Vector3(2, 0, 0))
	_tap(KEY_R)
	await _wait(15)
	if player.Abilities.CooldownRemaining(2) <= 0.0:
		return "the shockwave did not start its cooldown"
	if zombie.global_position.distance_to(player.global_position) < 3.0:
		return "the shockwave did not push the zombie away"

	_tap(KEY_E)
	await _wait(30)
	var trap := _find_script("SpikeTrap")
	if trap == null:
		return "no spike trap was placed"
	zombie.MoveSpeed = 0.0
	zombie.global_position = trap.global_position
	await _wait(180)
	if is_instance_valid(zombie):
		return "the spike trap did not kill a zombie standing on it"

	_tap(KEY_Q)
	await _wait(30)
	var turret := _find_script("Turret")
	if turret == null:
		return "no turret was placed"
	zombie = await _spawn_zombie(turret.global_position + Vector3(3, 0, 0))
	zombie.MoveSpeed = 0.0
	await _wait(240)
	if turret.ShotsFired == 0 or is_instance_valid(zombie):
		return "the turret fired %d shots and did not kill the zombie" % turret.ShotsFired
	return ""


# Each kind should walk up, hurt the player, and pay out its XP when killed.
func _meet_enemies() -> String:
	_remove_deployables() # they would kill the enemies first
	var player := _find("IsDead")
	var xp := root.get_node("XPManager")
	var kinds := {"walker": [0, 5], "runner": [1, 6], "brute": [2, 30]}
	for name: String in kinds:
		var enemy := await _spawn_zombie(player.global_position + Vector3(0, 0, 4.5), kinds[name][0])
		var health: float = player.Stats.CurrentHealth
		await _wait(150)
		if not is_instance_valid(enemy):
			return "the %s died before it could attack" % name
		if player.Stats.CurrentHealth >= health:
			return "the %s did not reach and hurt the player" % name
		var before: int = xp.Cash
		enemy.TakeDamage(99999.0)
		await _wait(150)
		if xp.Cash != before + kinds[name][1] * CASH_PER_VALUE:
			return "killing the %s paid $%d" % [name, xp.Cash - before]
	return ""


# Takes every skill upgrade through the popup, then checks the skills got better.
func _upgrade_skills() -> String:
	var player := _find("IsDead")
	var weak_push := await _push_brute()

	var taken := 0
	while taken <= SKILL_RANKS:
		await _offer_upgrade()
		var buttons := _choices()
		if buttons.size() != 3:
			return "expected 3 upgrade choices, saw %d" % buttons.size()
		var skills := buttons.filter(func(b): return "(rank " in b.text)
		if skills.is_empty():
			await _choose(buttons[0])
			break
		await _choose(skills[0])
		taken += 1
	if taken != SKILL_RANKS:
		return "expected %d skill upgrades before they ran out, took %d" % [SKILL_RANKS, taken]

	var strong_push := await _push_brute()
	if strong_push < weak_push + 1.5:
		return "the upgraded shockwave moved a brute %.1f m, was %.1f m" % [strong_push, weak_push]
	_remove_deployables()
	for slot in 2:
		await _wait_for_skill(slot)
	_tap(KEY_Q)
	_tap(KEY_E)
	await _wait(5)
	if _find_scripts("Turret").size() != 3:
		return "expected 3 turrets, saw %d" % _find_scripts("Turret").size()
	if _find_script("SpikeTrap").Radius < 2.5:
		return "the spike trap did not get wider"
	if player.Abilities.CooldownRemaining(0) > 14.0:
		return "the turret cooldown did not get shorter"
	return ""


# Opens the popup and waits until its buttons work.
func _offer_upgrade() -> void:
	var upgrades := root.get_node("UpgradeManager")
	var popup: Node = main.find_children("*", "CanvasLayer", true, false).filter(func(n):
		return n.get_script() != null and n.get_script().resource_path.ends_with("/UpgradeChoiceUI.cs"))[0]
	upgrades.BeginForPlayer(_find("IsDead").Stats, popup)
	upgrades.Offer(1)
	await _wait_for_buttons()


# Takes an upgrade. Afterwards, coins picked up in this test no longer open the popup.
func _choose(button: Button) -> void:
	await _wait_for_buttons()
	button.pressed.emit()
	root.get_node("UpgradeManager").StopForRoundEnd()


func _wait_for_buttons() -> void:
	for i in 120:
		await process_frame
		if _choices().all(func(b): return not b.disabled):
			return


# How far the shockwave throws a brute.
func _push_brute() -> float:
	await _wait_for_skill(2)
	var player := _find("IsDead")
	var brute := await _spawn_zombie(player.global_position + Vector3(0, 0, 2), 2)
	brute.MoveSpeed = 0.0
	var from: Vector3 = brute.global_position
	_tap(KEY_R)
	await _wait(45)
	return brute.global_position.distance_to(from)


func _wait_for_skill(slot: int) -> void:
	for i in 60 * 25: # longer than any cooldown, so a stuck one fails the checks instead of hanging
		if _find("IsDead").Abilities.CooldownRemaining(slot) <= 0.0:
			return
		await physics_frame


func _remove_deployables() -> void:
	for skill in ["Turret", "SpikeTrap"]:
		for placed in _find_scripts(skill):
			placed.free()


func _spawn_zombie(at: Vector3, kind := 0) -> Node:
	for old in main.get_tree().get_nodes_in_group("enemies"):
		old.free()
	_find("SpawnRadius").Spawn(kind)
	var zombie := _find("XPReward")
	zombie.global_position = at
	await physics_frame
	return zombie


func _tap(key: Key) -> void:
	for pressed in [true, false]:
		var event := InputEventKey.new()
		event.keycode = key
		event.pressed = pressed
		Input.parse_input_event(event)


func _find_script(name: String) -> Node:
	var found := _find_scripts(name)
	return null if found.is_empty() else found[0]


func _find_scripts(name: String) -> Array[Node]:
	return main.find_children("*", "Node3D", true, false).filter(func(node):
		return node.get_script() != null and node.get_script().resource_path.ends_with("/" + name + ".cs"))


func _wait(frames: int) -> void:
	for i in frames:
		await physics_frame


# The first 3D node that has the given property.
func _find(property: String) -> Node:
	for node in main.find_children("*", "Node3D", true, false):
		if property in node:
			return node
	return null


func _choices() -> Array[Node]:
	return main.find_children("*", "Button", true, false).filter(func(b): return b.is_visible_in_tree())


# The first visible button with this text, or any visible button if empty.
func _visible_button(text: String) -> Button:
	for button: Button in main.find_children("*", "Button", true, false):
		if button.is_visible_in_tree() and (text.is_empty() or button.text.begins_with(text)):
			return button
	return null


func _finish(problem: String) -> void:
	if problem.is_empty():
		print("[smoke_play] OK")
		quit(0)
	else:
		printerr("ERROR: [smoke_play] " + problem)
		quit(1)
