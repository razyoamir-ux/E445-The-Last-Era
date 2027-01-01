extends CharacterBody3D
var target:Node3D
var hp:=100
var attack_timer:=0.0
var speed:=2.4
var gravity:float=ProjectSettings.get_setting("physics/3d/default_gravity")
func _ready()->void:
 var c=CollisionShape3D.new(); var s=CapsuleShape3D.new(); s.radius=.48; s.height=1.9; c.shape=s; c.position.y=.95; add_child(c)
 var m=MeshInstance3D.new(); var mesh=CapsuleMesh.new(); mesh.radius=.47; mesh.height=1.9; m.mesh=mesh; m.position.y=.95
 var mat=StandardMaterial3D.new(); mat.albedo_color=Color(.19,.22,.27); mat.metallic=.72; m.material_override=mat; add_child(m)
func _physics_process(d:float)->void:
 if not is_instance_valid(target):return
 if not is_on_floor():velocity.y-=gravity*d
 var v=target.global_position-global_position; v.y=0
 if v.length()>1.4:
  var dir=v.normalized(); velocity.x=dir.x*speed; velocity.z=dir.z*speed; look_at(Vector3(target.global_position.x,global_position.y,target.global_position.z))
 else:
  velocity.x=move_toward(velocity.x,0,8*d); velocity.z=move_toward(velocity.z,0,8*d); attack_timer-=d
  if attack_timer<=0:attack_timer=1.1; target.take_damage(9)
 move_and_slide()
func take_damage(n:int)->void:
 hp-=n; if hp<=0:get_parent().enemy_destroyed(self)
