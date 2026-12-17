extends SceneTree

func _initialize():
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var scene := current_scene
	while scene.get_node("Generate").disabled:
		await process_frame
	var summary := scene.get_node_or_null("RoadSummary") as Label
	if not summary or not summary.text.contains("1 pont") or not summary.text.contains("3 tuiles"):
		push_error("MG-024 missing road summary")
		quit(1)
		return
	if scene.get_node("Value").text != "Pont":
		push_error("MG-024 bridge selection")
		quit(1)
		return
	scene.get_node("Terrain").pressed.emit()
	assert(scene.get_node("Value").text == "Rivière")
	assert(not summary.visible)
	scene.get_node("Composite").pressed.emit()
	assert(summary.visible)
	print("MG-024 OK")
	quit()
