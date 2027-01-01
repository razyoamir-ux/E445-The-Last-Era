extends Node3D

const WALK_SPEED := 4.2
const SPRINT_SPEED := 6.2
const MOUSE_SENS := 0.0022
const MAX_FUSES := 3

var player: CharacterBody3D
var camera: Camera3D
var flashlight: SpotLight3D
var monster: Node3D
var hud: CanvasLayer
var objective_label: Label
var status_label: Label
var stamina_bar: ProgressBar
var flashlight_charge_label: Label
var flashlight_charge := 100.0
var message_label: Label
var menu_root: Control
var game_started := false
var game_over := false
var won := false
var fuses := 0
var stamina := 100.0
var monster_active := false
var monster_speed := 2.15
var flicker_timer := 0.0
var message_timer := 0.0
var interactables: Array[Node3D] = []
var fuse_nodes: Array[Node3D] = []
var exit_door: Node3D
var world_environment: WorldEnvironment
var rng := RandomNumberGenerator.new()
var monster_navigation := AStarGrid2D.new()
var monster_path: Array[Vector2i] = []
var monster_path_index := 0
var monster_path_timer := 0.0

func _ready() -> void:
	rng.randomize()
	_setup_input()
	_build_world()
	_build_player()
	_build_monster()
	_build_hud()
	_show_menu()

func _setup_input() -> void:
	_bind_key("move_forward", KEY_W)
	_bind_key("move_back", KEY_S)
	_bind_key("move_left", KEY_A)
	_bind_key("move_right", KEY_D)
	_bind_key("sprint", KEY_SHIFT)
	_bind_key("interact", KEY_E)
	_bind_key("pause_game", KEY_ESCAPE)
	_bind_key("flashlight", KEY_F)

func _bind_key(action: String, key: Key) -> void:
	if not InputMap.has_action(action):
		InputMap.add_action(action)
	var event := InputEventKey.new()
	event.physical_keycode = key
	InputMap.action_add_event(action, event)

func _build_world() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.12, 0.16, 0.22)
	env.ambient_light_energy = 0.22
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.fog_enabled = true
	env.fog_light_color = Color(0.025, 0.035, 0.05)
	env.fog_density = 0.035
	world_environment = WorldEnvironment.new()
	world_environment.environment = env
	add_child(world_environment)

	var key_light := DirectionalLight3D.new()
	key_light.rotation_degrees = Vector3(-55, -25, 0)
	key_light.light_energy = 0.12
	key_light.shadow_enabled = false
	add_child(key_light)

	# A compact abandoned research facility built from low-poly geometry.
	_make_box("Main floor", Vector3(0, -0.25, 0), Vector3(34, 0.5, 34), Color(0.075, 0.085, 0.095))
	_make_box("Ceiling", Vector3(0, 4.2, 0), Vector3(34, 0.35, 34), Color(0.045, 0.052, 0.06))
	_make_box("North wall", Vector3(0, 2, -17), Vector3(34, 4, 0.5), Color(0.12, 0.14, 0.16))
	_make_box("South wall", Vector3(0, 2, 17), Vector3(34, 4, 0.5), Color(0.12, 0.14, 0.16))
	_make_box("West wall", Vector3(-17, 2, 0), Vector3(0.5, 4, 34), Color(0.12, 0.14, 0.16))
	_make_box("East wall", Vector3(17, 2, 0), Vector3(0.5, 4, 34), Color(0.12, 0.14, 0.16))

	# Partition walls create a small looping exploration route.
	_make_box("Partition A", Vector3(-7, 2, -7), Vector3(0.45, 4, 13), Color(0.09, 0.105, 0.12))
	_make_box("Partition B", Vector3(5, 2, -9), Vector3(0.45, 4, 12), Color(0.09, 0.105, 0.12))
	_make_box("Partition C", Vector3(-1, 2, 5), Vector3(12, 4, 0.45), Color(0.09, 0.105, 0.12))
	_make_box("Partition D", Vector3(10, 2, 7), Vector3(0.45, 4, 10), Color(0.09, 0.105, 0.12))
	_make_box("Lab divider", Vector3(-11, 2, 8), Vector3(10, 4, 0.45), Color(0.09, 0.105, 0.12))

	# Structural columns and warning stripes.
	for p in [Vector3(-14, 1.5, -14), Vector3(14, 1.5, -14), Vector3(-14, 1.5, 14), Vector3(14, 1.5, 14), Vector3(0, 1.5, -14), Vector3(0, 1.5, 14)]:
		_make_box("Support column", p, Vector3(0.65, 3, 0.65), Color(0.16, 0.17, 0.18))
	for i in range(8):
		var z := -13.0 + float(i) * 3.6
		_make_box("Ceiling strip", Vector3(0, 3.96, z), Vector3(2.8, 0.035, 0.08), Color(0.22, 0.12, 0.08), true)

	_add_light(Vector3(-12, 3.2, -12), Color(0.35, 0.52, 0.72), 0.8, 8.0)
	_add_light(Vector3(10, 3.2, -12), Color(0.65, 0.12, 0.08), 0.65, 7.0)
	_add_light(Vector3(11, 3.2, 11), Color(0.2, 0.42, 0.55), 0.8, 8.0)
	_add_light(Vector3(-11, 3.2, 11), Color(0.55, 0.12, 0.1), 0.65, 7.0)
	_add_light(Vector3(0, 3.1, 0), Color(0.55, 0.58, 0.62), 0.5, 6.0)
	_build_monster_navigation()

	_make_terminal(Vector3(-12, 0.7, -11), "ترمینال امنیتی")
	_make_terminal(Vector3(12, 0.7, -11), "اتاق کنترل")
	_make_terminal(Vector3(12, 0.7, 12), "آزمایشگاه")
	_make_exit(Vector3(-12, 0, 12))

	_spawn_fuse(Vector3(-12, 0.65, -4))
	_spawn_fuse(Vector3(11, 0.65, 1))
	_spawn_fuse(Vector3(-2, 0.65, 12))
	_spawn_battery(Vector3(12, 0.55, -2))
	_spawn_battery(Vector3(-12, 0.55, 5))

