extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var generate := editor.find_child("Generate") as Button
    while generate.disabled:
        await process_frame
    var legend := editor.find_child("NetworkLegend") as Label
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    print("Network ", editor.find_child("Network").button_pressed, " settlements ", editor.find_child("Settlements").button_pressed, " preset ", editor.find_child("ConnectionPreset").selected)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    if not legend.is_visible_in_tree() or not legend.text.contains("6 villes") or not legend.text.contains("3 villages") or not legend.text.contains("1 pont"):
        push_error("MG-045 network missing on startup: " + legend.text)
        quit(1)
        return
    assert(image.get_pixel(425, 389).to_html(false) == "ff745c")
    assert(image.get_pixel(201, 271).to_html(false) == "5df4bc")
    # Cartographic symbols must remain legible when the editor scales down the map.
    if image.get_pixel(432, 389).to_html(false) != "ff745c" or image.get_pixel(205, 271).to_html(false) != "5df4bc":
        push_error("MG-045 tiny settlement markers")
        quit(1)
        return
    print("MG-045 startup OK")
    quit()
