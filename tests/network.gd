extends SceneTree

func _initialize():
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var scene := current_scene
	while scene.get_node("Generate").disabled:
		await process_frame
	var toggle := scene.get_node_or_null("Candidates") as Button
	if not toggle or not scene.has_meta("graph"):
		push_error("MG-030 missing network")
		quit(1)
		return
	if not scene.get_node("MapView").has_node("V3"):
		push_error("MG-030 missing map labels")
		quit(1)
		return
	toggle.pressed.emit()
	assert(toggle.text.contains("Voir"))
	scene.get_node("Terrain").pressed.emit()
	assert(not scene.get_node("MapView/V3").visible)
	scene.get_node("Composite").pressed.emit()
	assert(scene.get_node("Costs").text.contains("V2"))
	var click := InputEventMouseButton.new()
	click.button_index = MOUSE_BUTTON_LEFT
	click.pressed = true
	for gate in [Vector2(75,320),Vector2(56,300),Vector2(456,308),Vector2(336,248),Vector2(375,248),Vector2(144,298)]:
		click.position = (gate + Vector2(0.5,0.5))*1.25
		scene.get_node("MapView").gui_input.emit(click)
		if scene.get_node("Value").text != "Porte":
			push_error("MG-084 missing gate " + str(gate))
			quit(1)
			return
		scene.get_node("Placement").pressed.emit()
		assert(scene.get_node("Value").text == "Porte")
		scene.get_node("Composite").pressed.emit()
	var graph = JSON.parse_string(scene.get_meta("graph"))
	for line in graph.Lines:
		var expected := "Chemin" if line.Kind == 2 else "Route"
		var found := false
		for point in line.Path.Axis:
			click.position = Vector2(point.X+0.5,point.Y+0.5)*1.25
			scene.get_node("MapView").gui_input.emit(click)
			if scene.get_node("Value").text == expected:
				scene.get_node("Placement").pressed.emit()
				assert(scene.get_node("Value").text == expected)
				assert(not toggle.disabled)
				scene.get_node("Composite").pressed.emit()
				found = true
				break
		assert(found)
	print("GRAPH ",scene.get_meta("graph"))
	print("MG-030 OK")
	quit()
