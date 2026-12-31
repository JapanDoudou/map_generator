extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    editor.find_child("Network").button_pressed = true
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var samples := {"5be6ff": -1, "f6d982": -1, "c893f5": -1}
    for y in image.get_height():
        for x in image.get_width():
            var color := image.get_pixel(x, y).to_html(false)
            if samples.has(color):
                samples[color] = y * image.get_width() + x
    print(samples)
    if -1 in samples.values():
        quit(1)
        return
    var legend := editor.find_child("NetworkLegend") as Label
    assert(legend.text.contains("Falaises") and legend.text.contains("Débarquement"))
    var labels := {"c893f5": "Falaise", "f6d982": "Plage sans sortie", "5be6ff": "Plage · Débarquement"}
    for color in labels:
        view.call("FocusTile", samples[color])
        var info := editor.find_child("Inspect").text as String
        print(info)
        assert(info.contains(labels[color]))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-114 OK")
    quit()
