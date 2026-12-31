extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var info := editor.find_child("Inspect") as Label
    var view := editor.find_child("MapView") as TextureRect
    editor.find_child("Entities").button_pressed = true
    var image := view.get("Pixels") as Image
    var city := -1
    for y in range(380, 400):
        for x in range(415, 435):
            if image.get_pixel(x, y).to_html(false) == "ff41a6":
                city = y * image.get_width() + x
    if city < 0:
        quit(1)
        return
    editor.find_child("Network").button_pressed = true
    view.call("FocusTile", city)
    print(info.text)
    if not info.text.contains("Ville 1 « ") or not info.text.contains("Territoire "):
        quit(1)
        return
    var name := info.text.get_slice("« ", 1).get_slice(" »", 0)
    if name.is_empty() or info.text.count("« ") != 2:
        quit(1)
        return
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    editor.find_child("Entities").button_pressed = true
    editor.find_child("FocusHouse").pressed.emit()
    print(info.text)
    if not info.text.contains("city-1 « " + name + " »"):
        quit(1)
        return
    var identity := info.text
    var folder := OS.get_user_data_dir().path_join("names-" + str(OS.get_process_id()) + "-" + str(Time.get_ticks_usec()))
    editor.set("TreeSaveDirectory", folder)
    view.call("FocusTile", 918 * 1024 + 809)
    var point := (view.size / 2 - view.position) / view.scale
    view.call("TreeActionAt", point, false)
    while editor.find_child("Generate").disabled:
        await process_frame
    var saved := DirAccess.get_files_at(folder)
    for file in saved:
        DirAccess.remove_absolute(folder.path_join(file))
    DirAccess.remove_absolute(folder)
    view.call("FocusTile", city)
    if saved.size() != 1 or info.text != identity:
        quit(1)
        return
    print("MG-129 OK")
    quit()
