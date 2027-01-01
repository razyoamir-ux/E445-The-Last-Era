extends Node3D

signal game_finished
const Player = preload("res://scripts/player.gd")
const Enemy = preload("res://scripts/enemy.gd")
var player: CharacterBody3D
var wave := 1
var kills := 0
var remaining := 0
var paused := false
var english := false
var pause_ui: PanelContainer
var mission_label: Label

func begin() -> void:
	_environment()
	_player()
	_hud()
	_wave()

func _environment() -> void:
	var env_node := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color(0.008, 0.012, 0.022)
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.30, 0.34, 0.43)
	env.ambient_light_energy = 0.48
	env_node.environment = env
	add_child(env_node)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-48, -25, 0)
	sun.light_energy = 0.38
	sun.shadow_enabled = false
	add_child(sun)
	_box(Vector3(0, -0.5, 0), Vector3(58, 1, 58), Color(0.045, 0.052, 0.063), true)
	for x in [-28, 28]:
		_box(Vector3(x, 6, 0), Vector3(1.2, 12, 58), Color(0.055, 0.063, 0.075), true)
	for z in [-28, 28]:
		_box(Vector3(0, 6, z), Vector3(58, 12, 1.2), Color(0.05, 0.058, 0.07), true)
	# Tall structural ribs and overhead trusses establish a foundry silhouette.
	for x in [-23, -12, 0, 12, 23]:
		_box(Vector3(x, 5.8, -17), Vector3(0.9, 11.6, 0.9), Color(0.11, 0.13, 0.16), true)
		_box(Vector3(x, 11.2, -2), Vector3(0.7, 0.7, 42), Color(0.09, 0.105, 0.13), true)
		_box(Vector3(x, 10.5, 0), Vector3(0.22, 0.22, 42), Color(0.42, 0.075, 0.045), false)
	for z in [-20, -10, 0, 10, 20]:
		_box(Vector3(0, 11, z), Vector3(56, 0.55, 0.55), Color(0.09, 0.11, 0.14), true)
	# Floor markings and raised service platforms.
	for x in [-20, -10, 10, 20]:
		_box(Vector3(x, 0.015, 0), Vector3(0.09, 0.025, 52), Color(0.68, 0.13, 0.055), false)
	for z in [-23, 23]:
		_box(Vector3(0, 0.02, z), Vector3(54, 0.035, 0.12), Color(0.8, 0.24, 0.06), false)
	for x in [-18, 18]:
		_box(Vector3(x, 0.45, -5), Vector3(5, 0.9, 7), Color(0.075, 0.09, 0.11), true)
		_box(Vector3(x, 0.94, -5), Vector3(5.1, 0.08, 7.1), Color(0.18, 0.20, 0.22), false)
	# Pipe runs, vents and machinery blocks.
	for x in [-14, 14]:
		_pipe(Vector3(x, 7.8, -4), Vector3(x, 7.8, 23), 0.28, Color(0.17, 0.20, 0.23))
		_pipe(Vector3(x, 8.5, -4), Vector3(x, 8.5, 23), 0.12, Color(0.48, 0.09, 0.055))
	for i in range(8):
		var z := -18.0 + float(i) * 5.0
		_box(Vector3(-25, 2.0, z), Vector3(2.8, 4.0, 2.8), Color(0.075, 0.09, 0.11), true)
		_box(Vector3(25, 2.0, z), Vector3(2.8, 4.0, 2.8), Color(0.075, 0.09, 0.11), true)
	for i in range(6):
		var x := -20.0 + float(i) * 8.0
		_box(Vector3(x, 0.8, -24), Vector3(3.0, 1.6, 2.0), Color(0.10, 0.12, 0.15), true)
		_box(Vector3(x, 1.65, -24), Vector3(2.5, 0.08, 1.5), Color(0.24, 0.26, 0.28), false)
	for x in [-21, -7, 7, 21]:
		var light := OmniLight3D.new()
		light.position = Vector3(x, 8.8, -5)
		light.light_color = Color(1.0, 0.16, 0.075)
		light.light_energy = 1.05
		light.omni_range = 11.0
		light.shadow_enabled = false
		add_child(light)
		_box(Vector3(x, 10.0, -5), Vector3(2.2, 0.18, 0.45), Color(0.75, 0.09, 0.035), false)
	for x in [-8, 8]:
		var cold := OmniLight3D.new()
		cold.position = Vector3(x, 7.0, 16)
		cold.light_color = Color(0.10, 0.38, 0.8)
		cold.light_energy = 0.55
		cold.omni_range = 8.0
		cold.shadow_enabled = false
		add_child(cold)

