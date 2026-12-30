extends SceneTree

func pinch(point: Vector2, factor: float):
    var gesture := InputEventMagnifyGesture.new()
    gesture.position = point
    gesture.factor = factor
    root.push_input(gesture, true)

func _initialize():
    change_scene_to_file(ProjectSettings.get_setting("application/run/main_scene"))
    await scene_changed
    var world := current_scene.get_node("Generation")
    while world.find_child("Generate").disabled:
        await process_frame
    var view := world.find_child("MapView") as TextureRect
    var local := view.size * Vector2(0.61, 0.39)
    var point := view.get_global_transform() * local
    pinch(point, 1.6)
    if not view.scale.is_equal_approx(Vector2.ONE * 1.6):
        push_error("MG-131 expected 160 percent, got %s" % view.scale)
        quit(1)
        return
    assert((view.get_global_transform() * local).distance_to(point) < 0.01)
    pinch(point, 0.75)
    assert(is_equal_approx(view.scale.x, 1.2))
    assert((view.get_global_transform() * local).distance_to(point) < 0.01)
    assert(world.find_child("Reset").text == "120 %")
    pinch(world.find_child("Generate").get_global_rect().get_center(), 2.0)
    assert(is_equal_approx(view.scale.x, 1.2))
    if DisplayServer.get_name() != "headless":
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_png(OS.get_environment("EDITOR_CAPTURE"))
    pinch(point, 20.0)
    assert(view.scale.x == 12)
    pinch(point, 0.01)
    assert(view.scale == Vector2.ONE and view.position == Vector2.ZERO)
    var wheel := InputEventMouseButton.new()
    wheel.position = point
    wheel.button_index = MOUSE_BUTTON_WHEEL_UP
    wheel.pressed = true
    root.push_input(wheel, true)
    assert(view.scale.x == 1.25)
    assert((view.get_global_transform() * local).distance_to(point) < 0.01)
    var before := view.position
    var drag := InputEventMouseMotion.new()
    drag.position = point
    drag.relative = Vector2(12, -8)
    drag.button_mask = MOUSE_BUTTON_MASK_LEFT
    root.push_input(drag, true)
    assert(view.position.is_equal_approx(before + drag.relative))
    wheel.button_index = MOUSE_BUTTON_WHEEL_DOWN
    root.push_input(wheel, true)
    assert(view.scale == Vector2.ONE and view.position == Vector2.ZERO)
    world.find_child("More").pressed.emit()
    assert(view.scale.x == 1.25)
    world.find_child("Less").pressed.emit()
    assert(view.scale == Vector2.ONE)
    current_scene.find_child("OpenCity").pressed.emit()
    var city := current_scene.get_node("City")
    await process_frame
    while city.find_child("CreateCity").disabled:
        await process_frame
    var city_map := city.find_child("CityMap") as TextureRect
    pinch(city_map.get_global_rect().get_center(), 1.5)
    assert(city_map.scale.x == 1.5 and view.scale.x == 1)
    city.find_child("ResetCity").pressed.emit()
    assert(city_map.scale == Vector2.ONE and city_map.position == Vector2.ZERO)
    print("MG-131 OK")
    quit()
