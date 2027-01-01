extends Control

var ring: MeshInstance3D
var menu_panel: PanelContainer
var popup: PanelContainer
var popup_body: VBoxContainer
var subtitle: Label

func _ready() -> void:
    _build_backdrop()
    _build_menu()
    _refresh_continue()

func _process(delta: float) -> void:
    if is_instance_valid(ring):
        ring.rotate_y(delta * 0.12)
        ring.rotate_x(delta * 0.035)

func _style_panel(panel: PanelContainer, color := Color(0.025, 0.025, 0.035, 0.91)) -> void:
    var style := StyleBoxFlat.new()
    style.bg_color = color
    style.border_color = Color(0.65, 0.08, 0.055, 0.8)
    style.set_border_width_all(1)
    style.corner_radius_top_left = 5
    style.corner_radius_top_right = 5
    style.corner_radius_bottom_left = 5
    style.corner_radius_bottom_right = 5
    style.content_margin_left = 26
    style.content_margin_right = 26
    style.content_margin_top = 22
    style.content_margin_bottom = 22
    panel.add_theme_stylebox_override("panel", style)

func _build_backdrop() -> void:
    var container := SubViewportContainer.new()
    container.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    container.stretch = true
    container.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(container)
    var viewport := SubViewport.new()
    viewport.size = Vector2i(1280, 720)
    viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
    viewport.own_world_3d = true
    container.add_child(viewport)
    var world := Node3D.new()
    viewport.add_child(world)
    var env_node := WorldEnvironment.new()
    var env := Environment.new()
    env.background_mode = Environment.BG_COLOR
    env.background_color = Color(0.012, 0.009, 0.016)
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color(0.32, 0.24, 0.25)
    env.ambient_light_energy = 0.7
    env_node.environment = env
    world.add_child(env_node)
    var camera := Camera3D.new()
    camera.position = Vector3(0, 2.2, 13)
    camera.look_at(Vector3(0, 1.2, 0))
    camera.fov = 48
    world.add_child(camera)
    var key := DirectionalLight3D.new()
    key.rotation_degrees = Vector3(-35, -25, 0)
    key.light_color = Color(0.72, 0.55, 0.52)
    key.light_energy = 0.8
    key.shadow_enabled = false
    world.add_child(key)
    _bg_box(world, Vector3(0, -2.0, -3), Vector3(34, 1, 20), Color(0.035, 0.032, 0.04))
    for i in range(9):
        var x := -14.0 + float(i) * 3.5
        _bg_box(world, Vector3(x, 2.2, -7.5), Vector3(0.65, 8.5, 0.8), Color(0.09, 0.075, 0.08))
        _bg_box(world, Vector3(x, 5.6, -7.0), Vector3(1.0, 0.12, 0.1), Color(0.65, 0.035, 0.02), true)
    _bg_box(world, Vector3(0, 5.0, -9), Vector3(31, 0.55, 1.2), Color(0.12, 0.105, 0.12))
    var ring_mesh := TorusMesh.new()
    ring_mesh.inner_radius = 2.35
    ring_mesh.outer_radius = 2.52
    ring_mesh.ring_segments = 48
    ring_mesh.radial_segments = 8
    ring = MeshInstance3D.new()
    ring.mesh = ring_mesh
    ring.position = Vector3(4.4, 1.2, -2.0)
    ring.rotation_degrees = Vector3(65, 0, 18)
    var ring_mat := StandardMaterial3D.new()
    ring_mat.albedo_color = Color(0.45, 0.045, 0.025)
    ring_mat.emission_enabled = true
    ring_mat.emission = Color(0.85, 0.035, 0.012)
    ring_mat.emission_energy_multiplier = 1.4
    ring.material_override = ring_mat
    world.add_child(ring)
    _bg_box(world, Vector3(4.4, 1.0, -2.8), Vector3(1.25, 4.7, 0.9), Color(0.055, 0.052, 0.062))
    _bg_box(world, Vector3(4.4, 3.3, -2.8), Vector3(2.1, 0.35, 1.1), Color(0.12, 0.105, 0.11))
    for pos in [Vector3(-8, 1.4, -2), Vector3(9, 1.0, -4), Vector3(-2, 0.8, -7)]:
        var lamp := OmniLight3D.new()
        lamp.position = pos
        lamp.light_color = Color(0.8, 0.025, 0.012)
        lamp.light_energy = 1.1
        lamp.omni_range = 8
        lamp.shadow_enabled = false
        world.add_child(lamp)

