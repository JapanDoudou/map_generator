extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var entities := editor.find_child("Entities") as Button
    if not entities:
        push_error("MG-046 missing entity view")
        quit(1)
        return
    var generate := editor.find_child("Generate") as Button
    while generate.disabled:
        await process_frame
    assert(editor.find_child("History").text.contains("8/8   Entités"))
    entities.button_pressed = true
    var legend := editor.find_child("NetworkLegend") as Label
    assert(legend.is_visible_in_tree())
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var trees := count_anchors(image, "97603c")
    var rocks := count_anchors(image, "dae1ed")
    var resources := count_anchors(image, "fa4859") + count_anchors(image, "62e5ff")
    assert(legend.text.begins_with(str(15 + trees + rocks + resources) + " entités"))
    var side := minf(view.size.x, view.size.y)
    var readout := editor.find_child("Inspect") as Label
    var anchor := Vector2i(-1, -1)
    for y in range(380, 400):
        for x in range(415, 435):
            if image.get_pixel(x, y).to_html(false) == "ff41a6":
                anchor = Vector2i(x, y)
    assert(anchor.x >= 0)
    var identity := ""
    for y in range(anchor.y - 3, anchor.y + 1):
        for x in range(anchor.x - 2, anchor.x + 3):
            view.call("InspectAt", (view.size - Vector2.ONE * side) / 2 + Vector2(x + 0.5, y + 0.5) * side / 1024)
            assert(readout.text.contains("house-") and readout.text.contains("city-"))
            if identity.is_empty():
                identity = readout.text
            assert(readout.text == identity)
            if Vector2i(x, y) != anchor:
                assert(image.get_pixel(x, y).to_html(false) == "ffcc45")
    print(identity)
    var focus := editor.find_child("FocusHouse") as Button
    if not focus or not focus.is_visible_in_tree():
        push_error("MG-046 missing house focus")
        quit(1)
        return
    focus.pressed.emit()
    assert(view.scale.x == 12 and readout.text == identity)
    var center := (view.size / 2 - view.position) / view.scale
    view.call("InspectAt", center)
    assert(readout.text == identity)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(view.texture.get_image().get_data() == image.get_data())
    focus.pressed.emit()
    assert(readout.text.contains("house-2"))
    for i in 5:
        focus.pressed.emit()
    assert(readout.text == identity)
    editor.find_child("Network").button_pressed = true
    assert(not focus.is_visible_in_tree())
    entities.button_pressed = true
    editor.find_child("Live").button_pressed = false
    editor.find_child("Settlements").button_pressed = false
    editor.find_child("Forest").value = 0
    editor.find_child("Small").button_pressed = true
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(not entities.disabled)
    entities.button_pressed = true
    rocks = count_anchors(view.get("Pixels"), "dae1ed")
    resources = count_anchors(view.get("Pixels"), "fa4859") + count_anchors(view.get("Pixels"), "62e5ff")
    assert(legend.text.begins_with(str(rocks + resources) + " entités") and not focus.is_visible_in_tree())
    assert(legend.text.contains("Herbes"))
    print("MG-046 OK")
    quit()

func count_anchors(image: Image, color: String) -> int:
    var count := 0
    for y in image.get_height():
        for x in image.get_width():
            if image.get_pixel(x, y).to_html(false) == color:
                count += 1
    return count
