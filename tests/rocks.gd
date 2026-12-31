extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    editor.find_child("Entities").button_pressed = true
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var legend := editor.find_child("NetworkLegend") as Label
    var count := 0
    var target := -1
    for y in image.get_height():
        for x in image.get_width():
            var color := image.get_pixel(x, y).to_html(false)
            if color == "dae1ed":
                count += 1
            if color == "939db4":
                target = y * image.get_width() + x
    print("Rochers et formations ", count)
    if count == 0 or target < 0 or not legend.text.contains("Rochers"):
        quit(1)
        return
    view.call("FocusTile", target)
    var info := editor.find_child("Inspect").text as String
    print(info)
    assert(info.contains("Formation rocheuse · rock-") and info.contains("2D bloquée · 3D bloquée"))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-118 OK")
    quit()
