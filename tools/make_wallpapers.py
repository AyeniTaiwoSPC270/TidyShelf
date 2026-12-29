"""Draws Tidyshelf's own wallpapers into assets/wallpapers. Needs numpy and Pillow. Run from the repository root."""
import numpy as np
from PIL import Image, ImageFilter

W, H = 2560, 1440
OUT = 'assets/wallpapers/'
Y, X = np.mgrid[0:H, 0:W].astype(np.float32)
U, V = X / W, Y / H


def rgb(h):
    return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], np.float32)


def ramp(t, stops):
    """A colour for each value of t (0 to 1) along evenly spaced stops."""
    t = np.clip(t, 0, 1) * (len(stops) - 1)
    c = np.array([rgb(s) for s in stops])
    i = np.minimum(t.astype(int), len(stops) - 2)
    f = (t - i)[..., None]
    f = f * f * (3 - 2 * f)
    return c[i] * (1 - f) + c[i + 1] * f


def over(img, colour, a):
    return img * (1 - a[..., None]) + rgb(colour) * a[..., None]


def noise(seed, waves=6, base=1.0):
    """Smooth one-dimensional hills across the picture's width."""
    r = np.random.default_rng(seed)
    x = np.linspace(0, 1, W, dtype=np.float32)
    y = sum(np.sin(x * np.pi * 2 * base * (k + 1) * r.uniform(.6, 1.2) + r.uniform(0, 6.3)) / (k + 1) ** 1.15 for k in range(waves))
    return y / np.abs(y).max()


def save(name, img, grain=2.2):
    # A little grain keeps smooth skies from showing bands.
    img = img + np.random.default_rng(1).normal(0, grain, (H, W, 1)).astype(np.float32)
    Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).save(OUT + name + '.jpg', quality=88, optimize=True)


def blobs(base, spots):
    img = np.broadcast_to(rgb(base), (H, W, 3)).copy()
    for colour, x, y, size, strength in spots:
        d = np.hypot((U - x) * W / H, V - y) / size
        img = over(img, colour, strength * np.exp(-d * d * 2.2))
    return img


def ridges(sky, layers, seed, sun=None, start=.45, height=.13):
    img = ramp(V, sky)
    if sun:
        colour, x, y, r = sun
        d = np.hypot((U - x) * W / H, V - y)
        img = over(img, colour, .55 * np.exp(-(d / (r * 3.2)) ** 2))
        img = over(img, colour, np.clip((r - d) * H / 2, 0, 1))
    for n, colour in enumerate(layers):
        line = start + n * (1 - start) / len(layers) + height * (1 - n * .09) * noise(seed + n, 9, 1.1 + n * .15)
        depth = V - line[None, :]
        a = np.clip(depth * H / 1.6, 0, 1)
        shade = over(np.broadcast_to(rgb(colour), (H, W, 3)), sky[-1], .38 * np.clip(depth * 3.2, 0, 1))
        img = img * (1 - a[..., None]) + shade * a[..., None]
    return img


def stars(img, seed, n, below=1.0):
    r = np.random.default_rng(seed)
    sky = Image.new('L', (W, H))
    px = sky.load()
    for x, y, b in zip(r.integers(2, W - 2, n), (r.random(n) ** 1.3 * H * below).astype(int), r.random(n) ** 3):
        px[int(x), int(y)] = int(90 + 165 * b)
        if b > .55:
            for dx, dy in ((1, 0), (0, 1), (1, 1)):
                px[int(x) + dx, min(H - 1, int(y) + dy)] = int(200 * b)
    a = np.asarray(sky, np.float32) / 255
    return over(img, '#FFFFFF', a)


def ribbons(img, colours, seed, width=.16, angle=.35, drift=.5):
    """Overlapping sheets of coloured glass, each with one lit edge."""
    r = np.random.default_rng(seed)
    for k, colour in enumerate(colours):
        p = r.uniform(0, 6.3)
        mid = .12 + k * .8 / len(colours) + angle * (U - .5) + .11 * np.sin(U * 5 * drift + p) + .05 * np.sin(U * 11 * drift + p * 2)
        d = (V - mid) / width
        body = np.clip(1 - np.abs(d - .5) * 2, 0, 1) ** .55 * (d > 0) * (d < 1)
        img = over(img, colour, .72 * body)
        img = over(img, '#FFFFFF', .55 * np.exp(-(d * width * H / 5) ** 2) * (.35 + .65 * np.clip(np.sin(U * 4 + p), 0, 1)))
    return img


