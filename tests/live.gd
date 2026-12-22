extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var live := editor.find_child("Live") as BaseButton
    if live == null or not live.button_pressed:
        push_error("MG-099 missing live controls")
        quit(1)
        return
    var generate := editor.find_child("Generate") as Button
    var pause := editor.find_child("Pause") as Button
    var step := editor.find_child("Step") as Button
    var history := editor.find_child("History") as Label
    var bar := editor.find_child("Progress") as ProgressBar
    var preview := editor.find_child("Preview") as TextureRect
    var view := editor.find_child("MapView") as TextureRect
    pause.pressed.emit()
    while step.disabled:
        await process_frame
    assert(bar.value == 12 and history.text.contains("Relief") and preview.visible)
    var first := (view.get("PreviewPixels") as Image).get_data()
    step.pressed.emit()
    while step.disabled:
        await process_frame
    for frame in 4:
        await process_frame
    assert(bar.value == 25 and history.text.contains("Sources"))
    assert(first != (view.get("PreviewPixels") as Image).get_data())
    for i in 3:
        step.pressed.emit()
        while step.disabled:
            await process_frame
    assert(bar.value == 62 and history.text.contains("Biomes"))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
        assert(preview.texture.get_image().get_data() == (view.get("PreviewPixels") as Image).get_data())
    editor.find_child("Play").pressed.emit()
    while generate.disabled:
        await process_frame
    assert(bar.value == 100 and history.text.contains("Villes et routes") and history.text.contains("8/8   Entités") and not preview.visible)
    var valid := (view.get("Pixels") as Image).get_data()
    editor.find_child("Small").button_pressed = true
    generate.pressed.emit()
    pause.pressed.emit()
    while step.disabled:
        await process_frame
    assert(preview.texture.get_width() == 512)
    editor.find_child("Cancel").pressed.emit()
    while generate.disabled:
        await process_frame
    assert(not preview.visible and valid == (view.get("Pixels") as Image).get_data())
    assert(editor.find_child("Status").text.contains("annul"))
    live.button_pressed = false
    generate.pressed.emit()
    while generate.disabled:
        assert(not preview.visible)
        await process_frame
    assert(view.texture.get_width() == 512 and history.text.is_empty())
    live.button_pressed = true
    assert(not editor.find_child("Phase").text.contains("100 %"), "Stale batch timing")
    print("MG-099 OK")
    quit()
