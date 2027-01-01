extends SceneTree
# Presses the arrows of a controller on every button of every menu page, and tells about moves that make no sense:
# left or right that end in another row of the same panel, up or down that skip a row, and buttons nobody can get to.
# Run it with Godot from the folder of the game:
#
#     godot --path game --script ../tools/check_menus.gd
#
# It does not open the network page, unless "-- network" comes after that. It changes no settings.

const ARROWS = [JOY_BUTTON_DPAD_LEFT, JOY_BUTTON_DPAD_UP, JOY_BUTTON_DPAD_RIGHT, JOY_BUTTON_DPAD_DOWN]
const NAMES = ["left", "up", "right", "down"]
const PAGES = ["GameSettings", "RulesSettings", "MapSettings", "PlayerSettings", "WeaponSettings", "KeySettings", "SoundSettings", "Credits", "Replays"]

var problems = 0


func _initialize():
	await create_timer(0.5).timeout
	change_scene_to_file("res://menu.tscn")
	await create_timer(1.5).timeout
	await check("Main menu")
	for page in PAGES + (["NetworkGame"] if "network" in OS.get_cmdline_user_args() else []):
		current_scene.get_node("%" + page).pressed.emit()
		await create_timer(0.5).timeout
		await check(page)
		await press(JOY_BUTTON_B)
		await create_timer(0.3).timeout
	change_scene_to_file("res://main.tscn")
	await create_timer(1.5).timeout
	var escape = InputEventKey.new()
	escape.physical_keycode = KEY_ESCAPE
	escape.keycode = KEY_ESCAPE
	escape.pressed = true
	Input.parse_input_event(escape)
	await create_timer(0.3).timeout
	await check("Pause menu")
	print("Menus checked, problems: ", problems)
	quit(1 if problems > 0 else 0)


func check(page):
	var start = root.gui_get_focus_owner()
	var controls = find_controls(root)
	var leads_to = {}
	for from in controls:
		leads_to[from] = []
		for side in 4:
			from.grab_focus()
			if from is LineEdit:
				from.unedit() # Like when a controller goes there.
			var before = value_of(from)
			await press(ARROWS[side])
			var to = root.gui_get_focus_owner()
			if value_of(from) != before:
				tell(page, from, side, to, "changes the value")
			if to == null or to == from or from is RichTextLabel:
				continue
			leads_to[from].append(to)
			if side % 2 == 0 and overlap(from, to, 1) <= 0 and panel_of(from) == panel_of(to):
				tell(page, from, side, to, "another row")
			elif side % 2 == 1:
				for other in controls:
					if panel_of(other) == panel_of(from) and is_between(from, other, to, side):
						tell(page, from, side, to, "skips " + name_of(other))
						break
	var reached = [start]
	for control in reached:
		for next in leads_to.get(control, []):
			if not next in reached:
				reached.append(next)
	for control in controls:
		if not control in reached:
			problems += 1
			print(page, ": nobody can get to ", name_of(control))
	print(page, ": ", controls.size(), " controls, starts at ", name_of(start) if start else "nothing")
	if start:
		start.grab_focus()


func press(button):
	for is_pressed in [true, false]:
		var event = InputEventJoypadButton.new()
		event.button_index = button
		event.pressed = is_pressed
		Input.parse_input_event(event)
		await process_frame


func tell(page, from, side, to, problem):
	problems += 1
	print(page, ": ", name_of(from), " ", NAMES[side], " -> ", name_of(to), " (", problem, ")")


func value_of(control):
	return control.value if control is Range else control.get_parent().value if control.get_parent() is SpinBox else 0


func find_controls(node):
	var found = []
	for child in node.get_children(true):
		if child is Control and child.is_visible_in_tree() and child.focus_mode == Control.FOCUS_ALL and not (child is BaseButton and child.disabled):
			found.append(child)
		found += find_controls(child)
	return found


func is_between(from, other, to, side):
	var lower = side == 3
	var y = other.get_global_rect().get_center().y
	return (overlap(from, other, 0) > 0 and overlap(from, other, 1) <= 0 and overlap(to, other, 1) <= 0
			and (y > from.get_global_rect().get_center().y) == lower and (y < to.get_global_rect().get_center().y) == lower)


func overlap(one, other, axis):
	var a = one.get_global_rect()
	var b = other.get_global_rect()
	return minf(a.end[axis], b.end[axis]) - maxf(a.position[axis], b.position[axis])


func panel_of(control):
	var parent = control.get_parent()
	while parent != null and not parent is PanelContainer:
		parent = parent.get_parent()
	return parent


func name_of(control):
	return "%s (%s)" % [control.text if control is Button and control.text != "" else control.name, control.get_parent().name]
