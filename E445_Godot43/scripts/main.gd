extends Node

const WorldScript = preload("res://scripts/world.gd")
var menu_layer: Control
var settings_panel: PanelContainer
var status_label: Label
var quality_choice := 0
var english := false

func _ready() -> void:
	var cfg := ConfigFile.new()
	if cfg.load("user://settings.cfg") == OK:
		quality_choice = int(cfg.get_value("video", "profile", 0))
		english = bool(cfg.get_value("ui", "english", false))
	_apply_quality()
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	_build_menu()

func _apply_quality() -> void:
	if quality_choice == 0:
		RenderingServer.set_default_clear_color(Color(0.008, 0.012, 0.021))
		ProjectSettings.set_setting("rendering/lights_and_shadows/directional_shadow/soft_shadow_filter_quality", 0)
	else:
		RenderingServer.set_default_clear_color(Color(0.012, 0.018, 0.03))

func _build_menu() -> void:
	menu_layer = Control.new()
	menu_layer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(menu_layer)
	var bg := ColorRect.new()
	bg.color = Color(0.008, 0.012, 0.021)
	bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	menu_layer.add_child(bg)
	var stripe := ColorRect.new()
	stripe.color = Color(0.62, 0.07, 0.045, 0.8)
	stripe.position = Vector2(0, 0)
	stripe.size = Vector2(8, 720)
	menu_layer.add_child(stripe)
	var left := VBoxContainer.new()
	left.position = Vector2(72, 78)
	left.custom_minimum_size = Vector2(560, 570)
	left.add_theme_constant_override("separation", 12)
	menu_layer.add_child(left)
	left.add_child(_label("E445 // LAST ERA INITIATIVE", 14, Color(1, 0.28, 0.18)))
	left.add_child(_label("E445", 112, Color(0.91, 0.94, 1)))
	left.add_child(_label("THE LAST ERA", 30, Color(1, 0.25, 0.16)))
	left.add_child(_label(_t("جهان خاموش شد. ماشین‌ها نه.", "THE WORLD WENT SILENT. MACHINES DID NOT."), 20, Color(0.66, 0.72, 0.81)))
	var gap := Control.new()
	gap.custom_minimum_size.y = 18
	left.add_child(gap)
	_button(left, _t("شروع عملیات  ▶", "START OPERATION  ▶"), _start_game, true)
	_button(left, _t("تنظیمات گرافیک و کنترل", "GRAPHICS & CONTROLS"), _toggle_settings)
	_button(left, _t("تغییر زبان / LANGUAGE", "تغییر زبان / LANGUAGE"), _toggle_language)
	_button(left, _t("خروج", "EXIT"), func(): get_tree().quit())
	status_label = _label(_t("نسخه آزمایشی // بخش ۰۹", "EARLY BUILD // SECTOR 09"), 13, Color(0.48, 0.55, 0.65))
	status_label.position = Vector2(74, 670)
	menu_layer.add_child(status_label)
	var brief := PanelContainer.new()
	brief.position = Vector2(720, 205)
	brief.custom_minimum_size = Vector2(470, 270)
	menu_layer.add_child(brief)
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 16)
	brief.add_child(v)
	v.add_child(_label(_t("گزارش مأموریت", "MISSION BRIEFING"), 18, Color(1, 0.3, 0.19)))
	v.add_child(_label("SECTOR 09 / ABANDONED FOUNDRY", 20, Color(0.9, 0.93, 1)))
	v.add_child(_label(_t("سیگنال اضطراری از زیر منطقه صنعتی متروکه دریافت شده. منبع سیگنال را پیدا کن و از موج ماشین‌های نگهبان جان سالم به در ببر.", "A distress signal rises from the abandoned industrial district. Find its source and survive the machine sentries."), 16, Color(0.62, 0.69, 0.78)))
	_build_settings()

func _t(fa: String, en: String) -> String:
	return en if english else fa

func _label(t: String, s: int, c: Color) -> Label:
	var l := Label.new()
	l.text = t
	l.add_theme_font_size_override("font_size", s)
	l.add_theme_color_override("font_color", c)
	l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	return l

func _button(p: Control, t: String, cb: Callable, primary := false) -> void:
	var b := Button.new()
	b.text = t
	b.custom_minimum_size = Vector2(410, 52)
	b.alignment = HORIZONTAL_ALIGNMENT_CENTER
	b.add_theme_font_size_override("font_size", 18)
	if primary:
		b.modulate = Color(1.0, 0.78, 0.74)
	b.pressed.connect(cb)
	p.add_child(b)

func _build_settings() -> void:
	settings_panel = PanelContainer.new()
	settings_panel.position = Vector2(720, 500)
	settings_panel.custom_minimum_size = Vector2(470, 170)
	settings_panel.visible = false
	menu_layer.add_child(settings_panel)
	var v := VBoxContainer.new()
	settings_panel.add_child(v)
	v.add_child(_label(_t("کیفیت گرافیک", "GRAPHICS PROFILE"), 17, Color(1, 0.35, 0.22)))
	var a := Button.new()
	a.text = "VERY LOW — 512 MB VRAM"
	a.pressed.connect(func(): _save_profile(0))
	v.add_child(a)
	var b := Button.new()
	b.text = "LOW — EXTRA DETAIL"
	b.pressed.connect(func(): _save_profile(1))
	v.add_child(b)
	v.add_child(_label(_t("WASD حرکت | ماوس هدف‌گیری | کلیک شلیک | Q دش | Shift اسلاید | Space پرش | R خشاب", "WASD Move | Mouse Aim | LMB Fire | Q Dash | Shift Slide | Space Jump | R Reload"), 12, Color(0.62, 0.7, 0.8)))

func _save_profile(n: int) -> void:
	quality_choice = n
	_apply_quality()
	var c := ConfigFile.new()
	c.set_value("video", "profile", n)
	c.set_value("ui", "english", english)
	c.save("user://settings.cfg")
	status_label.text = "PROFILE SAVED: " + ("VERY LOW" if n == 0 else "LOW")

func _toggle_settings() -> void:
	settings_panel.visible = not settings_panel.visible

func _toggle_language() -> void:
	english = not english
	var c := ConfigFile.new()
	c.set_value("video", "profile", quality_choice)
	c.set_value("ui", "english", english)
	c.save("user://settings.cfg")
	for child in menu_layer.get_children():
		if child != settings_panel:
			child.queue_free()
	menu_layer.queue_free()
	_build_menu()

func _start_game() -> void:
	menu_layer.visible = false
	var world = WorldScript.new()
	add_child(world)
	world.english = english
	world.game_finished.connect(func():
		world.queue_free()
		menu_layer.visible = true
		status_label.text = _t("عملیات پایان یافت // برای تلاش دوباره شروع را بزن", "OPERATION ENDED // PRESS START TO RETRY")
	)
	world.begin()
