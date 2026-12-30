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
    var anchor := Vector2.ZERO
    var pair := Vector2.ZERO
    for y in image.get_height():
        for x in image.get_width():
            if image.get_pixel(x, y).to_html(false) == "97603c":
                if x >= 3 and image.get_pixel(x - 3, y).to_html(false) == "97603c":
                    pair = Vector2(x - 0.5, y + 0.5)
                count += 1
                anchor = Vector2(x + 0.5, y + 0.5)
    print("Arbres visibles ", count)
    if count < 10 or not legend.text.contains("Arbres"):
        quit(1)
        return
    var side := minf(view.size.x, view.size.y)
    view.call("InspectAt", (view.size - Vector2.ONE * side) / 2 + anchor * side / image.get_width())
    var info := editor.find_child("Inspect").text as String
    print(info)
    assert(info.contains("tree-") and not info.contains("Maison"))
    if pair == Vector2.ZERO or not info.contains("3D bloquée"):
        quit(1)
        return
    view.call("InspectAt", (view.size - Vector2.ONE * side) / 2 + pair * side / image.get_width())
    info = editor.find_child("Inspect").text
    print(pair, info)
    if not info.contains("2D bloquée") or not info.contains("3D libre"):
        quit(1)
        return
    if DisplayServer.get_name() != "headless":
        view.call("FocusTile", int(pair.y) * image.get_width() + int(pair.x))
        assert(view.scale.x == 12 and editor.find_child("Inspect").text == info)
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-058 OK")
    quit()
