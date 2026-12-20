extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var network := editor.find_child("Network") as Button
    if not network:
        push_error("MG-044 missing network view")
        quit(1)
        return
    var generate := editor.find_child("Generate") as Button
    var view := editor.find_child("MapView") as TextureRect
    var status := editor.find_child("Status") as Label
    var span := editor.find_child("BridgeSpan") as SpinBox
    var preset := editor.find_child("ConnectionPreset") as OptionButton
    var legend := editor.find_child("NetworkLegend") as Label
    while generate.disabled:
        await process_frame
    assert(not span.is_visible_in_tree() and span.value == 4096)
    editor.find_child("ConnectionAdvanced").button_pressed = true
    assert(span.is_visible_in_tree() and editor.find_child("BridgeRise").value == 250)
    editor.find_child("Relief").button_pressed = true
    editor.find_child("Settlements").button_pressed = false
    editor.find_child("Small").button_pressed = true
    preset.select(1)
    preset.item_selected.emit(1)
    editor.find_child("Pair12").select(3)
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(span.get_line_edit().get_scroll_offset() == 0, "Bridge span clipped")
    var natural := (view.get("Pixels") as Image).get_data()
    network.button_pressed = true
    var image := view.get("Pixels") as Image
    var valid := image.get_data()
    print(legend.text, " ", status.text)
    assert(legend.is_visible_in_tree() and legend.text.contains("1 pont"))
    assert(valid != natural)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        assert(view.texture.get_image().get_data() == valid)
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    span.value = 1
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    print(status.text)
    assert(status.text.contains("1–2") and image.get_data() == valid)
    editor.find_child("Relief").button_pressed = true
    assert(not legend.is_visible_in_tree() and image.get_data() == natural)
    print("MG-044 OK")
    quit()
