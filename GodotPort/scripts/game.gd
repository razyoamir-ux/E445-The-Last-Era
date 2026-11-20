extends Spatial

const SaveSystem = preload("res://scripts/save_system.gd")
const EnemyScript = preload("res://scripts/enemy.gd")
const CHAPTERS = [
    "صدای بیداری", "شهر بی‌نام", "کتابخانه فراموش‌شدگان", "هفت دروازه",
    "گناه سازندگان", "فرمان آخر", "آن سوی آینه", "آخرین عصر"
]
const BOSS_NAMES = [
    "نگهبان بیداری", "قصاب شهر بی‌نام", "کتابدار خاکستر", "داور هفت مُهر",
    "معمار گناه", "فرمانده خاموشی", "آینه‌خوار", "نگهبان سپیده‌دم"
]
const LORE = [
    "E445؛ آخرین واحدی که هنوز فرمان بیداری را به یاد دارد.",
    "این شهر نام خود را برای پنهان‌کردن گناه سازندگان دفن کرد.",
    "هر خاطره در این کتابخانه بهای یک زندگی را دارد.",
    "هفت دروازه، هفت قفل بر حقیقتی واحد هستند.",
    "سازندگان برای نجات جهان، آن را قربانی کردند.",
    "فرمان آخر، خاموشی همه واحدها را مقرر می‌کند.",
    "خاطرات را حفظ کن یا از زنجیر آن‌ها رها شو.",
    "در پایان، E445 باید انتخاب کند انسان‌بودن یعنی چه."
]

var save_system = null
var progress = {}
var chapter = 1
var story_choice = 0
var player = null
var camera = null
var enemies = []
var pickups = []
var hud = null
var menu_layer = null
var health = 100.0
var fuel = 0.0
var credits = 0
var weapon = 0
var pulse_ammo = 120
var pulse_reserve = 360
var shotgun_ammo = 24
var shotgun_reserve = 72
var kills = 0
var boss_health = 0.0
var boss_max_health = 0.0
var boss_phase = 1
var paused = false
var finished = false
var victory = false
var survival = false
var survival_wave = 0
var survival_intermission = 0.0
var difficulty = 1
var settings = {"quality": 0, "difficulty": 1, "mouse_sensitivity": 1.0}
var yaw = 0.0
var pitch = 0.0
var player_vertical_speed = 0.0
var attack_cd = 0.0
var dash_cd = 0.0
var parry_time = 0.0
var overdrive_time = 0.0
var subtitle_time = 0.0
var subtitle_text = ""
var objective = ""
var chapter_progress = 0
var objective_required = 0
var echoes_found = 0
var interactibles = []
var game_time = 0.0
var hud_label = null
var subtitle_label = null
var boss_label = null
var health_bar = null

func _ready() -> void:
    save_system = SaveSystem.new()
    add_child(save_system)
    progress = save_system.load_progress()
    credits = int(progress.get("credits", 0))
    story_choice = int(progress.get("story_choice", 0))
    kills = int(progress.get("kills", 0))
    echoes_found = int(progress.get("memory_fragments", 0))
    difficulty = clamp(int(progress.get("difficulty", 1)), 0, 2)
    settings["quality"] = clamp(int(progress.get("quality", 0)), 0, 2)
    settings["difficulty"] = difficulty
    _setup_input()
    show_main_menu()

func _setup_input() -> void:
    var keys = {"move_forward": KEY_W, "move_back": KEY_S, "move_left": KEY_A, "move_right": KEY_D,
        "jump": KEY_SPACE, "sprint": KEY_SHIFT, "dash": KEY_Q, "overdrive": KEY_F,
        "reload": KEY_R, "interact": KEY_E, "weapon_1": KEY_1, "weapon_2": KEY_2, "weapon_3": KEY_3}
    for action in keys:
        if not InputMap.has_action(action):
            InputMap.add_action(action)
            var event = InputEventKey.new()
            event.scancode = keys[action]
            InputMap.action_add_event(action, event)

func _unhandled_input(event) -> void:
    if event is InputEventKey and event.pressed and event.scancode == KEY_ESCAPE:
        if player != null and not finished:
            paused = not paused
            Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE if paused else Input.MOUSE_MODE_CAPTURED)
            _show_pause_menu() if paused else _hide_menu()
    if event is InputEventMouseMotion and Input.get_mouse_mode() == Input.MOUSE_MODE_CAPTURED and not paused:
        yaw -= event.relative.x * 0.0025
        pitch = clamp(pitch - event.relative.y * 0.0025, -1.45, 1.45)
        if player != null:
            player.rotation.y = yaw
            camera.rotation.x = pitch
    if event is InputEventMouseButton and event.pressed and not paused and player != null:
        if event.button_index == BUTTON_LEFT:
            _attack()
        elif event.button_index == BUTTON_RIGHT:
            parry_time = 0.28

