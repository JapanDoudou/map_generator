extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var status := editor.find_child("Status") as Label
    print(status.text)
    if "--invalid" in OS.get_cmdline_user_args():
        if status.text.contains("Progression"):
            print("MG-117 invalid")
            quit()
        else:
            quit(1)
        return
    var display := editor.find_child("ClimateView") as OptionButton
    display.select(4)
    display.item_selected.emit(4)
    var view := editor.find_child("MapView") as TextureRect
    var info := editor.find_child("Inspect") as Label
    view.call("FocusTile", 162 * 1024 + 871)
    print(info.text)
    if not info.text.contains("Départ"):
        quit(1)
        return
    view.call("FocusTile", 163 * 1024 + 871)
    print(info.text)
    if not info.text.contains("Territoire protégé") or not info.text.contains("crypte OU conseil"):
        quit(1)
        return
    if "--combined" in OS.get_cmdline_user_args():
        if not info.text.contains("Passage") or not info.text.contains("phare (city-1) ET cave"):
            quit(1)
            return
    if DisplayServer.get_name() != "headless":
        await process_frame
        editor.find_child("Scroll").ensure_control_visible(editor.find_child("ClimateLegend"))
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    print("MG-117 OK")
    quit()