func _make_material(color: Color, emission := false) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	if emission:
		mat.emission_enabled = true
		mat.emission = color
		mat.emission_energy_multiplier = 1.2
	return mat

func _make_box(label: String, pos: Vector3, size: Vector3, color: Color, emissive := false) -> StaticBody3D:
	var body := StaticBody3D.new()
	body.name = label
	body.position = pos
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	mesh.material_override = _make_material(color, emissive)
	body.add_child(mesh)
	var shape := CollisionShape3D.new()
	var box_shape := BoxShape3D.new()
	box_shape.size = size
	shape.shape = box_shape
	body.add_child(shape)
	add_child(body)
	return body

func _add_light(pos: Vector3, color: Color, energy: float, distance: float) -> void:
	var light := OmniLight3D.new()
	light.position = pos
	light.light_color = color
	light.light_energy = energy
	light.omni_range = distance
	light.shadow_enabled = false
	add_child(light)

func _make_terminal(pos: Vector3, title_text: String) -> void:
	var body := StaticBody3D.new()
	body.position = pos
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(0.9, 1.4, 0.55)
	mesh.mesh = box
	mesh.material_override = _make_material(Color(0.07, 0.1, 0.12))
	body.add_child(mesh)
	var screen := MeshInstance3D.new()
	var screen_mesh := BoxMesh.new()
	screen_mesh.size = Vector3(0.62, 0.42, 0.025)
	screen.mesh = screen_mesh
	screen.position = Vector3(0, 0.35, -0.29)
	screen.material_override = _make_material(Color(0.12, 0.65, 0.72), true)
	body.add_child(screen)
	add_child(body)

func _spawn_fuse(pos: Vector3) -> void:
	var item := Area3D.new()
	item.position = pos
	item.set_meta("kind", "fuse")
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(0.28, 0.55, 0.22)
	mesh.mesh = box
	mesh.material_override = _make_material(Color(0.1, 0.8, 0.92), true)
	item.add_child(mesh)
	var shape := CollisionShape3D.new()
	var sphere := SphereShape3D.new()
	sphere.radius = 1.0
	shape.shape = sphere
	item.add_child(shape)
	add_child(item)
	fuse_nodes.append(item)
	interactables.append(item)

