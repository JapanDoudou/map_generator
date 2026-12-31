extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var legend := editor.find_child("NetworkLegend") as Label
    print(legend.text)
    if not legend.text.contains("1 donjon"):
        quit(1)
        return
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var target := -1
    for y in image.get_height():
        for x in image.get_width():
            if image.get_pixel(x, y).to_html(false) == "ff66ef":
                target = y * image.get_width() + x
    if target < 0:
        quit(1)
        return
    view.call("FocusTile", target)
    var info := editor.find_child("Inspect") as Label
    print(info.text)
    if not info.text.contains("Donjon extérieur") or not info.text.contains("dungeon-1") or not info.text.contains("Entrée"):
        quit(1)
        return
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-052 OK")
    quit()
