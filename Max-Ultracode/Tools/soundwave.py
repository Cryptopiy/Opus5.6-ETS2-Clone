"""Height samples for the moored vessels at mip 1 of the game's wave field."""
from pathlib import Path
import numpy as np
from PIL import Image

wave = Path("Source/Textures/swell.png")
level = np.asarray(Image.open(wave))[:, :, 2].astype("f")
assert level.shape == (1024, 1024)
height = np.rint(level.reshape((512, 2, 512, 2)).mean(axis=(1,3)))
height.astype(np.uint8).tofile(wave.with_name("mooring.dat"))
print(height.shape, int(height.min()), int(height.max()))
