extends SceneTree

func pixels(view: TextureRect) -> PackedByteArray:
    var image := view.get("Pixels") as Image
    var data := image.get_data()
    assert(data.size() == 3 * view.texture.get_width() * view.texture.get_height())
    if DisplayServer.get_name() != "headless":
        assert(view.texture.get_image().get_data() == data)
    return data

func check_presets(controls: Node, field: String, names: Array, values: Array):
    var spin := controls.find_child(field) as SpinBox
    var standard := controls.find_child(names[1]) as Button
    assert(standard != null and standard.is_visible_in_tree() and standard.button_pressed, field)
    for i in [0, 2, 1]:
        var option := controls.find_child(names[i]) as Button
        assert(option.is_visible_in_tree())
        option.button_pressed = true
        assert(spin.value == values[i])
    spin.value = values[1] + 1
    assert(standard.button_group.get_pressed_button() == null)
    spin.value = values[1]
    assert(standard.button_pressed)

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    if root.content_scale_size != Vector2i(2560, 1440):
        push_error("MG-098 unexpected viewport %s" % root.content_scale_size)
        quit(1)
        return
    var scene := current_scene
    if not scene.has_node("Generation"):
        push_error("MG-087 missing generator")
        quit(1)
        return
    var editor := scene.get_node("Generation")
    var generate := editor.find_child("Generate") as Button
    var status := editor.find_child("Status") as Label
    var view := editor.find_child("MapView") as TextureRect
    var controls := editor.find_child("Settings")
    var seed := controls.find_child("Seed") as LineEdit
    var advanced := controls.find_child("CoastOptions") as Control
    assert(not advanced.visible and seed.text == "77")
    while generate.disabled:
        await process_frame
    assert(view.texture.get_width() == 1024 and view.texture.get_height() == 1024)
    assert(status.text.contains("3 continents"))
    editor.find_child("More").pressed.emit()
    assert(view.scale.x > 1)
    editor.find_child("Reset").pressed.emit()
    assert(view.scale == Vector2.ONE)
    # Exercise the natural layers, including a profile with no dry site.
    editor.find_child("Relief").button_pressed = true
    controls.find_child("Settlements").button_pressed = false
    var original := pixels(view)
    var readout := editor.find_child("Inspect") as Label
    var side := minf(view.size.x, view.size.y)
    var origin := (view.size - Vector2.ONE * side) / 2
    view.call("InspectAt", origin + Vector2(20.5, 20.5) * side / 1024)
    assert(readout.text.contains("Océan") and not readout.text.contains("Aval"))
    view.call("InspectAt", origin + Vector2(160.5, 380.5) * side / 1024)
    assert(readout.text.contains("Lac") and not readout.text.contains("Aval"))
    view.call("InspectAt", origin + Vector2(300.5, 300.5) * side / 1024)
    assert(readout.text.contains("Aval 299, 299"))
    view.call("InspectAt", origin + Vector2(747.5, 74.5) * side / 1024)
    assert(readout.text.contains("Rive") and readout.text.contains("Apport local"))
    print("MG-037 OK ", readout.text)
    view.call("InspectAt", origin + Vector2(721.5, 92.5) * side / 1024)
    assert(readout.text.contains("Source") and readout.text.contains("Débit relatif 137"))
    print("MG-038 OK ", readout.text)
    assert(readout.text.contains("Ruisseau"))
    assert(readout.text.contains("Pente") and readout.text.contains("%"))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    view.call("InspectAt", origin + Vector2(720.5, 62.5) * side / 1024)
    assert(readout.text.contains("Rapides") and readout.text.contains("Aval 720, 61"))
    view.call("InspectAt", origin + Vector2(785.5, 60.5) * side / 1024)
    assert(readout.text.contains("Cascade") and readout.text.contains("5300 %") and readout.text.contains("Aval 785, 59"))
    assert(controls.find_child("ClimateAdvanced") != null, "MG-041 climate")
    assert(not controls.find_child("ClimateOptions").visible)
    check_presets(controls, "Heat", ["Cold", "Temperate", "Hot"], [-8, 0, 8])
    check_presets(controls, "Moisture", ["Arid", "Balanced", "Wet"], [-25, 0, 25])
    check_presets(controls, "Forest", ["Sparse", "MediumForest", "Dense"], [50, 100, 150])
    assert(readout.text.contains("°C") and readout.text.contains("Humidité"))
    controls.find_child("ClimateAdvanced").button_pressed = true
    assert(controls.find_child("LatitudeOptions").is_visible_in_tree())
    controls.find_child("ClimateAdvanced").button_pressed = false
    if DisplayServer.get_name() != "headless":
        await process_frame
        editor.find_child("Scroll").scroll_vertical = 10000
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE") + ".climate.png")
    var model := controls.find_child("Model") as OptionButton
    assert(model.selected == 2)
    assert(model.item_count >= 2, "MG-093 regional model")
    model.select(1)
    model.item_selected.emit(1)
    controls.find_child("ClimateAdvanced").button_pressed = true
    assert(controls.find_child("RegionalOptions").is_visible_in_tree())
    assert(not controls.find_child("LatitudeOptions").visible)
    if DisplayServer.get_name() != "headless":
        await process_frame
        editor.find_child("Scroll").scroll_vertical = 10000
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE") + ".regional.png")
    controls.find_child("ClimateAdvanced").button_pressed = false
    assert(model.item_count == 3, "MG-094 atmospheric model")
    assert(not controls.find_child("WindRow").visible)
    model.select(2)
    model.item_selected.emit(2)
    assert(controls.find_child("WindRow").visible and controls.find_child("Wind").selected == 0)
    controls.find_child("ClimateAdvanced").button_pressed = true
    assert(controls.find_child("AtmosphereOptions").is_visible_in_tree())
    assert(controls.find_child("LatitudeOptions").is_visible_in_tree())
    controls.find_child("ClimateAdvanced").button_pressed = false
    var display := controls.find_child("ClimateView") as OptionButton
    assert(controls.find_child("BiomeCount") != null, "MG-042 biomes")
    assert(not controls.find_child("BiomeOptions").visible)
    controls.find_child("BiomeAdvanced").button_pressed = true
    assert(controls.find_child("BiomeOptions").visible)
    controls.find_child("BiomeAdvanced").button_pressed = false
    assert(display != null and display.item_count == 5, "MG-095 climate views")
    var compare := controls.find_child("PreviousClimate") as Button
    assert(compare.disabled)
    var layers := [original]
    for layer in [1, 2, 3, 4]:
        display.select(layer)
        display.item_selected.emit(layer)
        var data := pixels(view)
        assert(not layers.has(data))
        layers.append(data)
        if DisplayServer.get_name() != "headless":
            await process_frame
            editor.find_child("Scroll").scroll_vertical = 10000
            await RenderingServer.frame_post_draw
            root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE") + ".layer%d.png" % layer)
    editor.find_child("Relief").button_pressed = true
    assert(display.selected == 0 and pixels(view) == original)
    controls.find_child("BiomeArea").value = 4000000
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(status.text.contains("Biomes") and pixels(view) == original)
    assert(status.text.contains("conservée"), "MG-097 retained map")
    controls.find_child("BiomeArea").value = 1
    controls.find_child("BiomeCount").value = 3
    var water := controls.find_child("WaterOptions") as Control
    assert(water != null and not water.visible)
    check_presets(controls, "Basin", ["Few", "NormalCount", "ManySources"], [512, 128, 32])
    check_presets(controls, "SourceHeight", ["Short", "NormalLength", "Long"], [0, 800, 1600])
    check_presets(controls, "Meander", ["LowBend", "NormalBend", "HighBend"], [0, 70, 100])
    controls.find_child("WaterAdvanced").button_pressed = true
    assert(water.visible and controls.find_child("Basin").value == 128)
    assert(controls.find_child("SourceHeight").value == 800 and controls.find_child("Rain").value == 1)
    assert(controls.find_child("Meander") != null and controls.find_child("Meander").value == 70)
    if DisplayServer.get_name() != "headless":
        await process_frame
        editor.find_child("Scroll").scroll_vertical = 10000
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE") + ".water.png")
    assert(controls.find_child("RiverThreshold").value == 512)
    assert(controls.find_child("RiverWidth").value == 5 and controls.find_child("BedDepth").value == 2)
    assert(controls.find_child("Waterfall").value == 3500)
    controls.find_child("Waterfall").value = 1200
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(status.text.contains("cascades") and pixels(view) == original)
    controls.find_child("Waterfall").value = 3500
    assert(controls.find_child("PhysicalScale") != null and controls.find_child("PhysicalScale").value == 1)
    controls.find_child("PhysicalScale").value = 100
    assert(controls.find_child("GradeDistance").value == 3)
    assert(controls.find_child("Rapids").value == 1200)
    controls.find_child("GradeDistance").value = 1
    controls.find_child("Rapids").value = 0
    controls.find_child("Waterfall").value = 1
    controls.find_child("Meander").value = 0
    controls.find_child("RiverThreshold").value = 1
    controls.find_child("RiverWidth").value = 3
    controls.find_child("BedDepth").value = 6
    controls.find_child("Basin").value = 5000
    controls.find_child("SourceHeight").value = 9000
    controls.find_child("Rain").value = 2
    controls.find_child("WaterAdvanced").button_pressed = false
    controls.find_child("CoastAdvanced").button_pressed = true
    assert(advanced.visible)
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE") + ".advanced.png")
    controls.find_child("Roughness").value = 0
    controls.find_child("CoastAdvanced").button_pressed = false
    assert(not advanced.visible)
    editor.find_child("Altitude").button_pressed = true
    assert(pixels(view) != original)
    editor.find_child("Regions").button_pressed = true
    assert(pixels(view) != original)
    editor.find_child("Relief").button_pressed = true
    assert(pixels(view) == original)
    seed.text = "abc"
    generate.pressed.emit()
    assert(not generate.disabled and status.text.contains("graine"))
    controls.find_child("Randomize").pressed.emit()
    assert(seed.text.is_valid_int())
    generate.pressed.emit()
    editor.find_child("Cancel").pressed.emit()
    while generate.disabled:
        await process_frame
    assert(status.text.contains("annul") and pixels(view) == original)
    seed.text = "78"
    controls.find_child("ReliefAdvanced").button_pressed = true
    assert(controls.find_child("ReliefOptions").visible)
    controls.find_child("Continents").value = 2
    controls.find_child("Small").button_pressed = true
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(view.texture.get_width() == 512)
    assert(status.text.contains("2 continents"))
    view.call("InspectAt", origin + Vector2(256.5, 256.5) * side / 512)
    assert(readout.text.contains("Débit relatif 2") and not readout.text.contains("Source"))
    assert(compare.disabled)
    display.select(4)
    display.item_selected.emit(4)
    assert(controls.find_child("ClimateLegend").text.contains("3 biomes"))
    view.call("InspectAt", origin + Vector2(256.5, 256.5) * side / 512)
    assert(readout.text.contains("Biome"))
    assert(readout.text.contains("Région"), "MG-096 region")
    var biomes := pixels(view)
    display.select(1)
    display.item_selected.emit(1)
    var temperature := pixels(view)
    controls.find_child("BiomeRegions").value = 64
    display.select(4)
    display.item_selected.emit(4)
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(controls.find_child("ClimateLegend").text.contains("64 noyaux"))
    assert(pixels(view) != biomes)
    compare.button_pressed = true
    assert(pixels(view) == biomes)
    compare.button_pressed = false
    display.select(1)
    display.item_selected.emit(1)
    var first := pixels(view)
    assert(first == temperature)
    view.call("InspectAt", origin + Vector2(256.5, 256.5) * side / 512)
    var reading := readout.text
    editor.find_child("More").pressed.emit()
    model.select(1)
    model.item_selected.emit(1)
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(not compare.disabled and view.scale.x > 1)
    var second := pixels(view)
    assert(first != second)
    compare.button_pressed = true
    assert(pixels(view) == first and view.scale.x > 1)
    view.call("InspectAt", origin + Vector2(256.5, 256.5) * side / 512)
    assert(readout.text == reading)
    compare.button_pressed = false
    assert(pixels(view) == second)
    editor.find_child("Relief").button_pressed = true
    editor.find_child("Reset").pressed.emit()
    controls.find_child("Basin").value = 1
    controls.find_child("SourceHeight").value = 0
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    view.call("InspectAt", origin + Vector2(256.5, 256.5) * side / 512)
    assert(readout.text.contains("Source"))
    print("MG-089 OK ", readout.text)
    assert(readout.text.contains("Rivière") and readout.text.contains("3 tuiles") and readout.text.contains("1757 m"))
    print("MG-039 OK ", readout.text)
    assert(readout.text.contains("Cascade") and readout.text.contains("Pente 12 %") and readout.text.contains("Aval 256, 255"))
    assert(compare.disabled)
    controls.find_child("Area").value = 4000000
    generate.pressed.emit()
    while generate.disabled:
        await process_frame
    assert(status.text.contains("impossible") and view.texture.get_width() == 512)
    print("MG-087 OK")
    quit()