func _bg_box(parent: Node3D, pos: Vector3, size: Vector3, color: Color, emissive := false) -> void:
    var instance := MeshInstance3D.new()
    var mesh := BoxMesh.new()
    mesh.size = size
    instance.mesh = mesh
    instance.position = pos
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.roughness = 0.75
    if emissive:
        mat.emission_enabled = true
        mat.emission = color
        mat.emission_energy_multiplier = 1.0
    instance.material_override = mat
    parent.add_child(instance)

func _build_menu() -> void:
    var shade := ColorRect.new()
    shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
    shade.color = Color(0.005, 0.004, 0.009, 0.38)
    add_child(shade)
    menu_panel = PanelContainer.new()
    menu_panel.position = Vector2(64, 78)
    menu_panel.custom_minimum_size = Vector2(410, 565)
    _style_panel(menu_panel)
    add_child(menu_panel)
    var layout := VBoxContainer.new()
    layout.add_theme_constant_override("separation", 13)
    menu_panel.add_child(layout)
    var eyebrow := Label.new()
    eyebrow.text = "E445 STUDIO  /  STORY CAMPAIGN"
    eyebrow.add_theme_color_override("font_color", Color(1, 0.36, 0.25))
    eyebrow.add_theme_font_size_override("font_size", 13)
    layout.add_child(eyebrow)
    var title := Label.new()
    title.text = "E445"
    title.add_theme_font_size_override("font_size", 68)
    title.add_theme_color_override("font_color", Color(0.96, 0.93, 0.9))
    layout.add_child(title)
    var subtitle_title := Label.new()
    subtitle_title.text = "THE LAST ERA"
    subtitle_title.add_theme_font_size_override("font_size", 24)
    subtitle_title.add_theme_color_override("font_color", Color(0.92, 0.18, 0.12))
    layout.add_child(subtitle_title)
    subtitle = Label.new()
    subtitle.text = "A MACHINE'S LAST MEMORY"
    subtitle.add_theme_font_size_override("font_size", 12)
    subtitle.add_theme_color_override("font_color", Color(0.68, 0.66, 0.67))
    layout.add_child(subtitle)
    var line := HSeparator.new()
    layout.add_child(line)
    _add_menu_button(layout, "CONTINUE STORY", _continue_story, true)
    _add_menu_button(layout, "NEW GAME  /  CHAPTER 01", _new_game)
    _add_menu_button(layout, "CHAPTER SELECT", _open_chapters)
    _add_menu_button(layout, "SETTINGS", _open_settings)
    _add_menu_button(layout, "QUIT", _quit_game)
    var footer := Label.new()
    footer.text = "GODOT 4.3  •  COMPATIBILITY RENDERER  •  OFFLINE"
    footer.add_theme_font_size_override("font_size", 10)
    footer.add_theme_color_override("font_color", Color(0.48, 0.46, 0.49))
    layout.add_child(footer)
    var story_tag := Label.new()
    story_tag.text = "THE WORLD FORGOT WHAT IT MEANS TO BE HUMAN."
    story_tag.position = Vector2(535, 610)
    story_tag.size = Vector2(650, 30)
    story_tag.add_theme_font_size_override("font_size", 15)
    story_tag.add_theme_color_override("font_color", Color(0.84, 0.76, 0.74))
    add_child(story_tag)

func _add_menu_button(parent: VBoxContainer, text_value: String, callback: Callable, accent := false) -> void:
    var button := Button.new()
    button.text = text_value
    button.custom_minimum_size = Vector2(350, 43)
    button.alignment = HORIZONTAL_ALIGNMENT_LEFT
    button.add_theme_font_size_override("font_size", 15)
    var normal := StyleBoxFlat.new()
    normal.bg_color = Color(0.12, 0.035, 0.035, 0.82) if accent else Color(0.055, 0.055, 0.065, 0.72)
    normal.border_color = Color(0.75, 0.12, 0.075, 0.8) if accent else Color(0.24, 0.22, 0.23)
    normal.set_border_width_all(1)
    normal.content_margin_left = 15
    normal.corner_radius_top_left = 3
    normal.corner_radius_top_right = 3
    normal.corner_radius_bottom_left = 3
    normal.corner_radius_bottom_right = 3
    var hover := normal.duplicate() as StyleBoxFlat
    hover.bg_color = Color(0.3, 0.055, 0.04, 0.95)
    hover.border_color = Color(1.0, 0.2, 0.1)
    button.add_theme_stylebox_override("normal", normal)
    button.add_theme_stylebox_override("hover", hover)
    button.add_theme_stylebox_override("pressed", hover)
    button.add_theme_color_override("font_color", Color(0.93, 0.9, 0.88))
    button.pressed.connect(callback)
    parent.add_child(button)

