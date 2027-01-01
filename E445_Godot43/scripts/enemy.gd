extends CharacterBody3D

var target: Node3D
var hp := 100
var attack_timer := 0.0
var speed := 2.8
var gravity: float = ProjectSettings.get_setting("physics/3d/default_gravity")
var core_material: StandardMaterial3D

func _ready() -> void:
	var collision := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = 0.48
	capsule.height = 1.9
	collision.shape = capsule
	collision.position.y = 0.95
	add_child(collision)
	var armor := StandardMaterial3D.new()
	armor.albedo_color = Color(0.105, 0.13, 0.17)
	armor.metallic = 0.86
	armor.roughness = 0.26
	var dark := StandardMaterial3D.new()
	dark.albedo_color = Color(0.025, 0.032, 0.045)
	dark.metallic = 0.72
	core_material = StandardMaterial3D.new()
	core_material.albedo_color = Color(1.0, 0.12, 0.045)
	core_material.emission_enabled = true
	core_material.emission = Color(1.0, 0.055, 0.018)
	_part(Vector3(0, 1.08, 0), Vector3(0.88, 0.92, 0.56), armor)
	_part(Vector3(0, 1.78, 0.02), Vector3(0.56, 0.48, 0.5), dark)
	_part(Vector3(0, 1.12, -0.30), Vector3(0.32, 0.34, 0.06), core_material)
	_part(Vector3(-0.55, 1.28, 0), Vector3(0.28, 0.72, 0.32), armor)
	_part(Vector3(0.55, 1.28, 0), Vector3(0.28, 0.72, 0.32), armor)
	_part(Vector3(-0.22, 0.42, 0), Vector3(0.25, 0.78, 0.28), dark)
	_part(Vector3(0.22, 0.42, 0), Vector3(0.25, 0.78, 0.28), dark)
	_part(Vector3(0, 1.82, -0.28), Vector3(0.38, 0.09, 0.06), core_material)
	_part(Vector3(0, 2.08, 0.12), Vector3(0.06, 0.34, 0.06), dark)

func _part(pos: Vector3, size: Vector3, material: Material) -> void:
	var mesh_instance := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	mesh_instance.mesh = mesh
	mesh_instance.position = pos
	mesh_instance.material_override = material
	add_child(mesh_instance)

func _physics_process(delta: float) -> void:
	if not is_instance_valid(target):
		return
	if not is_on_floor():
		velocity.y -= gravity * delta
	var offset := target.global_position - global_position
	offset.y = 0
	var distance := offset.length()
	if distance > 1.55:
		var direction := offset.normalized()
		velocity.x = direction.x * speed
		velocity.z = direction.z * speed
		look_at(Vector3(target.global_position.x, global_position.y, target.global_position.z))
	else:
		velocity.x = move_toward(velocity.x, 0.0, 10.0 * delta)
		velocity.z = move_toward(velocity.z, 0.0, 10.0 * delta)
		attack_timer -= delta
		if attack_timer <= 0.0:
			attack_timer = 0.95
			if target.has_method("take_damage"):
				target.take_damage(8)
	move_and_slide()

func take_damage(amount: int) -> void:
	hp -= amount
	if core_material:
		core_material.emission = Color(1.0, 0.45, 0.18)
	if hp <= 0:
		get_parent().enemy_destroyed(self)
