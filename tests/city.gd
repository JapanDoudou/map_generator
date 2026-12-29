extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var city := current_scene.get_node_or_null("City")
    if not city:
        push_error("MG-100 missing city scene")
        quit(1)
        return
    var world := current_scene.get_node("Generation")
    while world.find_child("Generate").disabled:
        await process_frame
    current_scene.find_child("OpenCity").pressed.emit()
    assert(city.visible and not world.visible)
    var generate := city.find_child("CreateCity") as Button
    var view := city.find_child("CityMap") as TextureRect
    var side := city.find_child("CitySide") as SpinBox
    while generate.disabled:
        await process_frame
    assert(side.value == 64)
    city.find_child("Advanced").button_pressed = true
    assert(city.find_child("Slope").is_visible_in_tree())
    city.find_child("Advanced").button_pressed = false
    city.find_child("ProfileName").text = "../invalid"
    city.find_child("SaveCity").pressed.emit()
    assert(city.find_child("CityStatus").text.contains("nom personnel"))
    side.value = 48
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    var data := (view.get("Pixels") as Image).get_data()
    assert(data.size() == 48 * 48 * 3)
    view.call("ZoomIn")
    assert(view.scale.x > 1)
    city.find_child("ResetCity").pressed.emit()
    assert(view.scale.x == 1)
    var key := "Test-" + str(OS.get_process_id()) + "-" + str(Time.get_ticks_usec())
    city.find_child("ProfileName").text = key
    city.find_child("SaveCity").pressed.emit()
    var path := "user://cities/" + key + ".json"
    assert(FileAccess.file_exists(path))
    var saved = JSON.parse_string(FileAccess.get_file_as_string(path))
    assert(saved.side == 48 and saved.version == 1)
    assert(not saved.has("seed") and not saved.has("gates") and not saved.has("relief"))
    side.value = 80
    city.find_child("LoadCity").pressed.emit()
    DirAccess.remove_absolute(ProjectSettings.globalize_path(path))
    assert(side.value == 48)
    while generate.disabled:
        await process_frame
    assert((view.get("Pixels") as Image).get_data() == data)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    city.find_child("BackWorld").pressed.emit()
    assert(world.visible and not city.visible)
    print("MG-100 OK")
    quit()
