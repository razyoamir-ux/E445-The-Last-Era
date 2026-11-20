extends SceneTree

func _init() -> void:
    call_deferred("_run_gameplay_startup_test")

func _run_gameplay_startup_test() -> void:
    var game_script = load("res://scripts/game.gd")
    assert(game_script != null, "Could not load game.gd")
    var game = game_script.new()
    get_root().add_child(game)
    yield(self, "idle_frame")
    game._start_chapter(1)
    yield(self, "idle_frame")
    assert(game.player != null and is_instance_valid(game.player), "Player was not created")
    assert(game.camera != null and is_instance_valid(game.camera), "Gameplay camera was not created")
    assert(game.camera.current, "Gameplay camera is not marked current")
    assert(game.hud != null and is_instance_valid(game.hud), "Gameplay HUD was not created")
    assert(game.get_node_or_null("WorldEnvironment") != null, "World environment was not created")
    print("E445 gameplay startup test passed: player, active camera, HUD and environment exist.")
    quit(0)
