extends CharacterBody3D
var health:=100
var ammo:=12
var reserve:=72
var gravity:float=ProjectSettings.get_setting("physics/3d/default_gravity")
var pivot:Node3D
var ray:RayCast3D
var ammo_text:Label
var hp_text:Label
var wait:=0.0
func _ready()->void:
 var col=CollisionShape3D.new(); var cap=CapsuleShape3D.new(); cap.radius=.42; cap.height=1.8; col.shape=cap; col.position.y=.9; add_child(col)
 pivot=Node3D.new(); pivot.position.y=1.58; add_child(pivot); var cam=Camera3D.new(); cam.current=true; cam.fov=82; pivot.add_child(cam)
 ray=RayCast3D.new(); ray.target_position=Vector3(0,0,-100); cam.add_child(ray)
 var gun=MeshInstance3D.new(); var gm=BoxMesh.new(); gm.size=Vector3(.16,.16,.62); gun.mesh=gm; gun.position=Vector3(.32,-.27,-.55); cam.add_child(gun)
 var layer=CanvasLayer.new(); add_child(layer); var root=Control.new(); root.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT); layer.add_child(root)
 hp_text=Label.new(); hp_text.position=Vector2(25,22); hp_text.add_theme_font_size_override("font_size",24); root.add_child(hp_text)
 ammo_text=Label.new(); ammo_text.anchor_left=1; ammo_text.anchor_right=1; ammo_text.offset_left=-220; ammo_text.offset_top=22; ammo_text.offset_right=-25; ammo_text.horizontal_alignment=HORIZONTAL_ALIGNMENT_RIGHT; ammo_text.add_theme_font_size_override("font_size",24); root.add_child(ammo_text)
 var cross=Label.new(); cross.text="+"; cross.set_anchors_preset(Control.PRESET_CENTER); cross.add_theme_font_size_override("font_size",30); root.add_child(cross); _hud(); Input.mouse_mode=Input.MOUSE_MODE_CAPTURED
func _unhandled_input(e:InputEvent)->void:
 if e is InputEventMouseMotion and Input.mouse_mode==Input.MOUSE_MODE_CAPTURED:
  rotate_y(-e.relative.x*.0022); pivot.rotate_x(-e.relative.y*.0022); pivot.rotation.x=clamp(pivot.rotation.x,-1.45,1.45)
 if e.is_action_pressed("fire"): _shoot()
 if e.is_action_pressed("reload"): _reload()
func _physics_process(d:float)->void:
 wait=max(0,wait-d); if not is_on_floor(): velocity.y-=gravity*d
 if Input.is_action_just_pressed("jump") and is_on_floor(): velocity.y=5.2
 var i=Input.get_vector("move_left","move_right","move_forward","move_back"); var dir=(transform.basis*Vector3(i.x,0,i.y)).normalized()
 velocity.x=dir.x*7.2 if dir else move_toward(velocity.x,0,35*d); velocity.z=dir.z*7.2 if dir else move_toward(velocity.z,0,35*d); move_and_slide()
func _shoot()->void:
 if wait>0 or ammo<=0:return
 ammo-=1; wait=.18; ray.force_raycast_update()
 if ray.is_colliding():
  var hit=ray.get_collider(); if hit and hit.has_method("take_damage"): hit.take_damage(34)
 _hud()
func _reload()->void:
 if ammo==12 or reserve<=0:return
 await get_tree().create_timer(1.0).timeout
 var n=min(12-ammo,reserve); ammo+=n; reserve-=n; _hud()
func take_damage(n:int)->void:
 health=max(0,health-n); _hud(); if health<=0:get_parent().player_defeated()
func _hud()->void:
 if is_instance_valid(hp_text):hp_text.text="♥  %03d"%health
 if is_instance_valid(ammo_text):ammo_text.text="%02d / %02d"%[ammo,reserve]
