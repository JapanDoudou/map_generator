extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var preset := editor.find_child("ConnectionPreset") as OptionButton
    if not preset:
        push_error("MG-043 missing connection settings")
        quit(1)
        return
    var generate := editor.find_child("Generate") as Button
    var summary := editor.find_child("ConnectionSummary") as Label
    var status := editor.find_child("Status") as Label
    var view := editor.find_child("MapView") as TextureRect
    while generate.disabled:
        await process_frame
    editor.find_child("Relief").button_pressed = true
    editor.find_child("Settlements").button_pressed = false
    editor.find_child("Small").button_pressed = true
    preset.select(0)
    preset.item_selected.emit(0)
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    var original := (view.get("Pixels") as Image).get_data()
    assert(summary.text.contains("Aucune liaison"))
    var advanced := editor.find_child("ConnectionAdvanced") as Button
    var rule := editor.find_child("Pair13") as OptionButton
    assert(not rule.is_visible_in_tree())
    advanced.button_pressed = true
    assert(rule.is_visible_in_tree())
    assert(not editor.find_child("Pair14").is_visible_in_tree())
    for mode in [2, 1]:
        preset.select(mode)
        preset.item_selected.emit(mode)
        generate.pressed.emit()
        while generate.disabled:
            await process_frame
        print(summary.text)
        if mode == 2:
            assert(summary.text.contains("Imposées · 1–2, 2–3"))
            assert(summary.text.contains("Autorisées · 1–3"))
        else:
            assert(summary.text == "Autorisées · 1–2")
        assert((view.get("Pixels") as Image).get_data() == original)
    rule.select(3)
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    print("Conflict ", status.text)
    assert(status.text.contains("1–3") and status.text.contains("isolé"))
    assert(status.text == "Liaison 1–3 impossible, continent 3 isolé.")
    assert(summary.text == "Autorisées · 1–2")
    rule.select(0)
    editor.find_child("Pair12").select(3)
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    print("Custom ", summary.text)
    assert(summary.text == "Imposées · 1–2")
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    editor.find_child("Continents").value = 1
    assert(not preset.is_visible_in_tree())
    print("MG-043 OK")
    quit()
