extends SceneTree

func _initialize() -> void:
	change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
	await scene_changed
	var scene := current_scene
	var generate := scene.get_node_or_null("Generate") as Button
	if generate == null:
		push_error("MG-014: missing generation controls")
		quit(1)
		return
	var cancel := scene.get_node("Cancel") as Button
	var status := scene.get_node("Status") as Label
	var progress := scene.get_node("Progress") as ProgressBar
	while generate.disabled:
		await process_frame
	assert(progress.value == 100)
	var revision := scene.get_node("Revision") as Label
	var original := revision.text
	# Stop publication so even a fast worker cannot commit before cancellation.
	scene.set_process(false)
	generate.pressed.emit()
	assert(generate.disabled and not cancel.disabled)
	await process_frame
	scene.get_node("Sites").pressed.emit()
	assert(scene.get_node("Value").text == "Hors localité")
	cancel.pressed.emit()
	scene.set_process(true)
	while generate.disabled:
		await process_frame
	assert(status.text == "Calcul annulé" and revision.text == original)
	assert(cancel.disabled and scene.get_node("Value").text == "Hors localité")
	generate.pressed.emit()
	while generate.disabled:
		await process_frame
	assert(revision.text != original and progress.value == 100)
	print("MG-014 OK")
	quit()