func _pipe(a: Vector3, b: Vector3, radius: float, color: Color) -> void:
	var mesh_node := MeshInstance3D.new()
	var mesh := CylinderMesh.new()
	mesh.top_radius = radius
	mesh.bottom_radius = radius
	mesh.height = a.distance_to(b)
	mesh_node.mesh = mesh
	mesh_node.position = (a + b) * 0.5
	mesh_node.quaternion = Quaternion(Vector3.UP, (b - a).normalized())
	var mat := StandardMaterial3D.new()
	mat.albedo_color = color
	mat.metallic = 0.78
	mat.roughness = 0.32
	mesh_node.material_override = mat
	add_child(mesh_node)

func _box(p: Vector3, s: Vector3, c: Color, solid: bool) -> void:
	var node: Node3D = StaticBody3D.new() if solid else Node3D.new()
	if solid:
		var collision := CollisionShape3D.new()
		var shape := BoxShape3D.new()
		shape.size = s
		collision.shape = shape
		node.add_child(collision)
	var mesh_instance := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = s
	mesh_instance.mesh = box
	var mat := StandardMaterial3D.new()
	mat.albedo_color = c
	mat.metallic = 0.58
	mat.roughness = 0.38
	mesh_instance.material_override = mat
	node.add_child(mesh_instance)
	node.position = p
	add_child(node)

func _player() -> void:
	player = CharacterBody3D.new()
	player.set_script(Player)
	player.position = Vector3(0, 0.2, 17)
	add_child(player)

func _hud() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	mission_label = Label.new()
	mission_label.position = Vector2(25, 82)
	mission_label.add_theme_font_size_override("font_size", 16)
	mission_label.add_theme_color_override("font_color", Color(1, 0.38, 0.24))
	layer.add_child(mission_label)
	_update()
	pause_ui = PanelContainer.new()
	pause_ui.set_anchors_preset(Control.PRESET_CENTER)
	pause_ui.position = Vector2(-170, -105)
	pause_ui.custom_minimum_size = Vector2(340, 210)
	pause_ui.visible = false
	pause_ui.process_mode = Node.PROCESS_MODE_ALWAYS
	layer.add_child(pause_ui)
	var v := VBoxContainer.new()
	pause_ui.add_child(v)
	var title := Label.new()
	title.text = "بازی متوقف شد" if not english else "OPERATION PAUSED"
	v.add_child(title)
	var resume := Button.new()
	resume.text = "ادامه" if not english else "RESUME"
	resume.pressed.connect(_pause)
	v.add_child(resume)
	var abort := Button.new()
	abort.text = "بازگشت به منو" if not english else "ABORT TO MENU"
	abort.pressed.connect(func():
		get_tree().paused = false
		Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
		game_finished.emit()
	)
	v.add_child(abort)

func _wave() -> void:
	var count := 3 + wave * 2
	for i in range(count):
		var enemy := CharacterBody3D.new()
		enemy.set_script(Enemy)
		enemy.target = player
		var angle := TAU * float(i) / float(count)
		enemy.position = Vector3(cos(angle) * randf_range(12, 20), 0.1, sin(angle) * randf_range(12, 20))
		enemy.speed = 2.6 + float(wave) * 0.25
		add_child(enemy)
		remaining += 1
	_update()

func enemy_destroyed(enemy: Node) -> void:
	kills += 1
	remaining -= 1
	enemy.queue_free()
	_update()
	if remaining <= 0:
		wave += 1
		if wave > 3:
			_finish("بخش پاکسازی شد" if not english else "SECTOR CLEARED")
		else:
			await get_tree().create_timer(1.8).timeout
			if is_inside_tree():
				_wave()

func player_defeated() -> void:
	_finish("عملیات شکست خورد" if not english else "OPERATION FAILED")

func _finish(title_text: String) -> void:
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	var dialog := AcceptDialog.new()
	dialog.dialog_text = title_text + "\n" + ("ربات‌های نابودشده: " if not english else "Sentries eliminated: ") + str(kills)
	add_child(dialog)
	dialog.confirmed.connect(func(): game_finished.emit())
	dialog.popup_centered()

func _update() -> void:
	if not is_instance_valid(mission_label):
		return
	var title := "بخش ۰۹ // موج " if not english else "SECTOR 09 // WAVE "
	var left := "\nدشمن باقی‌مانده: " if not english else "\nSENTRIES LEFT: "
	var done := "   نابودشده: " if not english else "   ELIMINATED: "
	mission_label.text = title + "%02d" % wave + left + "%02d" % remaining + done + "%02d" % kills

func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("pause_game"):
		_pause()

func _pause() -> void:
	paused = not paused
	get_tree().paused = paused
	pause_ui.visible = paused
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE if paused else Input.MOUSE_MODE_CAPTURED
