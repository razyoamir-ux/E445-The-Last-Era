extends CharacterBody3D

var game: Node
var camera: Camera3D
var mouse_sensitivity := 0.0022
var pitch := 0.0
var walk_speed := 5.4
var sprint_speed := 8.2
var jump_speed := 6.0
var checkpoint := Vector3(0, 0.2, 13)

func _ready() -> void:
    mouse_sensitivity = float(SaveManager.settings.sensitivity)
    var collider := CollisionShape3D.new()
    var capsule := CapsuleShape3D.new()
    capsule.radius = 0.34
    capsule.height = 1.72
    collider.shape = capsule
    collider.position.y = 0.86
    add_child(collider)
    camera = Camera3D.new()
    camera.position = Vector3(0, 1.52, 0)
    camera.fov = 76.0
    camera.current = true
    add_child(camera)
    Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _input(event: InputEvent) -> void:
    if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
        rotate_y(-event.relative.x * mouse_sensitivity)
        pitch = clampf(pitch - event.relative.y * mouse_sensitivity, -1.3, 1.3)
        camera.rotation.x = pitch
    if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
        if game:
            game.call("toggle_pause")

func _physics_process(delta: float) -> void:
    if game == null or bool(game.get("is_paused")) or bool(game.get("is_complete")):
        return
    var input_vector := Input.get_vector("move_left", "move_right", "move_forward", "move_back")
    var direction := (transform.basis * Vector3(input_vector.x, 0, input_vector.y)).normalized()
    var speed := sprint_speed if Input.is_action_pressed("sprint") else walk_speed
    velocity.x = direction.x * speed
    velocity.z = direction.z * speed
    if not is_on_floor():
        velocity.y -= 18.0 * delta
    elif Input.is_action_just_pressed("jump"):
        velocity.y = jump_speed
    else:
        velocity.y = -0.2
    move_and_slide()
    if Input.is_action_just_pressed("interact"):
        game.call("try_interact", global_position)
    if global_position.y < -8.0:
        reset_to_checkpoint()

func reset_to_checkpoint() -> void:
    global_position = checkpoint
    velocity = Vector3.ZERO

func set_checkpoint(pos: Vector3) -> void:
    checkpoint = pos
