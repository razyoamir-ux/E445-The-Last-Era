extends Node

const SAVE_PATH := "user://e445_progress.cfg"
var config := ConfigFile.new()
var progress := {"chapter": 1, "completed": 0, "echoes": 0}
var settings := {"sensitivity": 0.0022, "master_volume": 0.8, "fullscreen": false}

func _ready() -> void:
    load_all()

func load_all() -> void:
    var err := config.load(SAVE_PATH)
    if err == OK:
        progress.chapter = int(config.get_value("progress", "chapter", 1))
        progress.completed = int(config.get_value("progress", "completed", 0))
        progress.echoes = int(config.get_value("progress", "echoes", 0))
        settings.sensitivity = float(config.get_value("settings", "sensitivity", 0.0022))
        settings.master_volume = float(config.get_value("settings", "master_volume", 0.8))
        settings.fullscreen = bool(config.get_value("settings", "fullscreen", false))
    apply_settings()

func save_all() -> void:
    for key in progress:
        config.set_value("progress", key, progress[key])
    for key in settings:
        config.set_value("settings", key, settings[key])
    config.save(SAVE_PATH)

func set_setting(key: String, value: Variant) -> void:
    settings[key] = value
    save_all()
    apply_settings()

func apply_settings() -> void:
    AudioServer.set_bus_volume_db(0, linear_to_db(maxf(0.001, float(settings.master_volume))))
    if bool(settings.fullscreen):
        DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN)
    else:
        DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED)

func complete_chapter(chapter: int) -> void:
    progress.completed = maxi(int(progress.completed), chapter)
    progress.chapter = mini(chapter + 1, 8)
    save_all()

func collect_echo() -> void:
    progress.echoes = int(progress.echoes) + 1
    save_all()
