"""Bake Unity-ready BC3 backdrop and cropped silhouette pairs from the painted sheets."""
import io
import json
import struct
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageOps

ROOT = Path(__file__).resolve().parent
WIDTH, HEIGHT = 1024, 576
NEW = {
    "windfarm": "326,178 349,157 387,134 397,128 396,104 399,55 403,40 406,44 407,120 417,123 421,134 418,139 448,156 470,177 471,181 456,176 418,152 410,145 412,337 421,341 423,346 413,351 395,350 390,345 394,340 400,339 400,140 394,139 371,155 333,176",
    "refineryworks": "350,157 435,145 437,74 442,69 452,69 454,65 469,65 472,69 485,72 480,149 514,156 519,110 523,103 539,101 540,98 556,99 559,103 575,105 579,111 573,177 591,183 599,192 591,204 579,207 581,281 619,287 625,299 502,331 459,318 400,295 365,295 351,282 360,275 362,215 364,172 350,167",
    "fortwall": "266,119 286,114 501,123 566,127 579,118 559,142 563,240 549,262 527,265 377,251 269,246 263,239",
    "sentryline": "362,128 389,127 389,105 436,103 454,105 454,128 468,130 473,135 470,209 449,210 449,230 464,233 466,253 424,254 421,257 406,256 405,253 362,253 366,232 378,230 377,211 362,207",
    "oilchain": "317,271 340,262 340,240 386,226 389,191 369,190 355,178 349,158 353,143 365,132 389,125 419,118 424,118 423,131 450,124 495,109 496,103 515,102 530,109 519,154 509,156 505,179 516,183 521,196 511,208 506,218 551,228 551,247 437,309 405,328 317,283|427,178 445,181 445,192 425,189|423,198 444,201 445,211 421,207|420,216 443,220 443,230 417,225|472,178 487,219 477,224 471,208",
}


def painted_tile(path, idx, rows, inset):
    with Image.open(path) as sheet:
        y, x = divmod(idx, 2)
        box = (round(x*sheet.width/2)+inset, round(y*sheet.height/rows)+inset,
               round((x+1)*sheet.width/2)-inset, round((y+1)*sheet.height/rows)-inset)
        return np.array(ImageOps.fit(sheet.crop(box).convert("RGB"), (WIDTH, HEIGHT), Image.Resampling.LANCZOS))


def silhouette(rgb, coordinates, size, band):
    seeds = np.zeros((HEIGHT, WIDTH), np.uint8)
    for i, path in enumerate(coordinates.split("|")):
        points = np.array([p.split(",") for p in path.split()], dtype=np.float32)
        points *= np.array([WIDTH/size[0], HEIGHT/size[1]])
        cv2.fillPoly(seeds, [points.round().astype(np.int32)], 0 if i else 255)
    kernel = cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2*band+1, 2*band+1))
    state = np.zeros_like(seeds)
    state[cv2.dilate(seeds, kernel)>0] = cv2.GC_PR_BGD
    state[seeds>0] = cv2.GC_PR_FGD
    state[cv2.erode(seeds, kernel)>0] = cv2.GC_FGD
    cv2.grabCut(rgb, state, None, np.zeros((1,65)), np.zeros((1,65)), 3, cv2.GC_INIT_WITH_MASK)
    mask = ((state & 1)*255).astype(np.uint8)
    return cv2.GaussianBlur(mask, (5,5), .7)


def dxt(rgba):
    stream = io.BytesIO()
    Image.fromarray(rgba).convert("RGBA").transpose(Image.Transpose.FLIP_TOP_BOTTOM).save(
        stream, format="DDS", pixel_format="DXT5")
    data = stream.getvalue()
    assert data[84:88] == b"DXT5" and len(data) == 128+rgba.shape[0]*rgba.shape[1]
    return data[128:]


def bake(theme, rgb, alpha, clean):
    y, x = np.where(alpha>0)
    if len(x)<1000:
        raise ValueError(f"Empty foreground in {theme}")
    x0, y0 = x.min()//4*4, y.min()//4*4
    x1, y1 = (x.max()+4)//4*4, (y.max()+4)//4*4
    remove = cv2.dilate(np.uint8(alpha>5)*255, np.ones((9,9), np.uint8))
    if clean is None:
        small = cv2.resize(rgb, (512,288), interpolation=cv2.INTER_AREA)
        filled = cv2.inpaint(small, cv2.resize(remove, (512,288)), 5, cv2.INPAINT_TELEA)
        clean = cv2.resize(filled, (WIDTH,HEIGHT), interpolation=cv2.INTER_CUBIC)
    mix = cv2.GaussianBlur(remove, (7,7), 1.1)[:,:,None]/255.
    back = np.uint8(np.rint(rgb*(1-mix) + clean*mix))
    front = np.dstack((rgb,alpha))[y0:y1,x0:x1]
    header = struct.pack("<4s4H", b"ZL02", x0,y0,x1-x0,y1-y0)
    (ROOT/"Layers"/(theme+".layers")).write_bytes(header+dxt(back)+dxt(front))
    print(theme, len(x), flush=True)


if __name__ == "__main__":
    cv2.setNumThreads(2)
    cv2.setRNGSeed(33)
    (ROOT/"Layers").mkdir(exist_ok=True)
    old = json.loads((ROOT/"depth-masks.json").read_text())
    for i,(theme,poly) in enumerate(old.items()):
        path = ROOT/"Posters.png" if i<8 else ROOT/"PosterSheets"/f"sheet-{(i-8)//4}.png"
        rgb = painted_tile(path, i if i<8 else (i-8)%4, 4 if i<8 else 2, 3)
        bake(theme, rgb, silhouette(rgb, poly, (256,144), 12), None)
    for i,(theme,poly) in enumerate(NEW.items()):
        rgb = painted_tile(ROOT/"PosterSheets/depth-scenes.png", i, 3, 1)
        clean = painted_tile(ROOT/"PosterSheets/depth-backgrounds.png", i, 3, 1)
        if theme == "oilchain":
            # The clean painting retained the counterweight. Continue the snow and pad
            # behind it so the counterweight moves with the pumpjack only.
            remnant = np.zeros((HEIGHT, WIDTH), np.uint8)
            outline = [(346,152),(350,135),(414,115),(468,119),(490,130),
                       (489,170),(459,180),(460,211),(421,208),(418,185),(378,196),(350,181)]
            cv2.fillPoly(remnant, [np.int32(np.array(outline)*1.5)], 255)
            clean = cv2.inpaint(clean, remnant, 9, cv2.INPAINT_TELEA)
        bake(theme, rgb, silhouette(rgb, poly, (683,384), 6), clean)