func _process(delta: float) -> void:
    game_time += delta
    attack_cd = max(0.0, attack_cd - delta)
    dash_cd = max(0.0, dash_cd - delta)
    parry_time = max(0.0, parry_time - delta)
    overdrive_time = max(0.0, overdrive_time - delta)
    subtitle_time = max(0.0, subtitle_time - delta)
    if hud_label != null:
        var weapon_names = ["تیغه انرژی", "تفنگ پالس", "شات‌گان"]
        var ammo_text = "∞" if weapon == 0 else ("%d / %d" % [pulse_ammo, pulse_reserve] if weapon == 1 else "%d / %d" % [shotgun_ammo, shotgun_reserve])
        hud_label.text = "E445 | HP %d | سوخت %d | اعتبار %d | %s | %s | %s" % [int(health), int(fuel), credits, weapon_names[weapon], ammo_text, CHAPTERS[chapter - 1]]
    if subtitle_label != null:
        subtitle_label.text = subtitle_text if subtitle_time > 0 else ""
    if boss_label != null:
        boss_label.text = "BOSS  %d / %d" % [int(boss_health), int(boss_max_health)] if boss_health > 0 else ""
    _update_survival()

func _physics_process(delta: float) -> void:
    if player == null or paused or finished:
        return
    var direction = Vector3.ZERO
    var basis = player.global_transform.basis
    if Input.is_action_pressed("move_forward"): direction -= basis.z
    if Input.is_action_pressed("move_back"): direction += basis.z
    if Input.is_action_pressed("move_left"): direction -= basis.x
    if Input.is_action_pressed("move_right"): direction += basis.x
    direction.y = 0
    direction = direction.normalized()
    var speed = 7.0 if Input.is_action_pressed("sprint") else 4.8
    if Input.is_action_just_pressed("dash") and dash_cd <= 0 and fuel >= 20:
        fuel -= 20
        dash_cd = 1.0
        direction = -basis.z
        speed = 15.0
    if Input.is_action_just_pressed("jump") and player.is_on_floor():
        player_vertical_speed = 5.2
    player_vertical_speed -= 18.0 * delta
    var velocity = direction * speed
    velocity.y = player_vertical_speed
    player.move_and_slide(velocity, Vector3.UP)
    if player.is_on_floor() and player_vertical_speed < 0.0:
        player_vertical_speed = -0.5
    if Input.is_action_just_pressed("overdrive") and fuel >= 35:
        fuel -= 35
        overdrive_time = 8.0
        _subtitle("فوران خونی فعال شد", 1.5)
    if Input.is_action_just_pressed("reload"):
        _reload()
    if Input.is_action_just_pressed("weapon_1"): weapon = 0
    if Input.is_action_just_pressed("weapon_2"): weapon = 1
    if Input.is_action_just_pressed("weapon_3"): weapon = 2
    if Input.is_action_just_pressed("interact"):
        _interact()

func show_main_menu() -> void:
    _clear_menu()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    panel.anchor_left = 0.25
    panel.anchor_right = 0.75
    panel.anchor_top = 0.16
    panel.anchor_bottom = 0.9
    menu_layer.add_child(panel)
    _add_label(panel, "E445: THE LAST ERA", 30)
    _add_label(panel, "آخرین عصر | کمپین علمی‌تخیلی", 20)
    _add_button(panel, "شروع فصل اول", "_start_chapter", [1])
    _add_button(panel, "ادامه داستان", "_continue_game", [])
    _add_button(panel, "انتخاب فصل", "_chapter_select", [])
    _add_button(panel, "میدان بقا", "_start_survival", [])
    _add_button(panel, "ارتقای سلاح", "_show_upgrades", [])
    _add_button(panel, "آمار", "_show_stats", [])
    _add_button(panel, "تنظیمات", "_show_settings", [])
    _add_button(panel, "خروج", "_quit_game", [])

func _show_pause_menu() -> void:
    _clear_menu()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    panel.anchor_left = 0.28
    panel.anchor_right = 0.72
    panel.anchor_top = 0.25
    panel.anchor_bottom = 0.75
    menu_layer.add_child(panel)
    _add_label(panel, "بازی متوقف شد", 26)
    _add_button(panel, "ادامه", "_resume", [])
    _add_button(panel, "ذخیره", "_save_game", [])
    _add_button(panel, "بازگشت به منو", "_return_menu", [])

func _prepare_menu_panel(panel) -> void:
    if panel.has_meta("e445_styled"):
        return
    panel.set_meta("e445_styled", true)
    panel.anchor_left = 0.22
    panel.anchor_right = 0.78
    panel.anchor_top = 0.055
    panel.anchor_bottom = 0.945
    panel.margin_left = 22
    panel.margin_right = -22
    panel.margin_top = 18
    panel.margin_bottom = -18
    panel.rect_min_size = Vector2(420, 0)
    panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    panel.add_constant_override("separation", 8)

    var backdrop = ColorRect.new()
    backdrop.color = Color(0.008, 0.014, 0.027, 1.0)
    backdrop.anchor_right = 1.0
    backdrop.anchor_bottom = 1.0
    backdrop.mouse_filter = Control.MOUSE_FILTER_IGNORE
    menu_layer.add_child(backdrop)
    menu_layer.move_child(backdrop, 0)

    var card = Panel.new()
    card.anchor_left = 0.22
    card.anchor_right = 0.78
    card.anchor_top = 0.055
    card.anchor_bottom = 0.945
    card.margin_left = 0
    card.margin_right = 0
    card.margin_top = 0
    card.margin_bottom = 0
    var card_style = StyleBoxFlat.new()
    card_style.bg_color = Color(0.025, 0.045, 0.075, 0.97)
    card_style.border_color = Color(0.08, 0.72, 0.86, 0.9)
    card_style.set_border_width_all(2)
    card_style.set_corner_radius_all(8)
    card_style.shadow_color = Color(0.0, 0.0, 0.0, 0.55)
    card_style.shadow_size = 12
    card.add_stylebox_override("panel", card_style)
    card.mouse_filter = Control.MOUSE_FILTER_IGNORE
    menu_layer.add_child(card)
    menu_layer.move_child(card, 1)
    menu_layer.move_child(panel, menu_layer.get_child_count() - 1)

