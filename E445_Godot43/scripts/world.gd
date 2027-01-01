extends Node3D
signal game_finished
const Player=preload("res://scripts/player.gd")
const Enemy=preload("res://scripts/enemy.gd")
var player:CharacterBody3D
var wave:=1
var kills:=0
var remaining:=0
var paused:=false
var pause_ui:PanelContainer
func begin()->void:
 _environment(); _player(); _hud(); _wave()
func _environment()->void:
 var envn=WorldEnvironment.new(); var env=Environment.new(); env.background_mode=Environment.BG_SKY; env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR; env.ambient_light_color=Color(.32,.37,.48); env.ambient_light_energy=.45; envn.environment=env; add_child(envn)
 var sun=DirectionalLight3D.new(); sun.rotation_degrees=Vector3(-48,-25,0); sun.light_energy=.55; sun.shadow_enabled=false; add_child(sun)
 _box(Vector3(0,-.5,0),Vector3(52,1,52),Color(.055,.065,.078),true)
 for x in [-25,25]:_box(Vector3(x,5,0),Vector3(1,10,52),Color(.05,.058,.07),true)
 for z in [-25,25]:_box(Vector3(0,5,z),Vector3(52,10,1),Color(.045,.052,.065),true)
 for x in [-18,-9,9,18]:
  for z in [-15,0,15]:_box(Vector3(x,2.1,z),Vector3(1.5,4.2,1.5),Color(.12,.14,.17),true)
 for x in [-15,0,15]:
  var l=OmniLight3D.new(); l.position=Vector3(x,5,-7); l.light_color=Color(1,.14,.07); l.light_energy=1.2; l.omni_range=10; l.shadow_enabled=false; add_child(l)
 for j in range(10):_box(Vector3(randf_range(-20,20),.8,randf_range(-18,18)),Vector3(2,1.6,2),Color(.09,.12,.15),true)
func _box(p:Vector3,s:Vector3,c:Color,solid:bool)->void:
 var n:Node3D=StaticBody3D.new() if solid else Node3D.new()
 if solid:
  var co=CollisionShape3D.new(); var sh=BoxShape3D.new(); sh.size=s; co.shape=sh; n.add_child(co)
 var mi=MeshInstance3D.new(); var bm=BoxMesh.new(); bm.size=s; mi.mesh=bm; var ma=StandardMaterial3D.new(); ma.albedo_color=c; ma.metallic=.35; mi.material_override=ma; n.add_child(mi); n.position=p; add_child(n)
func _player()->void:
 player=CharacterBody3D.new(); player.set_script(Player); player.position=Vector3(0,.2,15); add_child(player)
func _hud()->void:
 var layer=CanvasLayer.new(); add_child(layer); var l=Label.new(); l.position=Vector2(25,80); l.add_theme_font_size_override("font_size",16); layer.add_child(l); set_meta("mission_label",l); _update()
 pause_ui=PanelContainer.new(); pause_ui.set_anchors_preset(Control.PRESET_CENTER); pause_ui.position=Vector2(-160,-100); pause_ui.custom_minimum_size=Vector2(320,200); pause_ui.visible=false; pause_ui.process_mode=Node.PROCESS_MODE_ALWAYS; layer.add_child(pause_ui)
 var v=VBoxContainer.new(); pause_ui.add_child(v); var title=Label.new(); title.text="OPERATION PAUSED"; v.add_child(title)
 var b=Button.new(); b.text="RESUME"; b.pressed.connect(_pause); v.add_child(b)
 var q=Button.new(); q.text="ABORT TO MENU"; q.pressed.connect(func():get_tree().paused=false;Input.mouse_mode=Input.MOUSE_MODE_VISIBLE;game_finished.emit());v.add_child(q)
func _wave()->void:
 var count=3+wave*2
 for i in range(count):
  var e=CharacterBody3D.new(); e.set_script(Enemy); e.target=player; var a=TAU*float(i)/count; e.position=Vector3(cos(a)*randf_range(11,18),.1,sin(a)*randf_range(11,18)); e.speed=2.2+wave*.15; add_child(e); remaining+=1
 _update()
func enemy_destroyed(e:Node)->void:
 kills+=1; remaining-=1; e.queue_free(); _update()
 if remaining<=0:
  wave+=1
  if wave>3:_finish("SECTOR CLEARED")
  else:await get_tree().create_timer(2).timeout; if is_inside_tree():_wave()
func player_defeated()->void:_finish("OPERATION FAILED")
func _finish(t:String)->void:
 get_tree().paused=false; Input.mouse_mode=Input.MOUSE_MODE_VISIBLE; var d=AcceptDialog.new(); d.dialog_text=t+"\nSentries eliminated: "+str(kills); add_child(d); d.confirmed.connect(func():game_finished.emit()); d.popup_centered()
func _update()->void:
 var l=get_meta("mission_label") as Label
 if is_instance_valid(l):l.text="SECTOR 09 // WAVE %02d\nSENTRIES LEFT: %02d   ELIMINATED: %02d"%[wave,remaining,kills]
func _unhandled_input(e:InputEvent)->void:
 if e.is_action_pressed("pause_game"):_pause()
func _pause()->void:
 paused=not paused; get_tree().paused=paused; pause_ui.visible=paused; Input.mouse_mode=Input.MOUSE_MODE_VISIBLE if paused else Input.MOUSE_MODE_CAPTURED
