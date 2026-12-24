extends SceneTree
# Запуск съёмки без правки checks.gd: godot --path game -s res://wreck_run.gd -- "wreck:203;sftc;.1,1,3"
func _initialize():go()
func go():
 var spec="wreck:203"
 for a in OS.get_cmdline_user_args():
  if a.begins_with("wreck"):spec=a
 var main=load("res://main.tscn").instantiate()
 root.add_child(main)
 current_scene=main
 while not main.running:await process_frame
 main.testing="wreck"
 main.capture_dir=ProjectSettings.globalize_path("res://").path_join("../checks/claude").simplify_path()
 DirAccess.make_dir_recursive_absolute(main.capture_dir)
 var v=load("res://wreck_view.gd").new()
 main.add_child(v)
 await v.run(main,spec)
 print("QA END ",spec)
 main.exit_game()
