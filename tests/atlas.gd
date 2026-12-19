extends SceneTree

func mouse(view: Control, button: MouseButton, pos: Vector2) -> void:
	var event := InputEventMouseButton.new()
	event.button_index = button
	event.position = pos
	event.pressed = true
	view.gui_input.emit(event)

func _initialize() -> void:
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var view := current_scene.get_node_or_null("MapView") as Control
	if view == null:
		push_error("MG-013: missing map viewport")
		quit(1)
		return
	var coords := current_scene.get_node("Coordinates") as Label
	var value := current_scene.get_node("Value") as Label
	while coords.text.is_empty():
		await process_frame
	var city := Vector2(110.5, 220.5) * 1.25
	mouse(view, MOUSE_BUTTON_LEFT, city)
	assert(coords.text == "X 110   Y 220")
	mouse(view, MOUSE_BUTTON_WHEEL_UP, city)
	var motion := InputEventMouseMotion.new()
	motion.button_mask = MOUSE_BUTTON_MASK_LEFT
	motion.relative = Vector2(-30, -40)
	view.gui_input.emit(motion)
	mouse(view, MOUSE_BUTTON_LEFT, city + motion.relative)
	current_scene.get_node("Terrain").pressed.emit()
	assert(coords.text == "X 110   Y 220" and value.text == "Plaine")
	current_scene.get_node("Sites").pressed.emit()
	assert(coords.text == "X 110   Y 220" and value.text == "Hors localité")
	current_scene.get_node("Elevation").pressed.emit()
	assert(value.text.ends_with(" m"))
	current_scene.get_node("Reset").pressed.emit()
	mouse(view, MOUSE_BUTTON_LEFT, Vector2(56.5,320.5)*1.25)
	current_scene.get_node("Sites").pressed.emit()
	assert(coords.text == "X 56   Y 320" and value.text == "Ville 1")
	mouse(view, MOUSE_BUTTON_LEFT, Vector2(320,600))
	current_scene.get_node("Terrain").pressed.emit()
	assert(value.text == "Mer")
	print("MG-013 OK")
	quit()