func _add_label(parent, value: String, size: int) -> void:
    if parent is VBoxContainer:
        _prepare_menu_panel(parent)
    var label = Label.new()
    label.text = value
    label.align = Label.ALIGN_CENTER
    label.valign = Label.VALIGN_CENTER
    label.rect_min_size = Vector2(0, max(30, size + 12))
    label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    label.add_color_override("font_color", Color(0.86, 0.94, 1.0))
    label.add_color_override("font_color_shadow", Color(0.0, 0.0, 0.0, 0.9))
    label.add_constant_override("shadow_offset_x", 1)
    label.add_constant_override("shadow_offset_y", 2)
    parent.add_child(label)

func _add_button(parent, value: String, method_name: String, arguments: Array = []) -> void:
    var button = Button.new()
    button.text = value
    button.align = Button.ALIGN_CENTER
    button.rect_min_size = Vector2(0, 44)
    button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
    button.focus_mode = Control.FOCUS_ALL
    var normal = StyleBoxFlat.new()
    normal.bg_color = Color(0.055, 0.105, 0.15, 1.0)
    normal.border_color = Color(0.08, 0.48, 0.62, 1.0)
    normal.set_border_width_all(1)
    normal.set_corner_radius_all(5)
    normal.content_margin_left = 12
    normal.content_margin_right = 12
    var hover = StyleBoxFlat.new()
    hover.bg_color = Color(0.08, 0.25, 0.32, 1.0)
    hover.border_color = Color(0.15, 0.9, 1.0, 1.0)
    hover.set_border_width_all(2)
    hover.set_corner_radius_all(5)
    var pressed = StyleBoxFlat.new()
    pressed.bg_color = Color(0.12, 0.34, 0.39, 1.0)
    pressed.border_color = Color(0.35, 0.95, 1.0, 1.0)
    pressed.set_border_width_all(2)
    pressed.set_corner_radius_all(5)
    button.add_stylebox_override("normal", normal)
    button.add_stylebox_override("hover", hover)
    button.add_stylebox_override("pressed", pressed)
    button.add_stylebox_override("focus", hover)
    button.add_color_override("font_color", Color(0.88, 0.96, 1.0))
    button.add_color_override("font_color_hover", Color(1.0, 1.0, 1.0))
    button.add_color_override("font_color_pressed", Color(1.0, 1.0, 1.0))
    button.connect("pressed", self, "_call_menu_method", [method_name, arguments])
    parent.add_child(button)

func _call_menu_method(method_name: String, arguments: Array) -> void:
    callv(method_name, arguments)

func _clear_menu() -> void:
    if menu_layer != null and is_instance_valid(menu_layer):
        menu_layer.queue_free()
    menu_layer = null

func _start_chapter(number: int) -> void:
    chapter = clamp(number, 1, 8)
    survival = false
    _start_world()

func _continue_game() -> void:
    chapter = clamp(int(progress.get("current_chapter", 1)), 1, 8)
    _start_world(true)

func _chapter_select() -> void:
    _clear_menu()
    var panel = VBoxContainer.new()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    menu_layer.add_child(panel)
    _add_label(panel, "انتخاب فصل", 24)
    for i in range(8):
        if i + 1 <= int(progress.get("unlocked_chapter", 1)):
            _add_button(panel, "%d - %s" % [i + 1, CHAPTERS[i]], "_start_chapter", [i + 1])
    _add_button(panel, "بازگشت", "show_main_menu", [])

func _start_survival() -> void:
    survival = true
    chapter = 1
    survival_wave = 0
    _start_world()

func _show_settings() -> void:
    _clear_menu()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    menu_layer.add_child(panel)
    _add_label(panel, "تنظیمات", 24)
    _add_label(panel, "کیفیت فعلی: %s" % ["پایین", "متوسط", "بالا"][int(settings.get("quality", 0))], 18)
    _add_button(panel, "کیفیت پایین", "_set_quality", [0])
    _add_button(panel, "کیفیت متوسط", "_set_quality", [1])
    _add_button(panel, "کیفیت بالا", "_set_quality", [2])
    _add_label(panel, "سختی فعلی: %s" % ["داستانی", "معمولی", "سخت"][difficulty], 18)
    _add_button(panel, "سختی داستانی", "_set_difficulty", [0])
    _add_button(panel, "سختی معمولی", "_set_difficulty", [1])
    _add_button(panel, "سختی سخت", "_set_difficulty", [2])
    _add_button(panel, "بازگشت", "show_main_menu", [])


func _show_upgrades() -> void:
    _clear_menu()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    panel.anchor_left = 0.2
    panel.anchor_right = 0.8
    panel.anchor_top = 0.2
    panel.anchor_bottom = 0.8
    menu_layer.add_child(panel)
    var level = int(progress.get("weapon_level", 0))
    var cost = 100 + level * 125
    _add_label(panel, "ارتقای سلاح | سطح %d از ۵" % level, 22)
    _add_label(panel, "اعتبار: %d V-Credits" % credits, 18)
    if level < 5:
        _add_button(panel, "افزایش آسیب سلاح‌ها — %d اعتبار" % cost, "_buy_upgrade", [])
    else:
        _add_label(panel, "تمام ارتقاها کامل شده‌اند", 18)
    _add_button(panel, "بازگشت", "show_main_menu", [])

