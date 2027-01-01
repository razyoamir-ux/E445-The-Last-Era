extends Node3D

var player: CharacterBody3D
var sentinels: Array[Node] = []
var hud: CanvasLayer
var objective_label: Label
var status_label: Label
var hint_label: Label
var pause_panel: PanelContainer
var result_panel: PanelContainer
var is_paused := false
var is_complete := false
var stage := 0
var collected := 0
var console_position := Vector3(0, 1.1, -15.5)
var exit_position := Vector3(0, 0, -24)
var gate: MeshInstance3D
var gate_material: StandardMaterial3D

func _ready() -> void:
    _setup_input()
    _build_world()
    _spawn_player()
    _spawn_sentinels()
    _spawn_echoes()
    _build_hud()
    Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _setup_input() -> void:
    var actions := {
        "move_forward": KEY_W, "move_back": KEY_S, "move_left": KEY_A,
        "move_right": KEY_D, "jump": KEY_SPACE, "sprint": KEY_SHIFT,
        "interact": KEY_E, "pause": KEY_ESCAPE
    }
    for action in actions:
        if not InputMap.has_action(action):
            InputMap.add_action(action)
        var event := InputEventKey.new()
        event.physical_keycode = actions[action]
        InputMap.action_add_event(action, event)

func _material(color: Color, glow := Color.BLACK, metallic := 0.2, rough := 0.8) -> StandardMaterial3D:
    var material := StandardMaterial3D.new()
    material.albedo_color = color
    material.metallic = metallic
    material.roughness = rough
    if glow != Color.BLACK:
        material.emission_enabled = true
        material.emission = glow
        material.emission_energy_multiplier = 1.0
    return material

func _box(parent: Node3D, name: String, pos: Vector3, size: Vector3, material: Material, solid := true) -> MeshInstance3D:
    var mesh_instance := MeshInstance3D.new()
    var mesh := BoxMesh.new()
    mesh.size = size
    mesh_instance.mesh = mesh
    mesh_instance.material_override = material
    mesh_instance.position = pos
    mesh_instance.name = name
    if solid:
        var body := StaticBody3D.new()
        body.name = name + "_Body"
        body.position = pos
        var collision := CollisionShape3D.new()
        var shape := BoxShape3D.new()
        shape.size = size
        collision.shape = shape
        body.add_child(collision)
        add_child(body)
        mesh_instance.position = Vector3.ZERO
        body.add_child(mesh_instance)
    else:
        parent.add_child(mesh_instance)
    return mesh_instance

func _cylinder(parent: Node3D, pos: Vector3, height: float, radius: float, material: Material, rot := Vector3.ZERO) -> void:
    var mesh_instance := MeshInstance3D.new()
    var mesh := CylinderMesh.new()
    mesh.top_radius = radius
    mesh.bottom_radius = radius
    mesh.height = height
    mesh.radial_segments = 12
    mesh_instance.mesh = mesh
    mesh_instance.position = pos
    mesh_instance.rotation_degrees = rot
    mesh_instance.material_override = material
    parent.add_child(mesh_instance)

