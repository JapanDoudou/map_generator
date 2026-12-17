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
	print("GRAPH ",scene.get_meta("graph"))
	print("MG-030 OK")
	quit()