func _buy_upgrade() -> void:
    var level = int(progress.get("weapon_level", 0))
    if level >= 5:
        _subtitle("ارتقا به حداکثر رسیده است", 2.0)
        return
    var cost = 100 + level * 125
    if credits < cost:
        _subtitle("V-Credits کافی نیست", 2.0)
        return
    credits -= cost
    progress["weapon_level"] = level + 1
    _save_game()
    _subtitle("سلاح ارتقا یافت؛ آسیب بیشتر شد!", 2.0)
    _show_upgrades()

func _set_quality(value: int) -> void:
    settings["quality"] = clamp(value, 0, 2)
    OS.set_window_size(Vector2(800, 600) if value == 0 else (Vector2(1024, 768) if value == 1 else Vector2(1280, 720)))
    progress["quality"] = int(settings["quality"])
    _save_game()
    _show_settings()
func _set_difficulty(value: int) -> void:
    difficulty = clamp(value, 0, 2)
    progress["difficulty"] = difficulty
    _save_game()
    _show_settings()
func _quit_game() -> void:
    get_tree().quit()

func _start_world(resume := false) -> void:
    _clear_menu()
    enemies.clear()
    pickups.clear()
    chapter_progress = 0
    objective_required = 7 if chapter == 4 else (3 if chapter == 5 or chapter == 6 else (1 if chapter == 7 else 0))
    echoes_found = int(progress.get("memory_fragments", 0))
    finished = false
    paused = false
    for child in get_children():
        if child != save_system:
            child.queue_free()
    player = KinematicBody.new()
    player.name = "E445_Player"
    var collision = CollisionShape.new()
    var capsule = CapsuleShape.new()
    capsule.radius = 0.42
    capsule.height = 1.8
    collision.shape = capsule
    player.add_child(collision)
    add_child(player)
    player.translation = Vector3(0, 1, 0)
    camera = Camera.new()
    camera.name = "PlayerCamera"
    camera.translation = Vector3(0, 0.55, 0)
    camera.fov = 75.0
    camera.near = 0.05
    camera.far = 220.0
    player.add_child(camera)
    camera.make_current()
    camera.current = true
    _build_floor()
    _setup_lighting()
    _build_chapter()
    if survival:
        _start_survival_wave()
    else:
        _spawn_enemies(4 + chapter)
    _create_hud()
    objective = "هدف: منطقه را پاکسازی کن و به خروجی برس"
    _subtitle(LORE[chapter - 1], 5.0)
    if resume:
        var snapshot = save_system.load_checkpoint(chapter)
        if not snapshot.empty():
            player.translation = snapshot.position
            health = snapshot.health
            fuel = snapshot.fuel
            weapon = snapshot.weapon
            pulse_ammo = snapshot.pulse_ammo
            pulse_reserve = snapshot.pulse_reserve
            shotgun_ammo = snapshot.shotgun_ammo
            shotgun_reserve = snapshot.shotgun_reserve
    # Reassert the active camera only after the world and player are inside the live scene tree.
    camera.current = true
    camera.make_current()
    call_deferred("_confirm_game_camera")
    Input.set_mouse_mode(Input.MOUSE_MODE_CAPTURED)

func _confirm_game_camera() -> void:
    if camera != null and is_instance_valid(camera) and is_inside_tree():
        camera.current = true
        camera.make_current()

func _setup_lighting() -> void:
    var world = WorldEnvironment.new()
    world.name = "WorldEnvironment"
    var environment = Environment.new()
    environment.background_mode = Environment.BG_COLOR
    environment.background_color = Color(0.025, 0.035, 0.055)
    environment.ambient_light_color = Color(0.62, 0.68, 0.78)
    environment.ambient_light_energy = 1.0
    environment.fog_enabled = false
    world.environment = environment
    add_child(world)
    VisualServer.set_default_clear_color(Color(0.025, 0.035, 0.055))
    var sun = DirectionalLight.new()
    sun.rotation_degrees = Vector3(-48, -32, 0)
    sun.light_color = Color(0.62, 0.72, 0.9)
    sun.light_energy = 0.72
    sun.shadow_enabled = int(settings.get("quality", 0)) >= 2
    add_child(sun)

func _spawn_cover(pos: Vector3, size: Vector3, color: Color) -> void:
    var body = StaticBody.new()
    body.translation = pos
    var collision = CollisionShape.new()
    var box = BoxShape.new()
    box.extents = size * 0.5
    collision.shape = box
    body.add_child(collision)
    var visual = MeshInstance.new()
    var mesh = CubeMesh.new()
    mesh.size = size
    visual.mesh = mesh
    var material = SpatialMaterial.new()
    material.albedo_color = color
    material.roughness = 0.92
    visual.set_surface_material(0, material)
    body.add_child(visual)
    add_child(body)

