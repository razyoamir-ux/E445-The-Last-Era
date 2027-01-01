extends CharacterBody3D

var player: CharacterBody3D
var game: Node
var origin := Vector3.ZERO
var patrol_offset := Vector3(4, 0, 0)
var speed := 2.4
var alert_speed := 3.7
var contact_cooldown := 0.0
var model_root: Node3D

func _ready() -> void:
    origin = global_position
    var collider := CollisionShape3D.new()
    var shape := CapsuleShape3D.new()
    shape.radius = 0.42
    shape.height = 1.9
    collider.shape = shape
    collider.position.y = 0.95
    add_child(collider)
    _build_model()

func _mat(color: Color, glow := Color.BLACK, metallic := 0.25) -> StandardMaterial3D:
    var m := StandardMaterial3D.new()
    m.albedo_color = color
    m.metallic = metallic
    m.roughness = 0.42
    if glow != Color.BLACK:
        m.emission_enabled = true
        m.emission = glow
        m.emission_energy_multiplier = 1.3
    return m

func _piece(parent: Node3D, mesh: Mesh, pos: Vector3, material: Material, rot := Vector3.ZERO) -> MeshInstance3D:
    var part := MeshInstance3D.new()
    part.mesh = mesh
    part.position = pos
    part.rotation_degrees = rot
    part.material_override = material
    parent.add_child(part)
    return part

func _build_model() -> void:
    model_root = Node3D.new()
    add_child(model_root)
    var armor := _mat(Color(0.075, 0.085, 0.105), Color(0.02, 0.025, 0.04), 0.72)
    var dark := _mat(Color(0.025, 0.03, 0.04), Color.BLACK, 0.8)
    var red := _mat(Color(0.32, 0.025, 0.018), Color(0.95, 0.025, 0.008), 0.35)
    var white := _mat(Color(0.28, 0.3, 0.32), Color.BLACK, 0.8)
    var torso := BoxMesh.new()
    torso.size = Vector3(0.82, 0.72, 0.42)
    _piece(model_root, torso, Vector3(0, 1.18, 0), armor, Vector3(-4, 0, 0))
    var chest := BoxMesh.new()
    chest.size = Vector3(0.56, 0.28, 0.48)
    _piece(model_root, chest, Vector3(0, 1.28, -0.05), white)
    var head := BoxMesh.new()
    head.size = Vector3(0.48, 0.4, 0.42)
    _piece(model_root, head, Vector3(0, 1.78, 0), dark)
    var visor := BoxMesh.new()
    visor.size = Vector3(0.34, 0.075, 0.035)
    _piece(model_root, visor, Vector3(0, 1.8, -0.22), red)
    for side in [-1.0, 1.0]:
        var shoulder := BoxMesh.new()
        shoulder.size = Vector3(0.34, 0.28, 0.48)
        _piece(model_root, shoulder, Vector3(side * 0.56, 1.42, 0), armor, Vector3(0, 0, side * -8))
        var upper_arm := CylinderMesh.new()
        upper_arm.top_radius = 0.12
        upper_arm.bottom_radius = 0.16
        upper_arm.height = 0.52
        _piece(model_root, upper_arm, Vector3(side * 0.59, 1.08, 0), dark, Vector3(0, 0, 90))
        var hip := BoxMesh.new()
        hip.size = Vector3(0.3, 0.62, 0.34)
        _piece(model_root, hip, Vector3(side * 0.2, 0.45, 0), armor)
        var shin := BoxMesh.new()
        shin.size = Vector3(0.22, 0.32, 0.28)
        _piece(model_root, shin, Vector3(side * 0.2, 0.16, -0.04), dark)
        var knee := SphereMesh.new()
        knee.radius = 0.13
        knee.height = 0.26
        _piece(model_root, knee, Vector3(side * 0.2, 0.35, -0.02), red)
    var spine := CylinderMesh.new()
    spine.top_radius = 0.12
    spine.bottom_radius = 0.12
    spine.height = 0.72
    _piece(model_root, spine, Vector3(0, 1.18, 0.28), red)
    var antenna := CylinderMesh.new()
    antenna.top_radius = 0.018
    antenna.bottom_radius = 0.035
    antenna.height = 0.32
    _piece(model_root, antenna, Vector3(0.18, 2.12, 0), red)

func reset_guard() -> void:
    global_position = origin
    velocity = Vector3.ZERO
    contact_cooldown = 1.2

func _physics_process(delta: float) -> void:
    if not is_instance_valid(player) or game == null or bool(game.get("is_paused")) or bool(game.get("is_complete")):
        return
    contact_cooldown = maxf(0.0, contact_cooldown - delta)
    var to_player := player.global_position - global_position
    to_player.y = 0
    var distance := to_player.length()
    var direction := Vector3.ZERO
    var current_speed := speed
    if distance < 14.0:
        direction = to_player.normalized()
        current_speed = alert_speed
    else:
        var target := origin + patrol_offset * sin(Time.get_ticks_msec() * 0.00035)
        var to_target := target - global_position
        to_target.y = 0
        if to_target.length() > 0.4:
            direction = to_target.normalized()
    velocity.x = direction.x * current_speed
    velocity.z = direction.z * current_speed
    if not is_on_floor():
        velocity.y -= 18.0 * delta
    else:
        velocity.y = -0.2
    if direction.length() > 0.05:
        look_at(global_position + direction, Vector3.UP)
    move_and_slide()
    if distance < 1.25 and contact_cooldown <= 0:
        contact_cooldown = 2.0
        game.call("player_detected", self)
