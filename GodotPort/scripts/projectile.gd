extends Area

var velocity = Vector3.ZERO
var damage = 12.0
var lifetime = 5.0
var source = null
var game = null

func configure(owner, origin: Vector3, direction: Vector3, speed: float, hit_damage: float) -> void:
    game = owner
    translation = origin
    velocity = direction.normalized() * speed
    damage = hit_damage
    var collision = CollisionShape.new()
    var sphere = SphereShape.new()
    sphere.radius = 0.22
    collision.shape = sphere
    add_child(collision)
    var visual = MeshInstance.new()
    var mesh = SphereMesh.new()
    mesh.radius = 0.18
    visual.mesh = mesh
    var material = SpatialMaterial.new()
    material.albedo_color = Color(1.0, 0.18, 0.12)
    material.emission_enabled = true
    material.emission = Color(1.0, 0.08, 0.03)
    visual.set_surface_material(0, material)
    add_child(visual)
    connect("body_entered", self, "_on_body_entered")

func _physics_process(delta: float) -> void:
    translation += velocity * delta
    lifetime -= delta
    if lifetime <= 0.0:
        queue_free()

func _on_body_entered(body) -> void:
    if game != null and body == game.player:
        game.damage_player(damage, "گلوله انرژی به E445 برخورد کرد")
    queue_free()