func _build_floor() -> void:
    var floor_body = StaticBody.new()
    var shape = CollisionShape.new()
    var box = BoxShape.new()
    box.extents = Vector3(45, 0.5, 45)
    shape.shape = box
    floor_body.add_child(shape)
    var mesh_instance = MeshInstance.new()
    var mesh = CubeMesh.new()
    mesh.size = Vector3(90, 1, 90)
    mesh_instance.mesh = mesh
    var mat = SpatialMaterial.new()
    mat.albedo_color = Color(0.045, 0.055, 0.075)
    mesh_instance.set_surface_material(0, mat)
    floor_body.add_child(mesh_instance)
    floor_body.translation.y = -0.5
    add_child(floor_body)
    var pillar_count = 10 if int(settings.get("quality", 0)) == 0 else 18
    for i in range(pillar_count):
        var pillar = MeshInstance.new()
        var pm = CubeMesh.new()
        pm.size = Vector3(1.3, rand_range(2.5, 7.0), 1.3)
        pillar.mesh = pm
        var material = SpatialMaterial.new()
        material.albedo_color = Color(0.12, 0.16, 0.21)
        pillar.set_surface_material(0, material)
        pillar.translation = Vector3(rand_range(-25, 25), pm.size.y * 0.5, rand_range(-25, 25))
        add_child(pillar)

func _build_chapter() -> void:
    var colors = [Color(0.1,0.3,0.42), Color(0.3,0.12,0.12), Color(0.2,0.18,0.36),
        Color(0.45,0.3,0.08), Color(0.28,0.08,0.08), Color(0.08,0.2,0.24),
        Color(0.18,0.12,0.32), Color(0.45,0.35,0.18)]
    var title = _make_label_3d(CHAPTERS[chapter - 1], Vector3(0, 5, -16), colors[chapter - 1])
    add_child(title)
    for i in range(10):
        var side = -1.0 if i % 2 == 0 else 1.0
        var x = side * (8.0 + float(i / 2) * 3.2)
        var z = -6.0 - float(i % 5) * 6.0
        var height = 2.8 + float((i + chapter) % 4) * 1.35
        var block_color = colors[chapter - 1].linear_interpolate(Color(0.12, 0.15, 0.2), 0.45)
        _spawn_cover(Vector3(x, height * 0.5, z), Vector3(2.2, height, 2.2), block_color)
    _spawn_cover(Vector3(0, 0.65, -14), Vector3(8, 1.3, 2.0), colors[chapter - 1])
    if chapter == 1:
        _spawn_cover(Vector3(-7, 2.0, -18), Vector3(2, 4, 22), colors[chapter - 1].darkened(0.25))
        _spawn_cover(Vector3(7, 2.0, -18), Vector3(2, 4, 22), colors[chapter - 1].darkened(0.25))
    elif chapter == 2:
        for i in range(5):
            _spawn_cover(Vector3(-18 + i * 9, 3, -22), Vector3(5, 6, 2), colors[chapter - 1].darkened(0.2))
    elif chapter == 3:
        for i in range(4):
            _spawn_cover(Vector3(-12 + i * 8, 2.4, -18), Vector3(2, 4.8, 16), colors[chapter - 1].darkened(0.2))
    elif chapter == 4:
        for i in range(7):
            _spawn_cover(Vector3(-18 + i * 6, 3.2, -24), Vector3(0.8, 6.4, 0.8), colors[chapter - 1].lightened(0.25))
        objective = "هدف: هفت مُهر را فعال کن"
        for i in range(7):
            _spawn_pickup(Vector3(-15 + i * 5, 0.8, -10 - (i % 2) * 5), "gate", i)
    elif chapter == 5:
        _spawn_cover(Vector3(-13, 4, -18), Vector3(3, 8, 18), colors[chapter - 1].darkened(0.25))
        _spawn_cover(Vector3(13, 4, -18), Vector3(3, 8, 18), colors[chapter - 1].darkened(0.25))
        objective = "هدف: سه پایانه آرشیو را فعال کن"
        for i in range(3):
            _spawn_pickup(Vector3(-8 + i * 8, 0.8, -12), "terminal", i)
    elif chapter == 6:
        for i in range(6):
            _spawn_cover(Vector3(-20 + i * 8, 1.8, -25 + (i % 2) * 8), Vector3(2.5, 3.6, 2.5), colors[chapter - 1].lightened(0.15))
        objective = "هدف: سه قطعه فرمان را جمع کن"
        for i in range(3):
            _spawn_pickup(Vector3(-8 + i * 8, 0.8, -12), "shard", i)
    elif chapter == 7:
        _spawn_cover(Vector3(-10, 5, -22), Vector3(1.2, 10, 18), colors[chapter - 1].lightened(0.15))
        _spawn_cover(Vector3(10, 5, -22), Vector3(1.2, 10, 18), colors[chapter - 1].lightened(0.15))
        objective = "هدف: انتخاب کن؛ خاطرات یا رهایی"
        _spawn_pickup(Vector3(-4, 0.8, -12), "choice_memory", 1)
        _spawn_pickup(Vector3(4, 0.8, -12), "choice_release", 2)
    elif chapter == 8:
        _spawn_cover(Vector3(-6, 3.5, -24), Vector3(2, 7, 2), colors[chapter - 1].lightened(0.3))
        _spawn_cover(Vector3(6, 3.5, -24), Vector3(2, 7, 2), colors[chapter - 1].lightened(0.3))
        _spawn_cover(Vector3(0, 7, -30), Vector3(16, 1, 1), colors[chapter - 1].lightened(0.3))
        objective = "هدف: نگهبان سپیده‌دم را شکست بده"
    for i in range(3):
        _spawn_pickup(Vector3(-12 + i * 12, 0.65, 8), "echo", i)
    _spawn_pickup(Vector3(-18, 0.65, 4), "medkit", 0)
    _spawn_pickup(Vector3(18, 0.65, 4), "blood", 0)
    _spawn_pickup(Vector3(0, 0.65, 12), "ammo", 0)

