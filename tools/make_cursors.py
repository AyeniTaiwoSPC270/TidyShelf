import struct, os, sys
W = 32
def inside(poly, x, y):
    hit = False
    for i in range(len(poly)):
        (x1, y1), (x2, y2) = poly[i], poly[i-1]
        if (y1 > y) != (y2 > y) and x < (x2-x1)*(y-y1)/(y2-y1)+x1: hit = not hit
    return hit
def rect(x, y, w, h): return [(x, y), (x+w, y), (x+w, y+h), (x, y+h)]
SHAPES = {
    'arrow': ([[(1,1),(1,24),(7,19),(11,28),(16,26),(12,17),(20,17)]], (1,1)),
    'hand':  ([rect(10,2,5,17), rect(5,13,20,13), rect(15,9,4,8), rect(19,10,4,8), rect(22,12,4,8), rect(8,24,15,6)], (12,2)),
    'ibeam': ([rect(10,4,12,3), rect(14,6,4,20), rect(10,25,12,3)], (16,16)),
}
def pixels(shape, fill, edge):
    mask = [[any(inside(p, x+.5, y+.5) for p in shape) for x in range(W)] for y in range(W)]
    out = []
    for y in range(W):
        row = []
        for x in range(W):
            if mask[y][x]:
                border = any(not(0<=x+dx<W and 0<=y+dy<W and mask[y+dy][x+dx]) for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)))
                row.append(edge if border else fill)
            else: row.append((0,0,0,0))
        out.append(row)
    return out
def cur(path, grid, hot):
    data = b''.join(bytes((b,g,r,a)) for row in reversed(grid) for (r,g,b,a) in row)
    image = struct.pack('<IiiHHIIiiII', 40, W, W*2, 1, 32, 0, len(data), 0, 0, 0, 0) + data + bytes(4*W)
    header = struct.pack('<HHH', 0, 2, 1) + struct.pack('<BBBBHHII', W, W, 0, 0, hot[0], hot[1], len(image), 22)
    open(path, 'wb').write(header + image)
sets = {'Midnight': ((24,28,38,255), (255,255,255,255)), 'Sunflower': ((255,204,0,255), (20,20,20,255))}
for name, (fill, edge) in sets.items():
    folder = os.path.join(sys.argv[1], name); os.makedirs(folder, exist_ok=True)
    for shape, (polys, hot) in SHAPES.items():
        cur(os.path.join(folder, shape + '.cur'), pixels(polys, fill, edge), hot)