func _build_world() -> void:
    var floor_mat := _material(Color(0.065, 0.067, 0.078), Color(0.008, 0.008, 0.012), 0.55, 0.72)
    var wall_mat := _material(Color(0.105, 0.105, 0.12), Color.BLACK, 0.48, 0.65)
    var trim_mat := _material(Color(0.24, 0.22, 0.23), Color.BLACK, 0.72, 0.42)
    var hazard_mat := _material(Color(0.55, 0.055, 0.025), Color(0.8, 0.025, 0.008), 0.25, 0.5)
    var dark_mat := _material(Color(0.018, 0.022, 0.03), Color.BLACK, 0.65, 0.8)
    _box(self, "Floor", Vector3(0, -0.5, -3), Vector3(22, 1, 52), floor_mat)
    _box(self, "LeftWall", Vector3(-11, 3.0, -3), Vector3(1, 7, 52), wall_mat)
    _box(self, "RightWall", Vector3(11, 3.0, -3), Vector3(1, 7, 52), wall_mat)
    _box(self, "BackWall", Vector3(0, 3, 23), Vector3(22, 7, 1), wall_mat)
    _box(self, "EndWall", Vector3(0, 3, -29), Vector3(22, 7, 1), wall_mat)
    for i in range(9):
        var z := 18.0 - float(i) * 5.0
        for side in [-1.0, 1.0]:
            _box(self, "Support_%d_%d" % [i, int(side)], Vector3(side * 9.5, 2.5, z), Vector3(0.7, 5, 0.8), trim_mat)
            _box(self, "Brace_%d_%d" % [i, int(side)], Vector3(side * 9.05, 4.75, z), Vector3(1.4, 0.18, 0.85), dark_mat)
        _box(self, "CeilingBeam_%d" % i, Vector3(0, 6.0, z), Vector3(21, 0.35, 0.7), trim_mat)
        _box(self, "RedStrip_%d" % i, Vector3(0, 5.72, z), Vector3(4.5, 0.08, 0.12), hazard_mat, false)
    for side in [-1.0, 1.0]:
        for i in range(8):
            var z := 17.0 - float(i) * 5.0
            _cylinder(self, Vector3(side * 8.7, 3.2, z), 3.9, 0.09, trim_mat, Vector3(90, 0, 0))
            _box(self, "WallPanel_%d_%d" % [int(side), i], Vector3(side * 10.42, 2.1, z), Vector3(0.12, 2.0, 2.8), dark_mat, false)
    for i in range(6):
        _box(self, "FloorRail_%d" % i, Vector3(-7.5 + i * 3.0, 0.025, -3), Vector3(0.045, 0.04, 49), trim_mat, false)
    for pos in [Vector3(-6, 2.7, 5), Vector3(6, 2.7, -6), Vector3(-6, 2.7, -17)]:
        var lamp := OmniLight3D.new()
        lamp.position = pos
        lamp.light_color = Color(0.82, 0.035, 0.018)
        lamp.light_energy = 0.85
        lamp.omni_range = 9
        lamp.shadow_enabled = false
        add_child(lamp)
    _box(self, "ConsolePedestal", console_position, Vector3(1.8, 2.2, 1.0), dark_mat)
    _box(self, "ConsoleTop", console_position + Vector3(0, 1.15, 0), Vector3(2.0, 0.16, 1.1), trim_mat, false)
    _box(self, "ConsoleScreen", console_position + Vector3(0, 1.75, -0.38), Vector3(1.25, 0.72, 0.08), hazard_mat, false)
    _box(self, "ConsoleBaseLight", console_position + Vector3(0, 0.08, -0.53), Vector3(1.25, 0.08, 0.05), hazard_mat, false)
    gate_material = hazard_mat
    gate = _box(self, "ExitGate", Vector3(0, 2.6, -24), Vector3(8, 5.2, 0.24), hazard_mat, false)
    var world_env := WorldEnvironment.new()
    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color(0.014, 0.011, 0.018)
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color(0.28, 0.24, 0.25)
    env.ambient_light_energy = 0.62
    env.fog_enabled = true
    env.fog_light_color = Color(0.1, 0.055, 0.06)
    env.fog_density = 0.012
    world_env.environment = env
    add_child(world_env)
    var sun := DirectionalLight3D.new()
    sun.rotation_degrees = Vector3(-48, -25, 0)
    sun.light_color = Color(0.55, 0.48, 0.48)
    sun.light_energy = 0.48
    sun.shadow_enabled = false
    add_child(sun)

func _spawn_player() -> void:
    player = CharacterBody3D.new()
    player.name = "Player"
    player.set_script(load("res://scripts/player.gd"))
    player.position = Vector3(0, 0.1, 17)
    player.set("game", self)
    add_child(player)

func _spawn_sentinels() -> void:
    for i in range(3):
        var guard := CharacterBody3D.new()
        guard.name = "Sentinel_%d" % i
        guard.set_script(load("res://scripts/sentinel.gd"))
        guard.position = [Vector3(-5, 0.1, -5), Vector3(5, 0.1, -11), Vector3(0, 0.1, -21)][i]
        guard.set("player", player)
        guard.set("game", self)
        guard.set("patrol_offset", Vector3(2.8 + i, 0, 0))
        add_child(guard)
        sentinels.append(guard)

