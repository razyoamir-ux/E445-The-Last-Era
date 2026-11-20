extends KinematicBody
class_name E445Enemy

var game = null
var health = 65.0
var max_health = 65.0
var damage = 9.0
var move_speed = 2.4
var attack_range = 2.0
var attack_cooldown = 1.3
var attack_timer = 0.0
var windup = 0.0
var stagger = 0.0
var elite = false
var boss = false
var enraged = false
var archetype = 0
var velocity = Vector3.ZERO
var dead = false
var mesh_instance: MeshInstance

func setup(owner, hp: float, hit_damage: float, kind: int, is_elite := false, is_boss := false) -> void:
    game = owner
    health = hp
    max_health = hp
    damage = hit_damage
    archetype = kind
    elite = is_elite
    boss = is_boss
    move_speed = [3.4, 2.4, 1.45][clamp(archetype, 0, 2)]
    attack_range = 2.2 if not boss else 3.8
    _build_visual()

func _build_visual() -> void:
    var shape = CollisionShape.new()
    var capsule = CapsuleShape.new()
    capsule.radius = 0.48 if not boss else 0.9
    capsule.height = 1.8 if not boss else 3.0
    shape.shape = capsule
    add_child(shape)
    mesh_instance = MeshInstance.new()
    var mesh = CapsuleMesh.new()
    mesh.radius = capsule.radius
    mesh.mid_height = capsule.height - capsule.radius * 2.0
    mesh_instance.mesh = mesh
    var mat = SpatialMaterial.new()
    mat.albedo_color = Color(0.72, 0.12, 0.18) if not boss else Color(0.35, 0.08, 0.55)
    mesh_instance.set_surface_material(0, mat)
    add_child(mesh_instance)
    translation.y = capsule.height * 0.5

func _physics_process(delta: float) -> void:
    if dead or game == null or game.paused or game.finished:
        return
    attack_timer = max(0.0, attack_timer - delta)
    stagger = max(0.0, stagger - delta)
    if stagger > 0.0:
        return
    var target = game.player.global_transform.origin
    var offset = target - global_transform.origin
    offset.y = 0
    var distance = offset.length()
    if distance > attack_range:
        var direction = offset.normalized()
        if boss and distance < 18.0 and attack_timer <= 0.0:
            attack_timer = 2.2 if not enraged else 1.45
            call_deferred("_finish_attack")
        velocity = direction * move_speed
        move_and_slide(velocity, Vector3.UP)
        if direction.length_squared() > 0.01:
            look_at(global_transform.origin + direction, Vector3.UP)
    elif attack_timer <= 0.0:
        windup = 0.42
        attack_timer = attack_cooldown
        call_deferred("_finish_attack")

func _finish_attack() -> void:
    yield(get_tree().create_timer(0.42), "timeout")
    if dead or game == null or game.paused or game.finished:
        return
    var d = global_transform.origin.distance_to(game.player.global_transform.origin)
    if d <= attack_range + 0.8 or (boss and d < 19.0):
        var hit_damage = damage * (0.72 if boss and d > attack_range + 0.8 else 1.0)
        game.damage_player(hit_damage, "نگهبان به E445 ضربه زد")

func take_damage(amount: float) -> void:
    if dead:
        return
    if boss and game != null and not game.is_boss_vulnerable():
        game._subtitle("هسته‌ی باس هنوز محافظت می‌شود؛ ابتدا هدف‌های مأموریت را کامل کن.", 1.8)
        return
    health -= amount
    stagger = 0.16
    if game != null:
        game.enemy_damaged(self, amount)
    if health <= 0.0:
        dead = true
        if game != null:
            game.enemy_killed(self)
        queue_free()