save('Glass Ribbons', ribbons(blobs('#0B1030', [('#3450D8', .1, .1, .9, .9), ('#6B2FB8', .9, .9, .9, .8)]),
                              ['#4B7BFF', '#38C7E8', '#7C5CFF', '#E070C8', '#FF9A7A'], 4))

aurora = ramp(V, ['#040714', '#081629', '#0D2A3A'])
aurora = stars(aurora, 3, 1500, .8)
for colour, x0, sway, seed in (('#38F0A8', .32, .10, 1), ('#35C8E8', .55, .13, 2), ('#9A5CF0', .75, .09, 3)):
    base = .60 + sway * noise(seed, 5, .8)[None, :]
    lift = base - V
    rays = .6 + .4 * np.sin(X / 23 + 9 * noise(seed + 9, 6, 1.7)[None, :]) * np.sin(X / 61 + seed)
    a = np.where(lift > 0, np.exp(-lift * 5.2), np.exp(lift * 42)) * rays * np.exp(-((U - x0) / .34) ** 2)
    aurora = over(aurora, colour, np.clip(a * .75, 0, 1))
for n, colour in enumerate(('#081420', '#050D16', '#03070D')):
    line = .80 + n * .065 + .045 * noise(40 + n, 10, 1.4)[None, :]
    aurora = over(aurora, colour, np.clip((V - line) * H / 1.6, 0, 1))
save('Northern Lights', aurora, 1.6)

save('Blue Ridge', ridges(['#8EC5F0', '#CFE6F5', '#F7EFE2'], ['#A9C6DE', '#7FA8CB', '#5585B3', '#336496', '#1B4573', '#0E2B4E'], 7, ('#FFF6DC', .72, .24, .045)))
save('Ember Dusk', ridges(['#2A1547', '#8C2F6B', '#F0694E', '#FFC27A'], ['#B8496A', '#8A3264', '#5C2357', '#381746', '#1C0D2E'], 12, ('#FFE3A8', .36, .40, .06)))
save('Fern Valley', ridges(['#D9EDC8', '#BFE0C0', '#EAF4DC'], ['#A5CDA6', '#7FB387', '#56946A', '#36744F', '#1F5439', '#103624'], 31, ('#FFFDEB', .25, .22, .04)))
save('Night Peaks', ridges(['#070B22', '#141B4A', '#3B2F7A'], ['#2A2A66', '#1D1F50', '#12153A', '#080A20'], 52, ('#E9ECFF', .80, .20, .035), start=.55))
save('Rose Dunes', ridges(['#F9D5C9', '#F6BFB4', '#FCE6D2'], ['#EFA898', '#DD8680', '#BE6470', '#94475F', '#64304C'], 65, start=.42, height=.09))
save('Deep Lagoon', ribbons(blobs('#032B3A', [('#0FA3B1', .85, .1, .8, .8), ('#0A4D8C', .1, .9, .9, .8)]),
                            ['#0E7C92', '#18A6A6', '#1C6FA8', '#54D6C2'], 9, width=.24, angle=-.2, drift=.4))
save('Soft Peach', blobs('#FDE9DD', [('#FFB199', .1, .15, .8, .75), ('#C9B6FF', .9, .2, .8, .75), ('#FFD98F', .75, .95, .8, .7), ('#A8E0E8', .1, 1.0, .7, .65)]))
save('Midnight Bloom', blobs('#0A0C22', [('#3D52E0', .15, .2, .75, .8), ('#A03CC8', .8, .15, .65, .7), ('#E8604F', .95, .95, .7, .7), ('#12A5C0', .3, 1.0, .6, .6)]))
save('Campus Blue', ribbons(blobs('#0A2FA8', [('#1D62F5', .8, .1, .9, .9), ('#071F6E', .1, .9, .9, .8)]),
                            ['#2C74FF', '#1450D8', '#5A9BFF', '#0B3DB8'], 17, width=.30, angle=.55, drift=.25))

bubbles = blobs('#1A1440', [('#5A3BD0', .2, .2, .9, .8), ('#D0508F', .9, .8, .9, .75)])
r = np.random.default_rng(8)
for _ in range(16):
    x, y, s = r.uniform(0, 1), r.uniform(0, 1), r.uniform(.05, .24)
    d = np.hypot((U - x) * W / H, V - y) / s
    inside = np.clip((1 - d) * s * H / 1.5, 0, 1)
    light = np.clip(((V - y) + (U - x) * W / H) / s * -.5 + .5, 0, 1)
    bubbles = over(bubbles, '#FFFFFF', inside * (.05 + .32 * np.clip(d, 0, 1) ** 7 * (.35 + light) + .08 * light))
save('Glass Bubbles', bubbles)
