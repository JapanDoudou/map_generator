extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var legend := editor.find_child("NetworkLegend") as Label
    print(legend.text)
    if not legend.text.contains("Camps"):
        quit(1)
        return
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var camps := {"b7ed43": -1, "ff8d38": -1}
    for y in image.get_height():
        for x in image.get_width():
            var color := image.get_pixel(x, y).to_html(false)
            if color in camps:
                camps[color] = y * image.get_width() + x
    for color in camps:
        if camps[color] < 0:
            quit(1)
            return
        view.call("FocusTile", camps[color])
        var info := editor.find_child("Inspect").text as String
        print(info)
        var label := "Camp isolé" if color == "b7ed43" else "Camp desservi"
        if not info.contains(label) or not info.contains("camp-") or not info.contains("Entrée"):
            quit(1)
            return
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-053 OK")
    quit()
