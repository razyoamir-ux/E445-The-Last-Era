extends SceneTree

func _init() -> void:
    call_deferred("_run_gameplay_startup_test")

func _run_gameplay_startup_test() -> void:
    var game_script = load("res://scripts/game.gd")
    if game_script == null:
        printerr("E445 TEST FAILED: Could not load game.gd")
        quit(1)
        return

    var game = game_script.new()
    get_root().add_child(game)
    game._start_chapter(1)

    var failures = []
    if game.player == null or not is_instance_valid(game.player):
        failures.append("Player was not created")
    if game.camera == null or not is_instance_valid(game.camera):
        failures.append("Gameplay camera was not created")
    elif not game.camera.current:
        failures.append("Gameplay camera is not current")
    if game.hud == null or not is_instance_valid(game.hud):
        failures.append("Gameplay HUD was not created")

    var environment_found = false
    for child in game.get_children():
        if child is WorldEnvironment and child.environment != null:
            environment_found = true
            break
    if not environment_found:
        failures.append("WorldEnvironment node with an Environment resource was not created")

    if not failures.empty():
        for failure in failures:
            printerr("E445 TEST FAILED: " + failure)
        quit(1)
        return

    print("E445 gameplay startup test passed: player, active camera, HUD and world environment exist.")
    quit(0)
