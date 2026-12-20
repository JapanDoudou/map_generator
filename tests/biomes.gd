extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var generate := editor.find_child("Generate") as Button
    var view := editor.find_child("MapView") as TextureRect
    var display := editor.find_child("ClimateView") as OptionButton
    var count := editor.find_child("BiomeCount") as SpinBox
    var legend := editor.find_child("ClimateLegend") as Label
    var status := editor.find_child("Status") as Label
    while generate.disabled:
        await process_frame
    display.select(4)
    display.item_selected.emit(4)
    var first := PackedByteArray()
    for target in [7, 4, 7]:
        count.value = target
        generate.pressed.emit()
        while generate.disabled:
            await process_frame
        print(target, " → ", legend.text, " / ", status.text)
        if not legend.text.contains("%d biomes" % target):
            quit(1)
            return
        var data := (view.get("Pixels") as Image).get_data()
        if first.is_empty():
            first = data
        elif (data == first) != (target == 7):
            quit(1)
            return
        if DisplayServer.get_name() != "headless":
            await process_frame
            editor.find_child("Scroll").scroll_vertical = 10000
            await RenderingServer.frame_post_draw
            assert(view.texture.get_image().get_data() == data)
            root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE") + str(target) + ".png")
    print("MG-097 OK")
    quit()
