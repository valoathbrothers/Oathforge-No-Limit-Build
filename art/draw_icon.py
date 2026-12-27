"""Draw Oathforge No Limit Build's single-post hall with Pillow and NumPy."""
from pathlib import Path
from math import sin, pi
from random import Random

import numpy as np
from PIL import Image, ImageDraw


S = 5
N = 256 * S
rng = Random(485)
noise = np.random.default_rng(721)
Y, X = np.mgrid[:N, :N].astype('float32') / S


def rgb(c):
    return tuple(bytes.fromhex(c)) if isinstance(c, str) else tuple(c)


def mix(a, b, t):
    return tuple(int(x + (y - x) * t) for x, y in zip(rgb(a), rgb(b)))


def image(data):
    return Image.fromarray(np.uint8(np.clip(data, 0, 255)))


def path(points):
    return [(round(x * S), round(y * S)) for x, y in points]


def line(points, color, width=1):
    d.line(path(points), rgb(color), max(1, round(width * S)), joint='curve')


def poly(points, color):
    d.polygon(path(points), rgb(color))


def dot(x, y, radius, color):
    d.ellipse(path(((x - radius, y - radius), (x + radius, y + radius))), rgb(color))


def pt(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def glows(lights):
    data = np.array(canvas, dtype='float32')
    for x, y, w, h, c in lights:
        l, r = max(0, int((x - 3*w) * S)), min(N, int((x + 3*w) * S))
        t, b = max(0, int((y - 3*h) * S)), min(N, int((y + 3*h) * S))
        a = np.exp(-((X[t:b, l:r] - x)/w)**2 - ((Y[t:b, l:r] - y)/h)**2)
        data[t:b, l:r] += a[..., None] * np.float32(c)
    canvas.paste(image(data))


def sky():
    cloud = 0
    for k, strength in ((5, 1), (13, .68), (32, .36), (80, .24), (240, .13)):
        vals = noise.normal(size=(k * 2, k)).astype('float32')
        cloud += np.array(Image.fromarray(vals).resize((N, N), Image.Resampling.BICUBIC)) * strength
    a = np.exp(-((X - 125)/103)**2 - ((Y - 116)/106)**2)
    b = np.exp(-((X - 128)/132)**2 - ((Y - 149)/28)**2)
    canvas.paste(image(np.array([3, 8, 19]) + a[..., None] * [9, 94, 161]
                       + (a * cloud)[..., None] * [8, 17, 20] + b[..., None] * [24, 72, 71]))
    for i in range(290):
        x, y = rng.randrange(256), rng.randrange(160)
        scale = rng.random()**4
        dot(x, y, scale * .56 + .1, mix('4898c0', 'efffff', scale))
        if i % 15 == 1:
            line([(x - 1.2, y), (x + 1.2, y)], '8ddef4', .32)
            line([(x, y - 2), (x, y + 2)], 'cbffff', .32)
    glows([(99, 83, 67, 54, (22, 106, 107)), (151, 108, 58, 55, (32, 87, 91))])


def mountains(peaks, dark, snow):
    for (x, y), (u, v) in zip(peaks, peaks[1:]):
        ridge = []
        for i in range(24):
            t = i/23
            h = rng.uniform(-1.8, 1.8) if 0 < i < 23 else 0
            ridge.append((x + t*(u-x), y + t*(v-y) + h))
        poly([*ridge, (u+1, 256), (x-1, 256)], dark)
        for p, q in zip(ridge, ridge[1:]):
            brightness = rng.uniform(.23, .77) if v > y else rng.uniform(.06, .3)
            reach = rng.uniform(4, 25)
            poly([p, q, (q[0] - reach*.37, q[1] + reach)], mix(dark, snow, brightness))
        line(ridge, snow, .35)


def pines():
    for i in range(100):
        x = rng.uniform(-6, 260)
        size = rng.uniform(12, 60)*(.45+abs(x-128)/250)
        y = 254-size-abs(x-128)*.12
        trunk = mix('010411', '12345b', .84-size/68)
        line([(x, y), (x, 255)], trunk, .85)
        for j in range(38):
            dy = size*(j/31)
            wx = (.36+dy*rng.uniform(.055, .19)) * rng.choice((-1, 1))
            poly([(x, y+dy), (x+wx, y+dy+size*.1), (x, y+dy+size*.07)], trunk)


def gild(points, width=3):
    line(points, '100b0a', width+1.8)
    line(points, 'a15315', width)
    line([(x-.25, y-width*.16) for x, y in points], 'efa641', width*.54)
    line([(x-.36, y-width*.34) for x, y in points], 'fff1a4', width*.16)


def wall(a, b, height, slots, side=False):
    def p(f, h):
        x, y = pt(a, b, f)
        return x, y-height*h
    def board(i, j, lo, hi, color):
        poly([p(i, lo), p(j, lo), p(j, hi), p(i, hi)], color)
    wood = '713716' if not side else '422717'
    rim = 'de9144' if not side else 'aa6231'
    board(0, 1, 0, 1, '100a08')
    for i in range(slots*5):
        f = i/(slots*5)
        board(f, (i+.9)/(slots*5), 0, .83, mix('110d0c', wood, rng.random()))
        line([p(f, .06), p(f, .64)], rim, .48)
    for i in range(slots+1):
        f = i/slots
        line([p(f, 0), p(f, 1)], '130c0c', 6)
        line([p(f, 0), p(f, .85)], wood, 4)
        line([p(f, .04), p(f, .8)], rim, 1.4)
        for h in (.08, .67, .73):
            line([p(f-.055, h), p(f+.055, h)], rim, 1.25)
    for i in range(slots):
        f = (i + .5)/slots
        door = not side and height > 42 and i == slots//2
        w, lo = (.31/slots, 0) if door else (.18/slots, .22)
        pts = [p(f-w, lo), p(f-w, .56), p(f, .7), p(f+w, .56), p(f+w, lo)]
        line(pts, '130a09', 6)
        line(pts, rim, 3)
        poly(pts, 'fa6f0b')
        board(f-w*.78, f+w*.78, lo+.03, .54, 'ffca32')
        board(f-w*.58, f+w*.58, lo+.07, .49, 'fff5a4')
        line([p(f-w, .42), p(f+w, .42)], '7b320b', 1)
        if door:
            line([p(f, lo), p(f, .63)], '63200b', 1.5)
        warm.append((*p(f, .38), 8, height*.39, (73, 27, 0)))
    gild([p(-.04, .01), p(1.04, .01)], 2)


def roof(x, y, w, h, depth):
    # Triangular gable, curved shingled roof and crossed carved finials.
    peak = (x, y)
    def eave(t, side=1):
        return (x + side*w*t, y + h*(1-(1-t)**1.65) + side*w*.19*t)
    def stone(u, v):
        x0, y0 = eave(u)
        return x0+v*depth, y0-v*depth*.50
    def slope(sign):
        return [eave(i/24, sign) for i in range(25)]
    poly([*slope(-1)[::-1], *slope(1)], '341609')
    for i in range(1, 21):
        f = (i-11)/10
        p = eave(abs(f)*.89, -1 if f < 0 else 1)
        line([p, (p[0], y+h+(p[0]-x)*.19)], mix('4f2412', 'cf7730', rng.random()), 1.6)
    poly([(x, y+h*.46), (x+6, y+h*.71), (x, y+h*.91), (x-6, y+h*.66)], 'f49218')
    dot(x, y+h*.68, 2, 'ffffbc')
    warm.append((x, y+h*.68, 8, 7, (99, 37, 0)))
    poly([*slope(1), *[stone(i/24, 1) for i in range(24, -1, -1)]], '0b1219')
    rows = int(w/5)
    for i in range(rows):
        t = i/rows
        r = (i+.96)/rows
        cols = int(depth/6)
        for j in range(cols):
            v, u = j/cols, (j+.95)/cols
            color = mix('101823', '457496', rng.uniform(.12, .51)+t*.29)
            poly([stone(t, v), stone(r, v), stone(r, u), stone(t, u)], color)
            line([stone(r, v), stone(r, u)], mix(color, 'aae8fb', rng.uniform(.11, .51)), .77)
            line([stone(t, v+.015), stone(r, v+.015)], mix(color, '75d4f8', .26), .41)
    gild([stone(1, 0), stone(1, 1)], 3.2)
    gild([stone(0, 0), stone(0, 1)], 3.2)
    for sign in (-1, 1):
        s = slope(sign)
        end = s[-1]
        gild([(a, b+4) for a, b in s], 1.8)
        gild([*s, (end[0]+sign*4, end[1]-1), (end[0]+sign*7, end[1]-6)], 4)
    for sign, origin in ((1, stone(0, 1)), (1, peak), (-1, peak)):
        if w > 50 and origin != peak:
            continue
        a, b = origin
        gild([(a, b+4), (a+sign*9, b-7), (a+sign*8, b-12),
              (a+sign*14, b-10), (a+sign*15, b-7)], 3)
        dot(a+sign*9.4, b-9, .85, '451a05')
    dot(x, y+1, 3.5, 'faaa18')
    dot(x, y+1, 1.9, 'fff6ca')


def base():
    glows([(122, 192, 76, 27, (0, 112, 178)), (160, 196, 36, 20, (0, 101, 122))])
    glows([(x, 181, w, h, (0, 56, 103)) for x, w, h in
           ((55, 2, 15), (71, 3, 24), (95, 2, 18), (143, 2, 27),
            (163, 4, 29), (172, 2, 21), (195, 2, 25))])
    for i in range(110):
        x, y = rng.uniform(35, 216), rng.uniform(162, 235)
        r = rng.uniform(.13, 1.12)
        line([(x, y), (x+r, y-r*2)], mix('0982ff', 'c4ffff', rng.random()), r)
    for x, y, r in ((89, 194, 7), (151, 213, 6), (120, 220, 4), (187, 194, 4), (65, 188, 3)):
        poly([(x, y-r), (x+r, y), (x, y+r*1.44), (x-r, y)], '236acf')
        poly([(x, y-r), (x+r, y), (x, y+r*.2), (x-r, y)], '8cfaff')
        poly([(x, y+r*.2), (x+r, y), (x, y+r*1.44)], '082780')
    # One slender timber support on a rocky outcrop.
    poly([(68, 256), (87, 244), (96, 242), (105, 232), (115, 228),
          (138, 228), (151, 236), (158, 245), (185, 256)], '071323')
    poly([(90, 244), (105, 232), (116, 228), (139, 228), (127, 234), (110, 236)], '5b91bc')
    poly([(117, 234), (138, 229), (130, 240), (110, 256)], '1a4569')
    poly([(136, 229), (151, 236), (162, 250), (141, 239)], '245483')
    line([(82, 247), (96, 242), (105, 232), (116, 228), (137, 228), (151, 236)], '9deaff', 1)
    for x, y in ((76, 173), (177, 179)):
        line([(125, 211), (x, y)], '08121d', 10)
        line([(125, 210), (x, y)], '795029', 6)
        line([(125, 208), (x, y-2)], 'ffd583', 1.5)
    poly([(115, 174), (135, 174), (135, 229), (125, 232), (115, 229)], '0b1021')
    poly([(117, 176), (126, 176), (126, 230), (117, 228)], '865026')
    poly([(126, 176), (133, 176), (133, 228), (126, 230)], '3f2616')
    for x, c in ((116, '70d6ff'), (120, 'd3833c'), (125, 'ffc673'), (134, '409fc6')):
        line([(x, 187), (x, 228)], c, 1.2)
    for y in (196, 208, 225):
        gild([(114, y-2), (126, y), (136, y-2)], 3)
    front, corner, back = (42, 155), (160, 178), (213, 151)
    poly([front, corner, back, (95, 128)], '36cbff')
    for a, b, n in ((front, corner, 5), (corner, back, 3)):
        for i in range(n):
            p = pt(a, b, i/n)
            q = pt(a, b, (i+1)/n)
            h = 16 + rng.random()*3
            c = (q[0]-2, q[1]+h)
            e = (p[0]+2, p[1]+h)
            poly([p, q, c, e], '00113e')
            for k in range(16):
                line([pt(p, e, k/16), pt(q, c, k/16)],
                     mix('0533c2', '0faaff' if n == 5 else '066dfa', 1-k/16), 1.6)
            poly([p, e, c, pt(p, c, .35)], '075ce2' if n == 5 else '142e9b')
            line([p, e, c, q], '42d6ff', 1.6)
            line([p, e, c], 'b7ffff', .57)
            line([p, q], 'caffff', 2.4)
            line([pt(p, e, .2), pt(q, c, .2)], '37d7ff', 1)
            if n == 5:
                x, y = pt(p, c, .52)
                line([(x-3, y), (x, y-4), (x+3, y+1), (x, y+4), (x-3, y)], '99ffff', 1.1)
    glows([(100, 172, 50, 18, (0, 24, 68)), (152, 194, 38, 11, (0, 55, 128)),
           (67, 164, 28, 6, (0, 51, 64)), (182, 175, 28, 4, (0, 43, 77))])


def frame():
    for i in range(4):
        def turn(x, y):
            for _ in range(i):
                x, y = 255-x, y
                x, y = y, x
            return x, y
        line([turn(0, 1), turn(255, 1)], '110b08', 16)
        line([turn(1, 1), turn(254, 1)], '99571a', 1)
        for j in range(21):
            for sign in (1, -1):
                braid = [turn(12+(j+k/20)*11, 5+sign*2.38*sin(pi*k/20)) for k in range(21)]
                gild(braid, 2.38)
    for i in range(4):
        poly([turn(0, 0), turn(32, 0), turn(0, 32)], '130e0a')
        gild([turn(2, 29), turn(2, 2), turn(29, 2), turn(8, 23),
              turn(8, 8), turn(17, 8), turn(2, 23)], 2.7)
        gild([turn(8, 17), turn(8, 8), turn(16, 8)], 2.35)
        dot(*turn(13, 13), 1.35, 'ffe783')


canvas = Image.new('RGB', (N, N))
d = ImageDraw.Draw(canvas)
warm = []
sky()
mountains([(-1, 127), (24, 101), (43, 131), (74, 118), (160, 146),
           (203, 135), (239, 91), (257, 118)], '103357', '90d9ef')
mountains([(-1, 152), (31, 134), (64, 168), (98, 151), (160, 184),
           (193, 159), (217, 141), (251, 129), (257, 138)], '0a1b31', '82c6e3')
mountains([(-1, 181), (23, 170), (70, 211), (97, 200), (145, 229),
           (196, 211), (235, 164), (257, 185)], '040915', '526889')
pines()
base()
wall((159, 174), (201, 153), 51, 3, True)
wall((56, 154), (159, 174), 51, 5)
roof(107, 74, 61, 44, 46)
wall((146, 93), (174, 79), 18, 2, True)
wall((91, 82), (146, 93), 26, 3)
roof(118, 41, 37, 29, 28)
for sign in (-1, 1):
    gild([(107, 78), (107+sign*9, 67), (107+sign*8, 62), (107+sign*14, 64),
          (107+sign*15, 67)], 3)
    dot(107+sign*9.4, 65, .85, '451a05')
    gild([(107+sign*61*t/40, 74+44*(1-(1-t/40)**1.65)+sign*61*.19*t/40)
          for t in range(18)], 4)
dot(107, 75, 3.5, 'faaa18')
dot(107, 75, 1.9, 'fff6ca')
glows(warm)
frame()
data = np.asarray(canvas) * (1 + noise.normal(0, .066, (N, N, 1)))
image(data).resize((256, 256), Image.Resampling.LANCZOS).save(Path(__file__).with_name('icon.png'))