func _spawn_echoes() -> void:
    var positions := [Vector3(-6, 1.0, 7), Vector3(6, 1.0, -3), Vector3(-5, 1.0, -18)]
    for i in range(positions.size()):
        var echo := Area3D.new()
        echo.name = "MemoryEcho_%d" % i
        echo.position = positions[i]
        echo.set_meta("echo_index", i)
        var sphere := MeshInstance3D.new()
        var mesh := SphereMesh.new()
        mesh.radius = 0.22
        mesh.height = 0.44
        sphere.mesh = mesh
        var mat := _material(Color(0.1, 0.5, 0.72), Color(0.08, 0.55, 1.0), 0.3, 0.25)
        sphere.material_override = mat
        echo.add_child(sphere)
        var collision := CollisionShape3D.new()
        var shape := SphereShape3D.new()
        shape.radius = 0.8
        collision.shape = shape
        echo.add_child(collision)
        echo.body_entered.connect(_on_echo_body_entered.bind(echo))
        add_child(echo)

func _on_echo_body_entered(body: Node3D, echo: Area3D) -> void:
    if body != player or not is_instance_valid(echo):
        return
    echo.queue_free()
    collected += 1
    SaveManager.collect_echo()
    _toast("MEMORY ECHO RECOVERED  /  %d OF 3" % collected)

func _build_hud() -> void:
    hud = CanvasLayer.new()
    hud.process_mode = Node.PROCESS_MODE_ALWAYS
    add_child(hud)
    var top := PanelContainer.new()
    top.position = Vector2(20, 18)
    top.custom_minimum_size = Vector2(360, 88)
    var style := StyleBoxFlat.new()
    style.bg_color = Color(0.015, 0.018, 0.026, 0.88)
    style.border_color = Color(0.55, 0.08, 0.055, 0.75)
    style.set_border_width_all(1)
    style.content_margin_left = 14
    style.content_margin_right = 14
    style.content_margin_top = 10
    style.content_margin_bottom = 10
    top.add_theme_stylebox_override("panel", style)
    var labels := VBoxContainer.new()
    top.add_child(labels)
    status_label = Label.new()
    status_label.text = "E445  /  CHAPTER 01"
    status_label.add_theme_color_override("font_color", Color(1, 0.35, 0.23))
    labels.add_child(status_label)
    objective_label = Label.new()
    objective_label.text = "OBJECTIVE: Find the signal console."
    objective_label.add_theme_color_override("font_color", Color(0.9, 0.88, 0.86))
    labels.add_child(objective_label)
    hud.add_child(top)
    var crosshair := Label.new()
    crosshair.text = "·"
    crosshair.position = Vector2(630, 340)
    crosshair.add_theme_font_size_override("font_size", 32)
    crosshair.add_theme_color_override("font_color", Color(1, 0.35, 0.22))
    hud.add_child(crosshair)
    hint_label = Label.new()
    hint_label.position = Vector2(0, 674)
    hint_label.size = Vector2(1280, 28)
    hint_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    hint_label.add_theme_color_override("font_color", Color(0.83, 0.76, 0.74))
    hint_label.text = "WASD MOVE  •  SHIFT SPRINT  •  SPACE JUMP  •  E INTERACT  •  ESC PAUSE"
    hud.add_child(hint_label)
    pause_panel = _make_overlay("SYSTEM PAUSED")
    var pause_box := pause_panel.get_child(0) as VBoxContainer
    _add_overlay_button(pause_box, "RESUME", toggle_pause)
    _add_overlay_button(pause_box, "RETURN TO MAIN MENU", return_to_menu)
    pause_panel.visible = false
    hud.add_child(pause_panel)
    result_panel = _make_overlay("CHAPTER COMPLETE")
    var result_box := result_panel.get_child(0) as VBoxContainer
    var result_text := Label.new()
    result_text.text = "The first signal has been restored.\nYour memories are beginning to return."
    result_text.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    result_box.add_child(result_text)
    _add_overlay_button(result_box, "RETURN TO MAIN MENU", return_to_menu)
    result_panel.visible = false
    hud.add_child(result_panel)

