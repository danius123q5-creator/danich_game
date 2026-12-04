"""Bake the original cloud panorama. The player loads the finished texture once."""
from pathlib import Path
import numpy as np
from PIL import Image

w, h = 1536, 512
rng = np.random.default_rng(5741)
y, x = np.mgrid[0:h, 0:w]
azimuth = 2 * np.pi * x / w
elevation = np.pi / 2 * (1 - y / (h - 1))
alt = np.sin(elevation)
dx = np.cos(elevation) * np.cos(azimuth)
dz = np.cos(elevation) * np.sin(azimuth)

# Sample a continuous cloud layer in world space so the panorama wraps at the seam.
def noise(u, v):
    lattice = rng.random((256, 256))
    ix, iy = np.floor(u).astype(int), np.floor(v).astype(int)
    a, b = u - ix, v - iy
    a, b = a*a*(3-2*a), b*b*(3-2*b)
    top = lattice[iy % 256, ix % 256]*(1-a) + lattice[iy % 256, (ix+1) % 256]*a
    low = lattice[(iy+1) % 256, ix % 256]*(1-a) + lattice[(iy+1) % 256, (ix+1) % 256]*a
    return top*(1-b) + low*b

u, v = dx/(.14+alt), dz/(.14+alt)
density = sum(noise(u*2.2**i*2.1, v*2.2**i*2.9) * .52**i for i in range(6))
density /= sum(.52**i for i in range(6))
coverage = np.clip((density-.425)*5, 0, 1)
coverage = coverage*coverage*(3-2*coverage) * np.clip(alt*11, 0, 1)
sun = np.clip(dx*.89 + alt*.456, 0, 1)
zenith = np.array([62,104,147]); horizon = np.array([200,204,201])
sky = horizon + (zenith-horizon)*(alt**.55)[...,None]
sky += (sun**10)[...,None]*np.array([43,25,6])
edge = np.clip(1.3-density*1.45 + .40*sun,0,1)
clouds = np.array([117,139,159]) + edge[...,None]*np.array([128,107,82])
sky = sky*(1-coverage[...,None])+clouds*coverage[...,None]
out = Path(__file__).with_name("FieldSky.jpg")
Image.fromarray(np.uint8(np.clip(sky,0,255))).save(out,quality=92,subsampling=0,optimize=True)
