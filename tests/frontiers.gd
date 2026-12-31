extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    while editor.find_child("Generate").disabled:
        await process_frame
    var legend := editor.find_child("NetworkLegend") as Label
    print(legend.text)
    var local := "--local" in OS.get_cmdline_user_args()
    var count := "1 franchissement" if local else "172 franchissements"
    var color := "ff9242" if local else "ff58c5"
    if not ("Frontières · " + count) in legend.text.split("\n"):
        quit(1)
        return
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    view.call("FocusTile", 163 * 1024 + 871)
    var info := editor.find_child("Inspect").text as String
    print(info)
    if not info.contains("Franchissement") or not info.contains("hauts-plateaux"):
        quit(1)
        return
    for y in [162, 163]:
        if image.get_pixel(871, y).to_html(false) != color:
            quit(1)
            return
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    print("MG-124 OK")
    quit()
