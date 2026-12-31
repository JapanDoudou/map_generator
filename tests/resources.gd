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
    var berries := 0
    var veins := 0
    var berry := -1
    var iron := -1
    for y in image.get_height():
        for x in image.get_width():
            var color := image.get_pixel(x, y).to_html(false)
            if color == "fa4859":
                berries += 1
                berry = y * image.get_width() + x
            if color == "62e5ff":
                veins += 1
            if color == "239ebe":
                iron = y * image.get_width() + x
    print("Baies ", berries, " filons ", veins)
    if berry < 0 or iron < 0 or veins == 0:
        quit(1)
        return
    assert(legend.text.contains("Baies") and legend.text.contains("Fer"))
    view.call("FocusTile", berry)
    var info := editor.find_child("Inspect") as Label
    print(info.text)
    assert(info.text.contains("Baies · berry-"))
    view.call("FocusTile", iron)
    print(info.text)
    assert(info.text.contains("Filon de fer · iron-"))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-119 OK")
    quit()