func _make_label_3d(text_value: String, pos: Vector3, color: Color) -> MeshInstance:
    # Godot 3 has no built-in 3D text node; use a deliberate illuminated chapter sign.
    var sign_mesh = MeshInstance.new()
    var panel_mesh = CubeMesh.new()
    panel_mesh.size = Vector3(8.0, 2.4, 0.22)
    sign_mesh.mesh = panel_mesh
    sign_mesh.translation = pos
    var material = SpatialMaterial.new()
    material.albedo_color = Color(0.018, 0.035, 0.06)
    material.emission_enabled = true
    material.emission = color * 0.22
    material.roughness = 0.72
    sign_mesh.set_surface_material(0, material)
    return sign_mesh

func _spawn_enemies(count: int) -> void:
    for i in range(count):
        var enemy = KinematicBody.new()
        enemy.set_script(EnemyScript)
        add_child(enemy)
        enemy.translation = Vector3(rand_range(-18, 18), 0, rand_range(-20, -5))
        enemy.setup(self, 55 + chapter * 8, 8 + chapter, i % 3, false, false)
        enemies.append(enemy)
    var boss = KinematicBody.new()
    boss.set_script(EnemyScript)
    add_child(boss)
    boss.translation = Vector3(0, 0, -25)
    boss.setup(self, 240 + chapter * 35, 15 + chapter * 2, 2, true, true)
    enemies.append(boss)
    boss_health = 240 + chapter * 35
    boss_max_health = boss_health
    boss_phase = 1
    _subtitle("باس منطقه: " + BOSS_NAMES[chapter - 1], 4.0)

func _spawn_pickup(pos: Vector3, kind: String, index: int) -> void:
    var area = Area.new()
    area.translation = pos
    area.set_meta("kind", kind)
    area.set_meta("index", index)
    var shape = CollisionShape.new()
    var sphere = SphereShape.new()
    sphere.radius = 1.15
    shape.shape = sphere
    area.add_child(shape)
    var mesh = MeshInstance.new()
    var visual = SphereMesh.new()
    visual.radius = 0.38
    mesh.mesh = visual
    var mat = SpatialMaterial.new()
    mat.albedo_color = Color(0.15, 0.85, 0.95) if kind == "echo" else Color(0.9, 0.65, 0.1)
    mesh.set_surface_material(0, mat)
    area.add_child(mesh)
    add_child(area)
    pickups.append(area)

func _create_hud() -> void:
    hud = CanvasLayer.new()
    add_child(hud)
    var top = Label.new()
    top.rect_position = Vector2(12, 10)
    top.rect_size = Vector2(780, 30)
    top.add_color_override("font_color", Color(0.78, 0.94, 1.0))
    top.add_color_override("font_color_shadow", Color(0.0, 0.0, 0.0, 1.0))
    top.add_constant_override("shadow_offset_x", 1)
    top.add_constant_override("shadow_offset_y", 1)
    hud.add_child(top)
    hud_label = top
    var sub = Label.new()
    sub.rect_position = Vector2(70, 500)
    sub.rect_size = Vector2(660, 64)
    sub.align = Label.ALIGN_CENTER
    sub.valign = Label.VALIGN_CENTER
    sub.autowrap = true
    sub.add_color_override("font_color", Color(1.0, 0.82, 0.58))
    sub.add_color_override("font_color_shadow", Color(0.0, 0.0, 0.0, 1.0))
    hud.add_child(sub)
    subtitle_label = sub
    var bossbar = Label.new()
    bossbar.rect_position = Vector2(250, 44)
    bossbar.rect_size = Vector2(300, 28)
    bossbar.align = Label.ALIGN_CENTER
    bossbar.add_color_override("font_color", Color(1.0, 0.28, 0.3))
    bossbar.add_color_override("font_color_shadow", Color(0.0, 0.0, 0.0, 1.0))
    hud.add_child(bossbar)
    boss_label = bossbar
    var cross = Label.new()
    cross.text = "+"
    cross.rect_position = Vector2(390, 280)
    cross.rect_size = Vector2(20, 30)
    cross.align = Label.ALIGN_CENTER
    cross.add_color_override("font_color", Color(0.45, 0.95, 1.0))
    hud.add_child(cross)

func _attack() -> void:
    if attack_cd > 0:
        return
    if weapon == 1 and pulse_ammo <= 0:
        _subtitle("مهمات تفنگ پالس تمام شده؛ R برای بارگذاری", 1.5)
        return
    if weapon == 2 and shotgun_ammo <= 0:
        _subtitle("مهمات شات‌گان تمام شده؛ R برای بارگذاری", 1.5)
        return
    attack_cd = 0.28 if weapon == 0 else 0.55
    var from = camera.global_transform.origin
    var to = from - camera.global_transform.basis.z * (3.0 if weapon == 0 else 35.0)
    var space = get_world().direct_space_state
    var result = space.intersect_ray(from, to, [player])
    if result and result.collider is E445Enemy:
        var amount = 36.0 if weapon == 0 else (22.0 if weapon == 1 else 55.0)
        var boost = 1.75 if overdrive_time > 0.0 else 1.0
        result.collider.take_damage(amount * boost * (1.0 + float(progress.get("weapon_level", 0)) * 0.18))
    if weapon == 1:
        pulse_ammo -= 1
    elif weapon == 2:
        shotgun_ammo -= 1

