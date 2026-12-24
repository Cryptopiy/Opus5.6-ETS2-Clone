extends SceneTree
# Сжимает готовые уровни в BC7 и сохраняет текстуру ресурсом. Запускается из mips.py.
func _init():
	var plan = JSON.parse_string(FileAccess.get_file_as_string("res://jobs.json"))
	for job in plan.jobs:
		var raw = FileAccess.get_file_as_bytes("res://" + job.name + ".raw")
		var img = Image.create_from_data(int(job.w), int(job.h), true, Image.FORMAT_RGBA8, raw)
		var err = 0 if plan.plain else img.compress(Image.COMPRESS_BPTC, Image.COMPRESS_SOURCE_SRGB if job.srgb else Image.COMPRESS_SOURCE_GENERIC)
		var t = ImageTexture.create_from_image(img)
		var path = plan.target + "/" + job.name + ".res"
		err = err if err else ResourceSaver.save(t, path, ResourceSaver.FLAG_COMPRESS)
		print("bake ", job.name, " ", img.get_format(), " уровней ", img.get_mipmap_count(), " код ", err)
	quit()
