extends CharacterBody3D

var health := 100
var ammo := 12
var reserve := 72
var gravity: float = ProjectSettings.get_setting("physics/3d/default_gravity")
var pivot: Node3D
var ray: RayCast3D
var ammo_text: Label
var hp_text: Label
var state_text: Label
var wait := 0.0
var dash_timer := 0.0
var dash_cooldown := 0.0
var slide_timer := 0.0
var reload_busy := false
var base_fov := 88.0
var bob_time := 0.0
var move_speed := 8.0

func _ready() -> void:
	var col := CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.38
	cap.height = 1.72
	col.shape = cap
	col.position.y = 0.86
	add_child(col)
	pivot = Node3D.new()
	pivot.position.y = 1.48
	add_child(pivot)
	var cam := Camera3D.new()
	cam.current = true
	cam.fov = base_fov
	pivot.add_child(cam)
	ray = RayCast3D.new()
	ray.target_position = Vector3(0, 0, -90)
	ray.collide_with_areas = true
	cam.add_child(ray)
	_make_weapon(cam)
	var layer := CanvasLayer.new()
	add_child(layer)
	var root := Control.new()
	root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	layer.add_child(root)
	hp_text = _hud_label(root, Vector2(26, 22), 24)
	ammo_text = _hud_label(root, Vector2(-230, 22), 24)
	ammo_text.anchor_left = 1
	ammo_text.anchor_right = 1
	ammo_text.offset_right = -24
	ammo_text.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	state_text = _hud_label(root, Vector2(0, 58), 15)
	state_text.set_anchors_preset(Control.PRESET_CENTER_TOP)
	state_text.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	var cross := Label.new()
	cross.text = "+"
	cross.set_anchors_preset(Control.PRESET_CENTER)
	cross.add_theme_font_size_override("font_size", 30)
	cross.add_theme_color_override("font_color", Color(1, 0.32, 0.2))
	root.add_child(cross)
	_hud()
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _hud_label(parent: Control, pos: Vector2, size: int) -> Label:
	var l := Label.new()
	l.position = pos
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", Color(0.92, 0.94, 1))
	parent.add_child(l)
	return l

func _make_weapon(cam: Camera3D) -> void:
	var gun := Node3D.new()
	gun.position = Vector3(0.34, -0.29, -0.55)
	cam.add_child(gun)
	var body := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = Vector3(0.18, 0.17, 0.62)
	body.mesh = box
	var metal := StandardMaterial3D.new()
	metal.albedo_color = Color(0.12, 0.15, 0.19)
	metal.metallic = 0.82
	metal.roughness = 0.28
	body.material_override = metal
	gun.add_child(body)
	var barrel := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 0.045
	cyl.bottom_radius = 0.055
	cyl.height = 0.28
	barrel.mesh = cyl
	barrel.rotation_degrees.x = 90
	barrel.position.z = -0.36
	barrel.material_override = metal
	gun.add_child(barrel)
	var sight := MeshInstance3D.new()
	var sight_box := BoxMesh.new()
	sight_box.size = Vector3(0.07, 0.035, 0.12)
	sight.mesh = sight_box
	sight.position = Vector3(0, 0.1, -0.12)
	var glow := StandardMaterial3D.new()
	glow.albedo_color = Color(1, 0.12, 0.06)
	glow.emission_enabled = true
	glow.emission = Color(1, 0.08, 0.025)
	sight.material_override = glow
	gun.add_child(sight)

func _unhandled_input(e: InputEvent) -> void:
	if e is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
		rotate_y(-e.relative.x * 0.0022)
		pivot.rotate_x(-e.relative.y * 0.0022)
		pivot.rotation.x = clamp(pivot.rotation.x, -1.45, 1.45)
	if e.is_action_pressed("fire"):
		_shoot()
	if e.is_action_pressed("reload"):
		_reload()
	if e.is_action_pressed("dash"):
		_dash()
	if e.is_action_pressed("pause_game"):
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE

func _physics_process(d: float) -> void:
	wait = maxf(0.0, wait - d)
	dash_cooldown = maxf(0.0, dash_cooldown - d)
	dash_timer = maxf(0.0, dash_timer - d)
	slide_timer = maxf(0.0, slide_timer - d)
	if not is_on_floor():
		velocity.y -= gravity * d
	var input_dir := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
	var local_dir := Vector3(input_dir.x, 0, input_dir.y)
	var dir := (transform.basis * local_dir).normalized()
	if Input.is_key_pressed(KEY_SHIFT) and is_on_floor() and input_dir.length() > 0.1 and slide_timer <= 0.0:
		slide_timer = 0.62
	if dash_timer > 0.0:
		velocity.x = -global_transform.basis.z.x * 19.0
		velocity.z = -global_transform.basis.z.z * 19.0
	elif slide_timer > 0.0:
		velocity.x = move_toward(velocity.x, dir.x * 13.0, 16.0 * d)
		velocity.z = move_toward(velocity.z, dir.z * 13.0, 16.0 * d)
	else:
		velocity.x = dir.x * move_speed if dir else move_toward(velocity.x, 0.0, 38.0 * d)
		velocity.z = dir.z * move_speed if dir else move_toward(velocity.z, 0.0, 38.0 * d)
	if Input.is_action_just_pressed("jump") and is_on_floor():
		velocity.y = 6.2
	move_and_slide()
	bob_time += d * Vector2(velocity.x, velocity.z).length()
	pivot.position.y = lerpf(pivot.position.y, (1.22 if slide_timer > 0 else 1.48) + sin(bob_time * 1.8) * 0.018, d * 10.0)
	var cam := pivot.get_child(0) as Camera3D
	if is_instance_valid(cam):
		cam.fov = lerpf(cam.fov, 99.0 if dash_timer > 0 else base_fov, d * 8.0)
	_hud()

func _dash() -> void:
	if dash_cooldown > 0.0:
		return
	dash_timer = 0.16
	dash_cooldown = 0.85

func _shoot() -> void:
	if wait > 0.0 or ammo <= 0 or reload_busy:
		return
	ammo -= 1
	wait = 0.14
	ray.force_raycast_update()
	if ray.is_colliding():
		var hit = ray.get_collider()
		if hit and hit.has_method("take_damage"):
			hit.take_damage(50)
	_hud()

func _reload() -> void:
	if reload_busy or ammo == 12 or reserve <= 0:
		return
	reload_busy = true
	await get_tree().create_timer(0.85).timeout
	if not is_inside_tree():
		return
	var n: int = mini(12 - ammo, reserve)
	ammo += n
	reserve -= n
	reload_busy = false
	_hud()

func take_damage(n: int) -> void:
	health = maxi(0, health - n)
	_hud()
	if health <= 0:
		get_parent().player_defeated()

func _hud() -> void:
	if is_instance_valid(hp_text):
		hp_text.text = ("سلامت  %03d" % health)
	if is_instance_valid(ammo_text):
		ammo_text.text = "%02d / %02d" % [ammo, reserve]
	if is_instance_valid(state_text):
		state_text.text = "DASH READY" if dash_cooldown <= 0.0 else "DASH RECHARGING"
