extends Node
# Local, offline save data. Uses ConfigFile rather than Unity PlayerPrefs.
const SAVE_PATH = "user://e445_save.cfg"

func _read() -> ConfigFile:
    var cfg = ConfigFile.new()
    cfg.load(SAVE_PATH)
    return cfg

func get_value(section: String, key: String, fallback):
    return _read().get_value(section, key, fallback)

func set_value(section: String, key: String, value) -> void:
    var cfg = _read()
    cfg.set_value(section, key, value)
    cfg.save(SAVE_PATH)

func save_progress(data: Dictionary) -> void:
    var cfg = _read()
    for key in data.keys():
        cfg.set_value("progress", str(key), data[key])
    cfg.save(SAVE_PATH)

func load_progress() -> Dictionary:
    var cfg = _read()
    var result = {}
    for key in ["unlocked_chapter", "current_chapter", "story_choice", "credits",
            "weapon_level", "kills", "bosses", "deaths", "memory_fragments",
            "survival_best_wave", "echo_trial_count", "difficulty", "quality"]:
        result[key] = cfg.get_value("progress", key, 1 if key in ["unlocked_chapter", "current_chapter"] else 0)
    return result

func save_checkpoint(chapter: int, position: Vector3, health: float, fuel: float,
        weapon: int, pulse_ammo: int, pulse_reserve: int, shotgun_ammo: int,
        shotgun_reserve: int) -> void:
    var cfg = _read()
    cfg.set_value("checkpoint", "chapter", chapter)
    cfg.set_value("checkpoint", "position", var2str(position))
    cfg.set_value("checkpoint", "health", health)
    cfg.set_value("checkpoint", "fuel", fuel)
    cfg.set_value("checkpoint", "weapon", weapon)
    cfg.set_value("checkpoint", "pulse_ammo", pulse_ammo)
    cfg.set_value("checkpoint", "pulse_reserve", pulse_reserve)
    cfg.set_value("checkpoint", "shotgun_ammo", shotgun_ammo)
    cfg.set_value("checkpoint", "shotgun_reserve", shotgun_reserve)
    cfg.save(SAVE_PATH)

func load_checkpoint(chapter: int) -> Dictionary:
    var cfg = _read()
    if int(cfg.get_value("checkpoint", "chapter", 0)) != chapter:
        return {}
    var pos = str2var(cfg.get_value("checkpoint", "position", "Vector3(0, 1, 0)"))
    if typeof(pos) != TYPE_VECTOR3:
        pos = Vector3(0, 1, 0)
    return {
        "position": pos,
        "health": float(cfg.get_value("checkpoint", "health", 100.0)),
        "fuel": float(cfg.get_value("checkpoint", "fuel", 0.0)),
        "weapon": int(cfg.get_value("checkpoint", "weapon", 0)),
        "pulse_ammo": int(cfg.get_value("checkpoint", "pulse_ammo", 120)),
        "pulse_reserve": int(cfg.get_value("checkpoint", "pulse_reserve", 360)),
        "shotgun_ammo": int(cfg.get_value("checkpoint", "shotgun_ammo", 24)),
        "shotgun_reserve": int(cfg.get_value("checkpoint", "shotgun_reserve", 72))
    }