func _reload() -> void:
    if weapon == 1 and pulse_reserve > 0:
        var need = 30 - pulse_ammo
        var rounds_to_load = min(need, pulse_reserve)
        pulse_ammo += rounds_to_load
        pulse_reserve -= rounds_to_load
    elif weapon == 2 and shotgun_reserve > 0:
        var need = 6 - shotgun_ammo
        var rounds_to_load = min(need, shotgun_reserve)
        shotgun_ammo += rounds_to_load
        shotgun_reserve -= rounds_to_load

func _interact() -> void:
    for item in pickups:
        if not is_instance_valid(item):
            continue
        if player.global_transform.origin.distance_to(item.global_transform.origin) < 2.5:
            var kind = str(item.get_meta("kind"))
            if kind == "echo":
                var echo_key = "echo_%d_%d" % [chapter, int(item.get_meta("index"))]
                if not bool(progress.get(echo_key, false)):
                    echoes_found += 1
                    credits += 40
                    progress[echo_key] = true
                    progress["memory_fragments"] = echoes_found
                    _subtitle("پژواک خاطره بازیابی شد؛ ۴۰ اعتبار دریافت کردی: " + LORE[chapter - 1], 3.5)
                else:
                    _subtitle("این خاطره را قبلاً بازیابی کرده‌ای.", 1.8)
            elif kind == "gate" or kind == "terminal" or kind == "shard":
                chapter_progress += 1
                _subtitle("بخش مأموریت فعال شد", 1.5)
            elif kind == "choice_memory":
                story_choice = 1
                progress["story_choice"] = 1
                _subtitle("خاطرات را حفظ می‌کنی", 2.5)
            elif kind == "choice_release":
                story_choice = 2
                progress["story_choice"] = 2
                _subtitle("از زنجیر خاطرات رها می‌شوی", 2.5)
            elif kind == "medkit":
                var healed = min(40.0, 100.0 - health)
                health += healed
                _subtitle("ترمیم‌گر نانو: %d واحد سلامت بازیابی شد" % int(healed), 2.0)
            elif kind == "blood":
                fuel = min(100.0, fuel + 30.0)
                _subtitle("سلول خون: ۳۰ واحد سوخت دریافت شد", 2.0)
            elif kind == "ammo":
                pulse_reserve += 45
                shotgun_reserve += 12
                _subtitle("مهمات ذخیره دریافت شد", 2.0)
            pickups.erase(item)
            item.queue_free()
            _save_game()
            return

func is_boss_vulnerable() -> bool:
    if chapter == 4 or chapter == 5 or chapter == 6:
        return chapter_progress >= objective_required
    if chapter == 7:
        return story_choice != 0
    return true

func enemy_damaged(enemy, amount: float) -> void:
    if enemy != null and enemy.boss:
        boss_health = max(0.0, enemy.health)
        if boss_health > 0.0 and boss_health < boss_max_health * 0.5 and boss_phase == 1:
            boss_phase = 2
            enemy.enraged = true
            enemy.damage *= 1.35
            enemy.move_speed *= 1.2
            _subtitle("نگهبان خشمگین شد؛ حملاتش سریع‌تر و مرگبارتر شدند!", 2.5)

func enemy_killed(enemy) -> void:
    enemies.erase(enemy)
    kills += 1
    credits += 35
    fuel = min(100.0, fuel + 35.0)
    progress["kills"] = int(progress.get("kills", 0)) + 1
    if enemy.boss:
        boss_health = 0
        if survival:
            progress["survival_best_wave"] = max(int(progress.get("survival_best_wave", 0)), survival_wave)
            _subtitle("قهرمان موج %d شکست خورد!" % survival_wave, 2.5)
        else:
            progress["bosses"] = int(progress.get("bosses", 0)) + 1
            _subtitle("نگهبان شکست خورد. مسیر باز شد.", 3.0)
            _chapter_complete()
    _save_game()

func damage_player(amount: float, line: String) -> void:
    if parry_time > 0:
        _subtitle("دفع دقیق! ضدحمله!", 1.0)
        for enemy in enemies:
            if is_instance_valid(enemy) and enemy.boss:
                enemy.take_damage(24.0)
        return
    difficulty = clamp(difficulty, 0, 2)
    health -= amount * [0.72, 1.0, 1.35][difficulty]
    _subtitle(line, 1.2)
    if health <= 0:
        progress["deaths"] = int(progress.get("deaths", 0)) + 1
        health = 70
        var checkpoint = save_system.load_checkpoint(chapter)
        player.translation = checkpoint.get("position", Vector3(0, 1, 0))
        _save_game()

func _chapter_complete() -> void:
    if chapter == 8:
        finished = true
        victory = true
        progress["unlocked_chapter"] = 8
        progress["current_chapter"] = 8
        _save_game()
        _show_ending_screen()
    else:
        progress["unlocked_chapter"] = max(int(progress.get("unlocked_chapter", 1)), chapter + 1)
        _save_game()
        progress["current_chapter"] = chapter + 1
        save_system.save_progress(progress)
        paused = true
        Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
        _show_chapter_clear()

