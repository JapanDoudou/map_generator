extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var display := editor.find_child("ClimateView") as OptionButton
    display.select(3)
    display.item_selected.emit(3)
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var count := 0
    for y in image.get_height():
        for x in image.get_width():
            if image.get_pixel(x, y).to_html(false) == "ff41a6":
                count += 1
    print("Ancres visibles ", count)
    if count < 10 or not editor.find_child("ClimateLegend").text.contains("Poisson"):
        quit(1)
        return
    if DisplayServer.get_name() != "headless":
        await process_frame
        editor.find_child("Scroll").scroll_vertical = 10000
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-057 OK")
    quit()