func _spawn_battery(pos: Vector3) -> void:
	var item := Area3D.new()
	item.position = pos
	item.set_meta("kind", "battery")
	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(0.34, 0.3, 0.22)
	mesh.mesh = box
	mesh.material_override = _make_material(Color(0.95, 0.62, 0.12), true)
	item.add_child(mesh)
	var shape := CollisionShape3D.new()
	var sphere := SphereShape3D.new()
	sphere.radius = 1.0
	shape.shape = sphere
	item.add_child(shape)
	add_child(item)
	interactables.append(item)

func _make_exit(pos: Vector3) -> void:
	exit_door = _make_box("Exit door", pos + Vector3(0, 1.5, 0), Vector3(2.2, 3, 0.3), Color(0.18, 0.08, 0.07))
	exit_door.set_meta("exit", true)
	interactables.append(exit_door)

func _build_monster_navigation() -> void:
	monster_navigation.region = Rect2i(0, 0, 34, 34)
	monster_navigation.cell_size = Vector2.ONE
	monster_navigation.offset = Vector2(-17, -17)
	monster_navigation.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_NEVER
	monster_navigation.update()
	for x in range(34):
		for z in range(34):
			var world_x := float(x - 17)
			var world_z := float(z - 17)
			var blocked := absf(world_x) > 15.8 or absf(world_z) > 15.8
			blocked = blocked or (absf(world_x + 7.0) < 0.7 and absf(world_z + 7.0) < 6.8)
			blocked = blocked or (absf(world_x - 5.0) < 0.7 and absf(world_z + 9.0) < 6.3)
			blocked = blocked or (absf(world_z - 5.0) < 0.7 and absf(world_x + 1.0) < 6.3)
			blocked = blocked or (absf(world_x - 10.0) < 0.7 and absf(world_z - 7.0) < 5.3)
			blocked = blocked or (absf(world_z - 8.0) < 0.7 and absf(world_x + 11.0) < 5.3)
			if blocked:
				monster_navigation.set_point_solid(Vector2i(x, z), true)

func _build_player() -> void:
	player = CharacterBody3D.new()
	player.name = "Player"
	player.position = Vector3(0, 1.0, 13)
	var collision := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.34
	capsule.height = 1.8
	collision.shape = capsule
	player.add_child(collision)
	camera = Camera3D.new()
	camera.position = Vector3(0, 0.62, 0)
	camera.current = true
	camera.fov = 78
	player.add_child(camera)
	flashlight = SpotLight3D.new()
	flashlight.position = Vector3(0.12, -0.12, -0.18)
	flashlight.rotation_degrees = Vector3(-4, 0, 0)
	flashlight.light_color = Color(0.78, 0.88, 1.0)
	flashlight.light_energy = 2.1
	flashlight.spot_range = 17
	flashlight.spot_angle = 34
	flashlight.shadow_enabled = false
	camera.add_child(flashlight)
	add_child(player)

func _build_monster() -> void:
	monster = Node3D.new()
	monster.name = "The Watcher"
	monster.position = Vector3(0, 0, -13)
	var body := MeshInstance3D.new()
	var capsule := CapsuleMesh.new()
	capsule.radius = 0.42
	capsule.height = 2.1
	body.mesh = capsule
	body.material_override = _make_material(Color(0.012, 0.016, 0.022))
	body.position.y = 1.05
	monster.add_child(body)
	var head := MeshInstance3D.new()
	var head_mesh := SphereMesh.new()
	head_mesh.radius = 0.31
	head_mesh.height = 0.62
	head.mesh = head_mesh
	head.material_override = _make_material(Color(0.025, 0.03, 0.035))
	head.position = Vector3(0, 2.12, 0)
	monster.add_child(head)
	for x in [-0.12, 0.12]:
		var eye := MeshInstance3D.new()
		var eye_mesh := SphereMesh.new()
		eye_mesh.radius = 0.045
		eye.mesh = eye_mesh
		eye.position = Vector3(x, 2.15, -0.27)
		eye.material_override = _make_material(Color(0.9, 0.035, 0.018), true)
		monster.add_child(eye)
	add_child(monster)
	monster.visible = false

