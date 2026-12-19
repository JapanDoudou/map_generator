extends SceneTree

func _initialize() -> void:
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var tab := current_scene.get_node_or_null("Placement") as Button
	if tab == null:
		push_error("MG-019: missing placement view")
		quit(1)
		return
	while current_scene.get_node("Generate").disabled:
		await process_frame
	tab.pressed.emit()
	if not current_scene.get_node("RoadSummary").visible or current_scene.get_node("Value").text != "Pont":
		push_error("MG-085 missing placement bridge")
		quit(1)
		return
	var view := current_scene.get_node("MapView")
	var click := InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_LEFT
	click.pressed = true
	click.position = Vector2(320,600)
	view.gui_input.emit(click)
	var value := current_scene.get_node("Value")
	assert(value.text == "Eau")
	click.position = Vector2(1,1)
	view.gui_input.emit(click)
	assert(value.text == "Bord de carte")
	current_scene.get_node("Composite").pressed.emit()
	assert(value.text != "Bord de carte")
	print("MG-019 OK")
	quit()
