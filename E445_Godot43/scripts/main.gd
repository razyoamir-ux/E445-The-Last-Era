extends Node
const WorldScript = preload("res://scripts/world.gd")
var menu_layer: Control
var settings_panel: PanelContainer
var status_label: Label
var quality_choice := 0
func _ready() -> void:
 var cfg=ConfigFile.new()
 if cfg.load("user://settings.cfg")==OK: quality_choice=int(cfg.get_value("video","profile",0))
 Input.mouse_mode=Input.MOUSE_MODE_VISIBLE
 _build_menu()
func _build_menu() -> void:
 menu_layer=Control.new(); menu_layer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT); add_child(menu_layer)
 var bg=ColorRect.new(); bg.color=Color(0.012,0.019,0.032); bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT); menu_layer.add_child(bg)
 var left=VBoxContainer.new(); left.position=Vector2(90,100); left.custom_minimum_size=Vector2(520,560); left.add_theme_constant_override("separation",14); menu_layer.add_child(left)
 left.add_child(_label("CLASSIFIED // LAST ERA INITIATIVE",14,Color(1,.32,.22)))
 left.add_child(_label("E445",104,Color(.92,.95,1)))
 left.add_child(_label("THE LAST ERA",28,Color(.9,.27,.19)))
 left.add_child(_label("THE WORLD WENT SILENT.\nTHE MACHINES DID NOT.",18,Color(.58,.65,.75)))
 var gap=Control.new(); gap.custom_minimum_size.y=25; left.add_child(gap)
 _button(left,"▶   START OPERATION",_start_game); _button(left,"⚙   GRAPHICS & CONTROLS",_toggle_settings); _button(left,"✕   EXIT",func(): get_tree().quit())
 status_label=_label("BUILD 0.8 // OFFLINE CAMPAIGN",12,Color(.38,.46,.56)); status_label.position=Vector2(90,670); menu_layer.add_child(status_label)
 var brief=VBoxContainer.new(); brief.position=Vector2(760,220); brief.custom_minimum_size=Vector2(400,250); brief.add_theme_constant_override("separation",14); menu_layer.add_child(brief)
 brief.add_child(_label("MISSION BRIEFING",16,Color(1,.32,.22))); brief.add_child(_label("SECTOR 09 / ABANDONED FOUNDRY",21,Color(.86,.9,.96)))
 brief.add_child(_label("A distress signal has emerged beneath the old industrial district. Find the source. Survive the sentries. Discover what E445 became.",16,Color(.55,.63,.72)))
 _build_settings()
func _label(t:String,s:int,c:Color)->Label:
 var l=Label.new(); l.text=t; l.add_theme_font_size_override("font_size",s); l.add_theme_color_override("font_color",c); return l
func _button(p:Control,t:String,cb:Callable)->void:
 var b=Button.new(); b.text=t; b.custom_minimum_size=Vector2(390,54); b.alignment=HORIZONTAL_ALIGNMENT_LEFT; b.add_theme_font_size_override("font_size",18); b.pressed.connect(cb); p.add_child(b)
func _build_settings()->void:
 settings_panel=PanelContainer.new(); settings_panel.position=Vector2(650,390); settings_panel.custom_minimum_size=Vector2(490,220); settings_panel.visible=false; menu_layer.add_child(settings_panel)
 var v=VBoxContainer.new(); settings_panel.add_child(v); v.add_child(_label("PERFORMANCE PROFILE",17,Color(1,.35,.22)))
 var a=Button.new(); a.text="VERY LOW — GeForce 310 / 512 MB"; a.pressed.connect(func(): _save_profile(0)); v.add_child(a)
 var b=Button.new(); b.text="LOW — Balanced details"; b.pressed.connect(func(): _save_profile(1)); v.add_child(b)
 v.add_child(_label("WASD Move • Mouse Aim • LMB Fire\nSPACE Jump • R Reload • ESC Pause",13,Color(.62,.7,.8)))
func _save_profile(n:int)->void:
 quality_choice=n; var c=ConfigFile.new(); c.set_value("video","profile",n); c.save("user://settings.cfg"); status_label.text="PROFILE SAVED: "+("VERY LOW" if n==0 else "LOW")
func _toggle_settings()->void: settings_panel.visible=not settings_panel.visible
func _start_game()->void:
 menu_layer.visible=false; var world=WorldScript.new(); add_child(world); world.game_finished.connect(func(): world.queue_free(); menu_layer.visible=true; status_label.text="OPERATION ENDED // PRESS START TO RETRY"); world.begin()