func _make_overlay(title_text: String) -> PanelContainer:
    var panel := PanelContainer.new()
    panel.position = Vector2(420, 215)
    panel.custom_minimum_size = Vector2(440, 270)
    panel.set_anchors_preset(Control.PRESET_CENTER)
    panel.position = Vector2(420, 215)
    var style := StyleBoxFlat.new()
    style.bg_color = Color(0.012, 0.016, 0.024, 0.97)
    style.border_color = Color(0.72, 0.09, 0.055)
    style.set_border_width_all(1)
    style.content_margin_left = 28
    style.content_margin_right = 28
    style.content_margin_top = 25
    style.content_margin_bottom = 25
    panel.add_theme_stylebox_override("panel", style)
    var box := VBoxContainer.new()
    box.add_theme_constant_override("separation", 16)
    panel.add_child(box)
    var title := Label.new()
    title.text = title_text
    title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    title.add_theme_font_size_override("font_size", 25)
    title.add_theme_color_override("font_color", Color(1, 0.3, 0.19))
    box.add_child(title)
    return panel

func _add_overlay_button(parent: VBoxContainer, text_value: String, action: Callable) -> void:
    var button := Button.new()
    button.text = text_value
    button.custom_minimum_size = Vector2(320, 42)
    button.pressed.connect(action)
    parent.add_child(button)

func _toast(message: String) -> void:
    hint_label.text = message
    await get_tree().create_timer(2.2).timeout
    if is_instance_valid(hint_label) and not is_complete:
        hint_label.text = "WASD MOVE  •  SHIFT SPRINT  •  SPACE JUMP  •  E INTERACT  •  ESC PAUSE"

func try_interact(position: Vector3) -> void:
    if is_paused or is_complete:
        return
    if position.distance_to(console_position) < 3.2 and stage == 0:
        stage = 1
        gate.visible = false
        objective_label.text = "OBJECTIVE: Reach the extraction gate."
        _toast("SIGNAL RESTORED  /  THE EXIT IS OPEN")
    elif position.distance_to(console_position) < 3.2:
        _toast("THE SIGNAL IS ALREADY ACTIVE.")
    else:
        _toast("NO INTERACTION AVAILABLE.")

func _process(_delta: float) -> void:
    if is_paused or is_complete or not is_instance_valid(player):
        return
    if stage == 0 and player.global_position.distance_to(console_position) < 4.0:
        hint_label.text = "PRESS E TO RESTORE THE SIGNAL"
    elif stage == 1 and player.global_position.distance_to(exit_position) < 3.0:
        complete_chapter()
    elif stage == 0 and player.global_position.distance_to(console_position) >= 4.0:
        if hint_label.text == "PRESS E TO RESTORE THE SIGNAL":
            hint_label.text = "WASD MOVE  •  SHIFT SPRINT  •  SPACE JUMP  •  E INTERACT  •  ESC PAUSE"

func player_detected(guard: Node) -> void:
    if is_paused or is_complete:
        return
    player.call("reset_to_checkpoint")
    for sentinel in sentinels:
        if is_instance_valid(sentinel):
            sentinel.call("reset_guard")
    _toast("SENTINEL DETECTED YOU  /  RETURNING TO CHECKPOINT")

func complete_chapter() -> void:
    if is_complete:
        return
    is_complete = true
    SaveManager.complete_chapter(1)
    result_panel.visible = true
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    _toast("CHAPTER 01 COMPLETE")

func toggle_pause() -> void:
    if is_complete:
        return
    is_paused = not is_paused
    get_tree().paused = is_paused
    pause_panel.visible = is_paused
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if is_paused else Input.MOUSE_MODE_CAPTURED

func return_to_menu() -> void:
    get_tree().paused = false
    Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    get_tree().change_scene_to_file("res://scenes/MainMenu.tscn")