func _build_hud() -> void:
	hud = CanvasLayer.new()
	add_child(hud)
	var panel := ColorRect.new()
	panel.color = Color(0.015, 0.025, 0.035, 0.72)
	panel.position = Vector2(18, 18)
	panel.size = Vector2(330, 112)
	hud.add_child(panel)
	objective_label = _label("هدف: سه فیوز را پیدا کن", 22, Color(0.7, 0.9, 0.95))
	objective_label.position = Vector2(34, 28)
	objective_label.size = Vector2(300, 34)
	hud.add_child(objective_label)
	status_label = _label("فیوزها: ۰ / ۳", 18, Color.WHITE)
	status_label.position = Vector2(34, 65)
	status_label.size = Vector2(280, 28)
	hud.add_child(status_label)
	stamina_bar = ProgressBar.new()
	stamina_bar.position = Vector2(34, 101)
	stamina_bar.size = Vector2(280, 14)
	stamina_bar.max_value = 100
	stamina_bar.value = 100
	stamina_bar.show_percentage = false
	hud.add_child(stamina_bar)
	flashlight_charge_label = _label("چراغ‌قوه: ۱۰۰٪", 15, Color(0.95, 0.76, 0.35))
	flashlight_charge_label.position = Vector2(34, 119)
	flashlight_charge_label.size = Vector2(250, 24)
	hud.add_child(flashlight_charge_label)
	message_label = _label("", 24, Color(0.9, 0.82, 0.65))
	message_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	message_label.position = Vector2(250, 560)
	message_label.size = Vector2(780, 50)
	hud.add_child(message_label)
	var cross := _label("+", 24, Color(0.8, 0.9, 0.92, 0.8))
	cross.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	cross.position = Vector2(620, 340)
	cross.size = Vector2(40, 40)
	hud.add_child(cross)
	hud.visible = false

func _label(text_value: String, font_size: int, color: Color) -> Label:
	var label := Label.new()
	label.text = text_value
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", color)
	return label

func _show_menu() -> void:
	menu_root = Control.new()
	menu_root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.add_child(menu_root)
	var shade := ColorRect.new()
	shade.color = Color(0.005, 0.009, 0.015, 0.94)
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	menu_root.add_child(shade)
	var title := _label("شیفت آخر", 52, Color(0.78, 0.88, 0.92))
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.position = Vector2(0, 120)
	title.set_anchors_preset(Control.PRESET_TOP_WIDE)
	title.size = Vector2(1280, 80)
	menu_root.add_child(title)
	var subtitle := _label("NIGHT SHIFT  •  یک تجربه ترسناک اول‌شخص", 18, Color(0.55, 0.65, 0.72))
	subtitle.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	subtitle.position = Vector2(0, 205)
	subtitle.set_anchors_preset(Control.PRESET_TOP_WIDE)
	subtitle.size = Vector2(1280, 40)
	menu_root.add_child(subtitle)
	var story := _label("ساعت ۰۳:۱۷ است. برق مرکز تحقیقاتی قطع شده.\nسه فیوز اضطراری را پیدا کن و پیش از آن‌که نگهبان تاریکی پیدایت کند، خارج شو.", 19, Color(0.72, 0.76, 0.79))
	story.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	story.position = Vector2(180, 280)
	story.size = Vector2(920, 90)
	menu_root.add_child(story)
	var start := _button("شروع بازی", Vector2(490, 410), Vector2(300, 58))
	start.pressed.connect(_start_game)
	menu_root.add_child(start)
	var controls := _label("حرکت: WASD   |   دویدن: Shift   |   چراغ‌قوه: F   |   تعامل: E   |   مکث: Esc", 16, Color(0.55, 0.62, 0.68))
	controls.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	controls.position = Vector2(100, 510)
	controls.size = Vector2(1080, 36)
	menu_root.add_child(controls)

func _button(text_value: String, pos: Vector2, button_size: Vector2) -> Button:
	var b := Button.new()
	b.text = text_value
	b.position = pos
	b.size = button_size
	b.add_theme_font_size_override("font_size", 22)
	b.add_theme_color_override("font_color", Color(0.88, 0.94, 0.96))
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.07, 0.22, 0.27)
	style.border_color = Color(0.18, 0.55, 0.62)
	style.set_border_width_all(1)
	style.set_corner_radius_all(6)
	b.add_theme_stylebox_override("normal", style)
	return b

