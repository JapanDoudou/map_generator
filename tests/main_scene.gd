extends SceneTree

func _initialize() -> void:
	var scene_path: String = ProjectSettings.get_setting("application/run/main_scene", "")
	if change_scene_to_file(scene_path) != OK:
		push_error("MG-004: cannot load " + scene_path)
		quit(1)
		return

	await scene_changed
	var scene := current_scene
	if not scene is Label or scene.name != &"Main":
		push_error("MG-004: expected Main (Label), got %s (%s)" % [scene.name, scene.get_class()])
		quit(1)
		return
	if scene.text != "Map Generator":
		push_error("MG-004: unexpected label after _Ready(): " + scene.text)
		quit(1)
		return

	print("MG-004: Main (Label) ready")
	quit()
