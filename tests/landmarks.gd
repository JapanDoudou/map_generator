extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var legend := editor.find_child("NetworkLegend") as Label
    print(legend.text)
    if not legend.text.contains("Ruines") or not legend.text.contains("Monuments"):
        quit(1)
        return
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var sites := {"66f4ff": -1, "ffc989": -1}
    for y in image.get_height():
        for x in image.get_width():
            var color := image.get_pixel(x, y).to_html(false)
            if color in sites:
                sites[color] = y * image.get_width() + x
    for color in sites:
        if sites[color] < 0:
            quit(1)
            return
        view.call("FocusTile", sites[color])
        var info := editor.find_child("Inspect").text as String
        print(sites[color] % image.get_width(), ",", sites[color] / image.get_width(), " ", info)
        var label := "Monument" if color == "66f4ff" else "Ruine"
        if not info.contains(label) or not info.contains("monument-1" if color == "66f4ff" else "ruin-1") or not info.contains("Entrée"):
            quit(1)
            return
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-120 OK")
    quit()