func _start_game() -> void:
	if menu_root:
		menu_root.queue_free()
		menu_root = null
	game_started = true
	game_over = false
	won = false
	hud.visible = true
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
	_show_message("صدای قدم‌ها را دنبال نکن...")
	_update_objective()

func _input(event: InputEvent) -> void:
	if not game_started or game_over or won:
		if event is InputEventKey and event.pressed and event.keycode == KEY_ENTER and (game_over or won):
			get_tree().reload_current_scene()
		return
	if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		player.rotate_y(-event.relative.x * MOUSE_SENS)
		camera.rotate_x(-event.relative.y * MOUSE_SENS)
		camera.rotation.x = clamp(camera.rotation.x, deg_to_rad(-82), deg_to_rad(82))
	if event.is_action_pressed("pause_game"):
		_toggle_pause()
	if event.is_action_pressed("flashlight"):
		if flashlight_charge > 1.0:
		flashlight.visible = not flashlight.visible
	else:
		_show_message("باتری چراغ‌قوه خالی است.")
	if event.is_action_pressed("interact"):
		_try_interact()

func _physics_process(delta: float) -> void:
	if not game_started or game_over or won or get_tree().paused:
		return
	_move_player(delta)
	_update_flashlight(delta)
	_update_monster(delta)
	_update_flicker(delta)
	if message_timer > 0:
		message_timer -= delta
		if message_timer <= 0:
			message_label.text = ""

func _move_player(delta: float) -> void:
	var input_dir := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var direction := (player.transform.basis * Vector3(input_dir.x, 0, input_dir.y)).normalized()
	var sprinting := Input.is_action_pressed("sprint") and stamina > 1.0 and direction.length() > 0.1
	var speed := SPRINT_SPEED if sprinting else WALK_SPEED
	if sprinting:
		stamina = maxf(0, stamina - 28.0 * delta)
	else:
		stamina = minf(100, stamina + 18.0 * delta)
	stamina_bar.value = stamina
	if direction:
		player.velocity.x = direction.x * speed
		player.velocity.z = direction.z * speed
	else:
		player.velocity.x = move_toward(player.velocity.x, 0, speed * 5 * delta)
		player.velocity.z = move_toward(player.velocity.z, 0, speed * 5 * delta)
	if not player.is_on_floor():
		player.velocity.y -= 18.0 * delta
	else:
		player.velocity.y = -0.1
	player.move_and_slide()

func _update_flashlight(delta: float) -> void:
	if flashlight.visible:
		flashlight_charge = maxf(0.0, flashlight_charge - 2.0 * delta)
		if flashlight_charge <= 0.0:
			flashlight.visible = false
			_show_message("باتری چراغ‌قوه تمام شد. باتری پیدا کن.")
	else:
		flashlight_charge = minf(100.0, flashlight_charge + 0.25 * delta)
	flashlight_charge_label.text = "شارژ چراغ‌قوه: %d٪" % int(flashlight_charge)

func _try_interact() -> void:
	var best: Node3D
	var best_distance := 2.5
	for item in interactables:
		if not is_instance_valid(item):
			continue
		var d := player.global_position.distance_to(item.global_position)
		if d < best_distance:
			best = item
			best_distance = d
	if best == null:
		_show_message("چیزی برای تعامل نزدیکت نیست.")
		return
	if best.has_meta("kind") and best.get_meta("kind") == "fuse":
		fuses += 1
		best.queue_free()
		interactables.erase(best)
		fuse_nodes.erase(best)
		monster_active = true
		monster.visible = true
		monster_speed += 0.22
		_show_message("فیوز اضطراری دریافت شد. صدایی از راهرو آمد...")
		_update_objective()
	elif best.has_meta("kind") and best.get_meta("kind") == "battery":
		flashlight_charge = minf(100.0, flashlight_charge + 48.0)
		best.queue_free()
		interactables.erase(best)
		_show_message("باتری پیدا شد؛ شارژ چراغ‌قوه افزایش یافت.")
	elif best.has_meta("exit"):
		if fuses >= MAX_FUSES:
			_finish_game(true)
		else:
			_show_message("در قفل است؛ هنوز همه فیوزها را پیدا نکرده‌ای.")