func _show_chapter_clear() -> void:
    _clear_menu()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    panel.anchor_left = 0.2
    panel.anchor_right = 0.8
    panel.anchor_top = 0.25
    panel.anchor_bottom = 0.75
    menu_layer.add_child(panel)
    _add_label(panel, "فصل %d کامل شد!" % chapter, 28)
    _add_label(panel, "مسیر فصل بعدی باز شد.", 18)
    _add_button(panel, "ادامه به فصل بعد", "_next_chapter", [])
    _add_button(panel, "ذخیره و بازگشت به منو", "_return_menu", [])

func _next_chapter() -> void:
    _start_chapter(min(8, chapter + 1))

func _show_ending_screen() -> void:
    _clear_menu()
    Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    panel.anchor_left = 0.15
    panel.anchor_right = 0.85
    panel.anchor_top = 0.2
    panel.anchor_bottom = 0.8
    menu_layer.add_child(panel)
    _add_label(panel, "E445: THE LAST ERA", 30)
    var ending_line = "E445 به انسان تبدیل شد."
    var choice_line = "خاطرات بشریت را حفظ کردی." if story_choice == 1 else ("از گذشته رها شدی و آینده‌ای تازه ساختی." if story_choice == 2 else "سرنوشت جهان را بدون انتخاب ثبت‌شده به پایان رساندی.")
    _add_label(panel, ending_line, 24)
    _add_label(panel, choice_line, 20)
    _add_label(panel, "آخرین عصر آغاز می‌شود.", 18)
    _add_button(panel, "بازگشت به منوی اصلی", "_return_menu", [])

func _save_game() -> void:
    progress["current_chapter"] = chapter
    progress["credits"] = credits
    progress["story_choice"] = story_choice
    progress["difficulty"] = difficulty
    progress["quality"] = int(settings.get("quality", 0))
    progress["kills"] = kills
    save_system.save_progress(progress)
    if player != null and is_instance_valid(player):
        save_system.save_checkpoint(chapter, player.translation, health, fuel, weapon,
            pulse_ammo, pulse_reserve, shotgun_ammo, shotgun_reserve)

func _resume() -> void:
    paused = false
    _clear_menu()
    Input.set_mouse_mode(Input.MOUSE_MODE_CAPTURED)
func _hide_menu() -> void:
    _clear_menu()
func _save_and_menu() -> void:
    _save_game()
    _return_menu()
func _save_and_resume() -> void:
    _save_game()
    _resume()
func _save_menu_action() -> void:
    _save_game()
func _return_menu() -> void:
    _save_game()
    Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
    player = null
    finished = false
    paused = false
    show_main_menu()
func _save_settings() -> void:
    _save_game()
func _save_game_button() -> void:
    _save_game()
    _subtitle("بازی ذخیره شد", 1.5)
func _subtitle(value: String, duration: float) -> void:
    subtitle_text = value
    subtitle_time = duration
func _start_survival_wave() -> void:
    survival_wave += 1
    survival_intermission = 0.0
    boss_health = 0
    boss_max_health = 0
    _subtitle("موج بقا %d از ۱۰ — آماده باش!" % survival_wave, 2.5)
    _spawn_enemies(min(3 + survival_wave, 8))
func _update_survival() -> void:
    if survival and enemies.empty() and survival_wave < 10:
        if survival_intermission <= 0.0:
            survival_intermission = 3.0
            _subtitle("موج پاکسازی شد؛ موج بعدی تا ۳ ثانیه دیگر آغاز می‌شود.", 2.8)
        else:
            survival_intermission -= get_process_delta_time()
            if survival_intermission <= 0.0:
                _start_survival_wave()
    elif survival and enemies.empty() and survival_wave >= 10 and not finished:
        finished = true
        victory = true
        Input.set_mouse_mode(Input.MOUSE_MODE_VISIBLE)
        _clear_menu()
        menu_layer = CanvasLayer.new()
        add_child(menu_layer)
        var panel = VBoxContainer.new()
        menu_layer.add_child(panel)
        _add_label(panel, "میدان بقا پاکسازی شد!", 28)
        _add_label(panel, "ده موج را زنده ماندی. رکوردت ثبت شد.", 18)
        _add_button(panel, "بازگشت به منوی اصلی", "_return_menu", [])
func _set_story_choice(value: int) -> void:
    story_choice = value
    progress["story_choice"] = value
    _save_game()
func _show_stats() -> void:
    _clear_menu()
    menu_layer = CanvasLayer.new()
    add_child(menu_layer)
    var panel = VBoxContainer.new()
    menu_layer.add_child(panel)
    _add_label(panel, "آمار: کشتار %d | باس %d | پژواک %d" % [kills, int(progress.get("bosses", 0)), echoes_found], 20)
    _add_button(panel, "بازگشت", "show_main_menu", [])
func _start_boss_phase() -> void:
    boss_phase = 2
    _subtitle("نگهبان خشمگین شد!", 2.0)
func _update_boss_phase() -> void:
    if boss_health > 0 and boss_health < boss_max_health * 0.5 and boss_phase == 1:
        boss_phase = 2
        _start_boss_phase()
func _on_boss_defeated() -> void:
    _chapter_complete()
