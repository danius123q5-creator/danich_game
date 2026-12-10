"""Prepare the two static artwork layers from an actual scene and its clean plate."""
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import json
import subprocess
import sys
import zlib

import cv2
import numpy as np
from PIL import Image

from pack_layers import bake, WIDTH, HEIGHT

ROOT = Path(__file__).resolve().parent
capture = Path(sys.argv[1]).resolve()
paint = capture / "paintings"
paint.mkdir(exist_ok=True)
boards = json.loads((capture / "selected.json").read_text())
cv2.setNumThreads(1)

# Assign a limited gouache palette to the light and shadow of each environment.
# Colour differences within a tone still follow the materials in the game.
palettes = {
    "forest": [(18,28,44),(33,58,66),(71,91,67),(159,153,80),(245,203,123),(255,241,191)],
    "snow": [(24,25,55),(45,55,96),(92,104,143),(164,152,168),(239,194,163),(255,238,204)],
    "coast": [(20,35,58),(40,74,92),(74,117,127),(160,160,119),(243,198,127),(255,234,189)],
    "desert": [(36,25,48),(86,53,70),(150,81,62),(206,127,75),(247,183,105),(255,232,174)],
    "night": [(10,17,37),(31,48,81),(64,87,117),(125,137,156),(203,169,123),(252,222,164)],
}


def palette_grade(raw, biome):
    rgb = cv2.cvtColor(raw, cv2.COLOR_BGR2RGB).astype(np.float32)
    light = rgb @ np.float32([.28,.57,.15])
    knots = [0,45,95,148,207,255]
    hues = np.array(palettes[biome], np.float32)
    ink = np.stack([np.interp(light, knots, hues[:,i]) for i in range(3)], axis=-1)
    color = ink + .88 * (rgb-light[:,:,None])
    ink_edges = cv2.Canny(raw,72,148)
    color -= cv2.GaussianBlur(ink_edges,(3,3),.55)[:,:,None]*(.15 if biome=="forest" else .19)
    return cv2.cvtColor(color.clip(0,255).astype(np.uint8), cv2.COLOR_RGB2BGR)


def make(item):
    theme, selected = item
    shot = capture / selected
    clean = shot.with_name(shot.name.replace("-scene","-back"))
    originals = [cv2.imread(str(path)) for path in (shot,clean)]
    delta = cv2.absdiff(*originals).max(axis=2)
    mask = cv2.morphologyEx((delta>4).astype(np.uint8)*255, cv2.MORPH_CLOSE, np.ones((3,3),np.uint8))
    # Small isolated pixels from shadow sampling are not part of the subject.
    count,labels,stats,_ = cv2.connectedComponentsWithStats(mask)
    keep = stats[:,cv2.CC_STAT_AREA] >= 12
    keep[0] = False
    alpha = cv2.resize((keep[labels]*255).astype(np.uint8),(WIDTH,HEIGHT),interpolation=cv2.INTER_AREA)
    renders = []
    for side,raw in zip(("scene","back"),originals):
        graded = paint / (theme+"-"+side+"-grade.png")
        result = paint / (theme+"-"+side+".png")
        cv2.imwrite(str(graded),palette_grade(raw,shot.parent.name))
        subprocess.run([str(capture/"Bake.exe"),"--frame",str(ROOT/"GouachePaper.png"),str(graded),str(result),
                        str(zlib.crc32(theme.encode()) & 0x7fffffff)],check=True)
        with Image.open(result) as image:
            renders.append(np.asarray(image.convert("RGB").resize((WIDTH,HEIGHT), Image.Resampling.LANCZOS)))
        graded.unlink()
    bake(theme,renders[0],alpha,renders[1])
    Image.fromarray(renders[0]).save(paint/(theme+".jpg"),quality=95,subsampling=0)


if __name__=="__main__":
    with ThreadPoolExecutor(max_workers=5) as pool:
        items = [(name, path) for name, path in boards.items() if len(sys.argv)<3 or Path(path).parent.name==sys.argv[2]]
        list(pool.map(make, items))
