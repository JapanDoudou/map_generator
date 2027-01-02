extends SceneTree

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var editor := current_scene.get_node("Generation")
    var generate := editor.find_child("Generate") as Button
    while generate.disabled:
        await process_frame
    editor.find_child("Entities").button_pressed = true
    var legend := editor.find_child("NetworkLegend") as Label
    if not legend.text.contains("Clic droit"):
        push_error("MG-061 commande de coupe absente")
        quit(1)
        return
    var initial_count := legend.text.get_slice(" ", 0).to_int()
    var folder := OS.get_user_data_dir().path_join("probe-" + str(OS.get_process_id()) + "-" + str(Time.get_ticks_usec()))
    editor.set("TreeSaveDirectory", folder)
    var view := editor.find_child("MapView") as TextureRect
    var image := view.get("Pixels") as Image
    var original := image.get_data()
    var index := 918 * 1024 + 809
    view.call("FocusTile", index)
    assert(editor.find_child("Inspect").text.contains("tree-809-918"))
    var point := (view.size / 2 - view.position) / view.scale
    view.call("TreeActionAt", point, true)
    while generate.disabled:
        await process_frame
    assert(editor.find_child("Status").text.contains("Aucune sauvegarde"))
    assert(image.get_data() == original)
    for step in range(3):
        if step == 1:
            generate.pressed.emit()
            while generate.disabled:
                await process_frame
            assert(image.get_data() == original)
        view.call("TreeActionAt", point, step == 1)
        while generate.disabled:
            await process_frame
        print(editor.find_child("Status").text, " ", legend.text)
        if step == 2:
            assert(image.get_data() == original)
            break
        assert(legend.text.begins_with(str(initial_count - 1) + " entités"))
        assert(image.get_pixel(809, 918).to_html(false) != "97603c")
        assert(image.get_pixel(806, 918).to_html(false) == "97603c")
        view.call("InspectAt", point)
        assert(editor.find_child("Inspect").text.contains("coupé"))
        if step == 1 and DisplayServer.get_name() != "headless":
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
            assert(view.texture.get_image().get_data() == image.get_data())
    var isolated := true
    var ticket := ""
    if "--check-profile" in OS.get_cmdline_user_args():
        var option := OS.get_cmdline_user_args()[0].split("=", true, 1)
        var fixtures := {
            "--camps": ["053", '{}'],
            "--progression": ["124", '{"version":1,"startTerritory":54980,"rules":[]}'],
            "--exploration": ["120", '{"version":1}']
        }
        if option.size() != 2 or not option[0] in fixtures:
            quit(1)
            return
        var path := option[1]
        ticket = fixtures[option[0]][0]
        if path.get_file() != "temporary-mg" + ticket + "-probe.json":
            quit(1)
            return
        var file := FileAccess.open(path, FileAccess.WRITE)
        file.store_string(fixtures[option[0]][1])
        file.close()
        generate.pressed.emit()
        while generate.disabled:
            await process_frame
        view.call("TreeActionAt", point, true)
        while generate.disabled:
            await process_frame
        print(editor.find_child("Status").text)
        isolated = editor.find_child("Status").text.contains("Aucune sauvegarde")
    for file in DirAccess.get_files_at(folder):
        DirAccess.remove_absolute(folder.path_join(file))
    DirAccess.remove_absolute(folder)
    if not isolated:
        quit(1)
        return
    if "--check-profile" in OS.get_cmdline_user_args():
        print("MG-" + ticket + " saves")
    print("MG-061 OK")
    quit()