func _update_objective() -> void:
	status_label.text = "فیوزها: %d / %d" % [fuses, MAX_FUSES]
	objective_label.text = "هدف: %s" % ("به در خروج برس!" if fuses >= MAX_FUSES else "فیوزهای اضطراری را پیدا کن")

func _update_monster(delta: float) -> void:
	if not monster_active:
		return
	monster_path_timer -= delta
	if monster_path_timer <= 0.0:
		monster_path_timer = 0.45
		var start_id := Vector2i(clampi(roundi(monster.position.x) + 17, 0, 33), clampi(roundi(monster.position.z) + 17, 0, 33))
		var target_id := Vector2i(clampi(roundi(player.position.x) + 17, 0, 33), clampi(roundi(player.position.z) + 17, 0, 33))
		monster_path = monster_navigation.get_id_path(start_id, target_id)
		monster_path_index = 1 if monster_path.size() > 1 else 0
	var destination := Vector3(player.position.x, monster.position.y, player.position.z)
	if monster_path.size() > 0 and monster_path_index < monster_path.size():
		var cell := monster_path[monster_path_index]
		destination = Vector3(float(cell.x - 17), monster.position.y, float(cell.y - 17))
		if Vector2(monster.position.x, monster.position.z).distance_to(Vector2(destination.x, destination.z)) < 0.25:
			monster_path_index = mini(monster_path_index + 1, monster_path.size() - 1)
	var flat_target := Vector3(destination.x, monster.position.y, destination.z)
	var distance := monster.position.distance_to(Vector3(player.position.x, monster.position.y, player.position.z))
	if monster.position.distance_to(flat_target) > 0.08:
		monster.position = monster.position.move_toward(flat_target, monster_speed * delta)
		monster.look_at(Vector3(player.position.x, monster.position.y + 1.0, player.position.z))
	if distance < 1.25:
		_finish_game(false)

func _update_flicker(delta: float) -> void:
	flicker_timer -= delta
	if flicker_timer <= 0:
		flicker_timer = rng.randf_range(0.12, 0.65)
		for child in get_children():
			if child is OmniLight3D and rng.randf() < 0.18:
				child.visible = not child.visible

func _show_message(text_value: String) -> void:
	message_label.text = text_value
	message_timer = 3.2

func _toggle_pause() -> void:
	if get_tree().paused:
		get_tree().paused = false
		Input.mouse_mode = Input.MOUSE_MODE_CAPTURED
		return
	get_tree().paused = true
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var pause := ConfirmationDialog.new()
	pause.title = "بازی متوقف شد"
	pause.dialog_text = "برای ادامه، دکمه تأیید را بزن."
	pause.process_mode = Node.PROCESS_MODE_ALWAYS
	hud.add_child(pause)
	pause.confirmed.connect(func(): get_tree().paused = false; Input.mouse_mode = Input.MOUSE_MODE_CAPTURED; pause.queue_free())
	pause.canceled.connect(func(): get_tree().paused = false; Input.mouse_mode = Input.MOUSE_MODE_CAPTURED; pause.queue_free())
	pause.popup_centered()

func _finish_game(victory: bool) -> void:
	game_over = not victory
	won = victory
	game_started = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var overlay := ColorRect.new()
	overlay.color = Color(0.005, 0.008, 0.012, 0.92)
	overlay.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.add_child(overlay)
	var title := _label("نجات پیدا کردی" if victory else "او تو را پیدا کرد", 44, Color(0.82, 0.9, 0.92))
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	title.position = Vector2(0, 230)
	title.set_anchors_preset(Control.PRESET_TOP_WIDE)
	title.size = Vector2(1280, 70)
	overlay.add_child(title)
	var sub := _label("مرکز تحقیقاتی برای همیشه خاموش شد." if victory else "این بار موفق نشدی. دوباره تلاش کن.", 20, Color(0.68, 0.74, 0.78))
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	sub.position = Vector2(0, 315)
	sub.set_anchors_preset(Control.PRESET_TOP_WIDE)
	sub.size = Vector2(1280, 45)
	overlay.add_child(sub)
	var again := _button("شروع دوباره  (Enter)", Vector2(490, 405), Vector2(300, 58))
	again.pressed.connect(func(): get_tree().reload_current_scene())
	overlay.add_child(again)
