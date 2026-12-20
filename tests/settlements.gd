extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var enabled := editor.find_child("Settlements") as Button
    if not enabled:
        push_error("MG-045 missing settlement control")
        quit(1)
        return
    var generate := editor.find_child("Generate") as Button
    var view := editor.find_child("MapView") as TextureRect
    var legend := editor.find_child("NetworkLegend") as Label
    var cities := editor.find_child("Cities") as SpinBox
    var villages := editor.find_child("Villages") as SpinBox
    var preset := editor.find_child("ConnectionPreset") as OptionButton
    while generate.disabled:
        await process_frame
    enabled.button_pressed = false
    assert(not enabled.button_pressed and not cities.is_visible_in_tree())
    enabled.button_pressed = true
    assert(cities.is_visible_in_tree() and cities.value == 2 and villages.value == 1)
    preset.select(2)
    preset.item_selected.emit(2)
    editor.find_child("Small").button_pressed = true
    editor.find_child("Network").button_pressed = true
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    print(legend.text, " ", editor.find_child("Status").text)
    assert(legend.text.contains("6 villes") and legend.text.contains("3 villages") and legend.text.contains("3 ponts"))
    var image := view.get("Pixels") as Image
    var first := image.get_data()
    var side := minf(view.size.x, view.size.y)
    view.call("InspectAt", (view.size - Vector2.ONE * side) / 2 + Vector2(225.5, 225.5) * side / 512)
    print(editor.find_child("Inspect").text)
    assert(editor.find_child("Inspect").text.contains("Ville 1"))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        assert(view.texture.get_image().get_data() == first)
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    cities.value = 1
    villages.value = 0
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    print(legend.text)
    assert(legend.text.contains("3 villes") and legend.text.contains("0 village"))
    assert(image.get_data() != first)
    enabled.button_pressed = false
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(not legend.text.contains("villes") and legend.text.contains("3 ponts"))
    print("MG-045 OK")
    quit()