func _refresh_continue() -> void:
    if subtitle:
        subtitle.text = "LAST CHECKPOINT  /  CHAPTER %02d" % int(SaveManager.progress.chapter)

func _continue_story() -> void:
    _start_game()

func _new_game() -> void:
    SaveManager.progress.chapter = 1
    SaveManager.progress.completed = 0
    SaveManager.progress.echoes = 0
    SaveManager.save_all()
    _start_game()

func _start_game() -> void:
    get_tree().change_scene_to_file("res://scenes/Chapter01.tscn")

func _open_chapters() -> void:
    _show_popup("CHAPTER SELECT", "Eight chapters are planned. Chapter 01 is playable in this build.")
    var list := VBoxContainer.new()
    popup_body.add_child(list)
    for i in range(1, 9):
        var b := Button.new()
        var chapter_names := ["THE FIRST SIGNAL", "THE NAMELESS CITY", "LIBRARY OF THE FORGOTTEN", "SEVEN GATES", "THE MAKERS' SIN", "THE FINAL ORDER", "BEYOND THE MIRROR", "THE LAST ERA"]
        b.text = "CHAPTER %02d  /  %s" % [i, chapter_names[i - 1]]
        b.disabled = i > 1
        b.custom_minimum_size.y = 34
        if i == 1:
            b.pressed.connect(_start_game)
        list.add_child(b)
    _add_popup_close(list)

func _open_settings() -> void:
    _show_popup("SETTINGS", "Changes are saved on this device.")
    var body := VBoxContainer.new()
    popup_body.add_child(body)
    var vol_label := Label.new()
    vol_label.text = "MASTER VOLUME"
    body.add_child(vol_label)
    var volume := HSlider.new()
    volume.min_value = 0
    volume.max_value = 1
    volume.step = 0.05
    volume.value = float(SaveManager.settings.master_volume)
    volume.value_changed.connect(func(v: float): SaveManager.set_setting("master_volume", v))
    body.add_child(volume)
    var sens_label := Label.new()
    sens_label.text = "MOUSE SENSITIVITY"
    body.add_child(sens_label)
    var sensitivity := HSlider.new()
    sensitivity.min_value = 0.001
    sensitivity.max_value = 0.006
    sensitivity.step = 0.0001
    sensitivity.value = float(SaveManager.settings.sensitivity)
    sensitivity.value_changed.connect(func(v: float): SaveManager.set_setting("sensitivity", v))
    body.add_child(sensitivity)
    var fullscreen := CheckBox.new()
    fullscreen.text = "FULLSCREEN"
    fullscreen.button_pressed = bool(SaveManager.settings.fullscreen)
    fullscreen.toggled.connect(func(v: bool): SaveManager.set_setting("fullscreen", v))
    body.add_child(fullscreen)
    _add_popup_close(body)

func _show_popup(title_text: String, description: String) -> void:
    if is_instance_valid(popup):
        popup.queue_free()
    popup = PanelContainer.new()
    popup.position = Vector2(540, 155)
    popup.custom_minimum_size = Vector2(620, 430)
    _style_panel(popup, Color(0.018, 0.02, 0.03, 0.97))
    add_child(popup)
    popup_body = VBoxContainer.new()
    popup_body.add_theme_constant_override("separation", 12)
    popup.add_child(popup_body)
    var title := Label.new()
    title.text = title_text
    title.add_theme_font_size_override("font_size", 24)
    title.add_theme_color_override("font_color", Color(1, 0.32, 0.2))
    popup_body.add_child(title)
    var desc := Label.new()
    desc.text = description
    desc.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    popup_body.add_child(desc)

func _add_popup_close(parent: VBoxContainer) -> void:
    var close := Button.new()
    close.text = "CLOSE"
    close.pressed.connect(func(): popup.queue_free())
    parent.add_child(close)

func _quit_game() -> void:
    get_tree().quit()
