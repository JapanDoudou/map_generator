extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var display := editor.find_child("ClimateView") as OptionButton
    display.select(4)
    display.item_selected.emit(4)
    var legend := editor.find_child("ClimateLegend") as Label
    print(legend.text)
    if not legend.text.contains("territoires"):
        quit(1)
        return
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var info := editor.find_child("Inspect") as Label
    view.call("FocusTile", 0)
    assert(not info.text.contains("Territoire"))
    var target := -1
    for y in range(0, image.get_height(), 16):
        for x in range(0, image.get_width(), 16):
            var index := y * image.get_width() + x
            view.call("FocusTile", index)
            if info.text.contains("Difficulté 3/3") and info.text.contains("Biome"):
                target = index
                break
        if target >= 0:
            break
    print(info.text)
    if target < 0 or not info.text.contains("Territoire ") or not info.text.contains("Sans prérequis"):
        quit(1)
        return
    assert(info.text.contains("Voisins") and info.text.contains("Région"))
    if DisplayServer.get_name() != "headless":
        await process_frame
        editor.find_child("Scroll").ensure_control_visible(legend)
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-116 OK")
    quit()
