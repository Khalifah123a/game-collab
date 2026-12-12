import os
import math
import random
from PIL import Image, ImageDraw

art_dir = r"d:\unity\game-collab\packet-courier\Assets\Resources\GeneratedArt"
os.makedirs(art_dir, exist_ok=True)

def blend_layer(base_im, draw_fn):
    layer = Image.new("RGBA", base_im.size, (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(layer))
    return Image.alpha_composite(base_im, layer)

# Helper for smooth catenary curve
def get_catenary_points(p1, p2, sag, num_points=32):
    pts = []
    x1, y1 = p1
    x2, y2 = p2
    for i in range(num_points + 1):
        t = i / float(num_points)
        x = x1 + (x2 - x1) * t
        linear_y = y1 + (y2 - y1) * t
        curve = 4.0 * t * (1.0 - t) * sag
        y = linear_y + curve
        pts.append((int(x), int(y)))
    return pts

def draw_smooth_cable(draw, p1, p2, sag, color, glow_color=None, width=2, straps=3):
    pts = get_catenary_points(p1, p2, sag, 32)
    if glow_color is not None:
        for i in range(len(pts) - 1):
            draw.line([pts[i], pts[i+1]], fill=glow_color, width=width + 2)
    for i in range(len(pts) - 1):
        draw.line([pts[i], pts[i+1]], fill=color, width=width)
    if straps > 0 and len(pts) > 6:
        step = len(pts) // (straps + 1)
        for k in range(step, len(pts) - 1, step):
            sx, sy = pts[k]
            draw.rectangle([sx - 1, sy - width, sx + 1, sy + width], fill=(10, 14, 24, 255), outline=(180, 210, 255, 200))

# =========================================================================
# WORLD 2: LAN PARTY / SUBNET RELAY HUB
# =========================================================================

def make_w2_layer0():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(im)

    # 1. Deep Datacenter Indigo Twilight Gradient
    for y in range(h):
        ratio = y / float(h)
        r = int(4 + 8 * ratio)
        g = int(8 + 16 * ratio)
        b = int(22 + 40 * ratio)
        d.line([(0, y), (w, y)], fill=(r, g, b, 255))

    # Scanlines
    def draw_scanlines(ld):
        for y in range(0, h, 2):
            ld.line([(0, y), (w, y)], fill=(0, 0, 0, 35))
    im = blend_layer(im, draw_scanlines)

    # Digital perspective grid floor (bottom 60px)
    horizon_y = 132
    def draw_grid_h(ld):
        for y in range(horizon_y, h, 6):
            persp = (y - horizon_y) / float(h - horizon_y)
            alpha = int(30 + 110 * persp)
            ld.line([(0, y), (w, y)], fill=(41, 121, 255, alpha))
    im = blend_layer(im, draw_grid_h)

    # Vanishing perspective lines
    center_x = 192
    def draw_grid_v(ld):
        for offset in range(-240, 241, 24):
            bottom_x = center_x + int(offset * 2.2)
            top_x = center_x + int(offset * 0.3)
            ld.line([(top_x, horizon_y), (bottom_x, h)], fill=(41, 121, 255, 45))
    im = blend_layer(im, draw_grid_v)

    # Distant Horizon Blade Server Monoliths (chassis pass, then LED pass)
    monoliths = []
    random.seed(192168)
    for rx in range(8, w, 28):
        rw = random.randint(18, 24)
        rh = random.randint(45, 95)
        ry = horizon_y - rh + 15
        leds = []
        for led_y in range(ry + 6, horizon_y, 8):
            if random.random() > 0.3:
                lcol = (0, 229, 255, 180) if random.random() > 0.4 else (0, 230, 118, 180)
                leds.append(([rx + 3, led_y, rx + 6, led_y + 2], lcol))
                if random.random() > 0.5:
                    leds.append(([rx + rw - 7, led_y, rx + rw - 4, led_y + 2], (124, 77, 255, 180)))
        monoliths.append((rx, ry, rw, leds))

    def draw_monoliths(ld):
        for rx, ry, rw, _ in monoliths:
            ld.rectangle([rx, ry, rx + rw, horizon_y + 15], fill=(8, 18, 38, 200), outline=(22, 45, 88, 240))
    im = blend_layer(im, draw_monoliths)

    def draw_monolith_leds(ld):
        for _, _, _, leds in monoliths:
            for rect, lcol in leds:
                ld.rectangle(rect, fill=lcol)
    im = blend_layer(im, draw_monolith_leds)

    # Seamless wrap
    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w2_layer0.png"))
    print("Generated bg_w2_layer0.png")

def make_w2_layer1():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Overhead Industrial Cable Ladder Tray across ceiling
    d.line([(0, 22), (w, 22)], fill=(45, 75, 120, 255), width=3)
    d.line([(0, 30), (w, 30)], fill=(30, 52, 90, 255), width=2)
    for rung in range(6, w, 12):
        d.line([(rung, 22), (rung, 30)], fill=(40, 68, 110, 255), width=2)
    # Suspension rods
    for drop in [24, 88, 152, 216, 280, 344]:
        d.line([(drop, 0), (drop, 22)], fill=(32, 55, 92, 255), width=2)
        d.rectangle([drop - 2, 20, drop + 2, 24], fill=(0, 229, 255, 180))

    # Grand 19-inch Server Racks
    main_racks = [
        (35, 42, 68, h - 42),
        (148, 28, 78, h - 28),
        (284, 46, 72, h - 46)
    ]
    for rx, ry, rw, rh in main_racks:
        d.rectangle([rx, ry, rx + rw, ry + rh], fill=(10, 16, 32, 245), outline=(35, 60, 105, 255), width=2)
        # Server blade units (1U/2U)
        for u_y in range(ry + 8, ry + rh - 12, 16):
            d.rectangle([rx + 4, u_y, rx + rw - 4, u_y + 13], fill=(14, 24, 48, 255), outline=(24, 42, 78, 255))
            # Louvers
            for vx in range(rx + 8, rx + 26, 3):
                d.line([(vx, u_y + 3), (vx, u_y + 10)], fill=(6, 12, 24, 255))
            # RJ45 Jacks cluster with link lights
            for port in range(4):
                px = rx + 30 + port * 8
                py = u_y + 4
                d.rectangle([px, py, px + 5, py + 5], fill=(2, 6, 14, 255), outline=(0, 229, 255, 140))
                led_col = (0, 229, 255, 255) if (port + u_y) % 2 == 0 else (0, 230, 118, 255)
                if (port + u_y) % 5 == 0: led_col = (255, 170, 0, 255)
                d.point((px + 2, py - 2), fill=led_col)

    # Seamless wrap
    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w2_layer1.png"))
    print("Generated bg_w2_layer1.png")

def make_w2_layer2():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Smooth Catenary Cable Bundles (No zig-zags!)
    spans = [
        ((0, 32), (70, 62), 18),
        ((103, 62), (148, 50), 16),
        ((226, 50), (284, 68), 20),
        ((356, 68), (w, 36), 18)
    ]
    for p1, p2, base_sag in spans:
        # Cyan Cat6 bundle
        draw_smooth_cable(d, p1, p2, base_sag, (0, 229, 255, 240), (0, 229, 255, 80), width=2, straps=3)
        # Yellow Cat6 bundle (sags slightly lower)
        p1_b = (p1[0], p1[1] + 3)
        p2_b = (p2[0], p2[1] + 3)
        draw_smooth_cable(d, p1_b, p2_b, base_sag + 4, (255, 214, 0, 235), (255, 214, 0, 70), width=2, straps=2)
        # Cobalt Blue 10GbE bundle
        p1_c = (p1[0], p1[1] + 6)
        p2_c = (p2[0], p2[1] + 6)
        draw_smooth_cable(d, p1_c, p2_c, base_sag + 8, (41, 121, 255, 235), None, width=2, straps=2)
        # Violet fiber optic bundle
        p1_d = (p1[0], p1[1] + 9)
        p2_d = (p2[0], p2[1] + 9)
        draw_smooth_cable(d, p1_d, p2_d, base_sag + 12, (124, 77, 255, 240), (124, 77, 255, 75), width=2, straps=3)

    # Vertical cable drops along rack sides
    for vx in [33, 105, 146, 228, 282, 358]:
        d.line([(vx, 32), (vx, h - 20)], fill=(0, 229, 255, 200), width=2)
        d.line([(vx + 2, 36), (vx + 2, h - 20)], fill=(124, 77, 255, 180), width=1)
        for strap_y in range(45, h - 25, 20):
            d.rectangle([vx - 2, strap_y, vx + 4, strap_y + 2], fill=(10, 16, 28, 255), outline=(200, 225, 255, 200))

    # Optical glowing packet pulses
    random.seed(8080)
    for _ in range(25):
        px = random.randint(10, w - 10)
        py = random.randint(35, 120)
        d.rectangle([px, py, px + 2, py + 1], fill=(255, 255, 255, 255))
        d.rectangle([px - 1, py, px + 3, py + 1], fill=(0, 229, 255, 160))

    # Seamless wrap
    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w2_layer2.png"))
    print("Generated bg_w2_layer2.png")


# =========================================================================
# WORLD 3: DARK WEB / ENCRYPTED TRENCH
# =========================================================================

def make_w3_layer0():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(im)

    # Deep abyss teal to void darkness
    for y in range(h):
        ratio = y / float(h)
        r = int(2 + 6 * ratio)
        g = int(8 + 18 * ratio)
        b = int(14 + 22 * ratio)
        d.line([(0, y), (w, y)], fill=(r, g, b, 255))

    # Cascading SHA-256 Hex Bytecode Waterfalls
    def draw_waterfalls(ld):
        random.seed(9050)
        for col_x in range(6, w, 14):
            stream_len = random.randint(18, 50)
            start_y = random.randint(0, 140)
            for i in range(stream_len):
                py = (start_y + i * 3) % h
                fade = 1.0 - (i / float(stream_len))
                teal = int(80 + 175 * fade)
                ld.point((col_x, py), fill=(0, teal, int(teal * 0.85), int(fade * 160)))
                if i == stream_len - 1:
                    ld.point((col_x, py), fill=(180, 255, 240, 230))
    im = blend_layer(im, draw_waterfalls)

    # Trench canyon silhouettes at horizon
    def draw_canyon(ld):
        ld.polygon([(0, 140), (70, 120), (140, 150), (220, 115), (310, 145), (w, 130), (w, h), (0, h)], fill=(4, 14, 20, 220))
    im = blend_layer(im, draw_canyon)

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w3_layer0.png"))
    print("Generated bg_w3_layer0.png")

def make_w3_layer1():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # 3x Gyroscopic Tor Onion Routers (at x=64, x=192, x=320)
    for cx in [64, 192, 320]:
        cy = 75
        # Concentric wireframe rings
        d.ellipse([cx - 28, cy - 28, cx + 28, cy + 28], outline=(0, 255, 200, 180), width=1)
        d.ellipse([cx - 20, cy - 10, cx + 20, cy + 10], outline=(124, 77, 255, 200), width=1)
        d.ellipse([cx - 10, cy - 20, cx + 10, cy + 20], outline=(0, 229, 255, 180), width=1)
        d.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(255, 255, 255, 240), outline=(0, 255, 200, 255))

    # Laser peer-to-peer transmission beams
    d.line([(64, 75), (192, 75)], fill=(0, 255, 220, 160), width=1)
    d.line([(192, 75), (320, 75)], fill=(124, 77, 255, 160), width=1)

    # Classified Server Vault Towers at bottom
    for vx, vy, vw in [(16, 110, 36), (140, 95, 42), (270, 105, 38)]:
        d.rectangle([vx, vy, vx + vw, h], fill=(6, 16, 24, 245), outline=(0, 180, 160, 255), width=2)
        # Red padlock insignia
        pcx = vx + vw // 2
        pcy = vy + 16
        d.rectangle([pcx - 5, pcy - 2, pcx + 5, pcy + 8], fill=(255, 42, 85, 255))
        d.ellipse([pcx - 4, pcy - 8, pcx + 4, pcy], outline=(255, 120, 150, 255), width=2)

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w3_layer1.png"))
    print("Generated bg_w3_layer1.png")

def make_w3_layer2():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Stalactites dripping data bits from ceiling
    for sx in range(12, w, 24):
        sh = (sx * 7) % 35 + 15
        d.polygon([(sx - 6, 0), (sx + 6, 0), (sx, sh)], fill=(8, 22, 30, 250), outline=(0, 200, 180, 200))
        # Dropping bit droplet
        d.ellipse([sx - 1, sh + 8, sx + 2, sh + 12], fill=(0, 255, 220, 230))

    # Thick aquamarine fiber conduits across bottom
    d.line([(0, 168), (w, 168)], fill=(0, 229, 255, 220), width=3)
    d.line([(0, 174), (w, 174)], fill=(0, 180, 160, 200), width=2)
    for bx in range(15, w, 32):
        d.rectangle([bx, 165, bx + 6, 177], fill=(124, 77, 255, 255))

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w3_layer2.png"))
    print("Generated bg_w3_layer2.png")


# =========================================================================
# WORLD 4: SATELLITE RELAY / OVERCLOCK CORE
# =========================================================================

def make_w4_layer0():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(im)

    # Deep Space Void gradient
    for y in range(h):
        ratio = y / float(h)
        r = int(5 + 15 * ratio)
        g = int(5 + 12 * ratio)
        b = int(14 + 20 * ratio)
        d.line([(0, y), (w, y)], fill=(r, g, b, 255))

    # Starfield
    def draw_stars(ld):
        random.seed(42042)
        for _ in range(120):
            sx = random.randint(0, w - 1)
            sy = random.randint(0, 140)
            bright = random.randint(140, 255)
            scol = (bright, bright, int(bright * 0.8), 220) if random.random() > 0.3 else (0, 229, 255, 200)
            ld.point((sx, sy), fill=scol)
    im = blend_layer(im, draw_stars)

    # Earth Atmospheric Limb Curve in distance (glow then crisp arc)
    im = blend_layer(im, lambda ld: ld.arc([-100, 90, w + 100, 360], 180, 360, fill=(0, 180, 255, 120), width=6))
    im = blend_layer(im, lambda ld: ld.arc([-100, 93, w + 100, 360], 180, 360, fill=(0, 240, 255, 220), width=2))

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w4_layer0.png"))
    print("Generated bg_w4_layer0.png")

def make_w4_layer1():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Orbital Carbon Truss Backbone across horizon
    d.line([(0, 85), (w, 85)], fill=(80, 85, 110, 255), width=3)
    d.line([(0, 102), (w, 102)], fill=(60, 65, 85, 255), width=3)
    # Triangular webbing
    for tx in range(0, w, 18):
        d.line([(tx, 85), (tx + 9, 102)], fill=(100, 110, 140, 220), width=1)
        d.line([(tx + 9, 102), (tx + 18, 85)], fill=(100, 110, 140, 220), width=1)

    # Photovoltaic Solar Wings (Left: 40..110, Right: 270..340)
    for sx1, sx2 in [(40, 115), (265, 340)]:
        d.rectangle([sx1, 55, sx2, 80], fill=(12, 28, 55, 240), outline=(255, 214, 0, 220), width=2)
        # Solar cell grid
        for cx in range(sx1 + 8, sx2, 10):
            d.line([(cx, 55), (cx, 80)], fill=(0, 229, 255, 160))
        d.line([(sx1, 67), (sx2, 67)], fill=(0, 229, 255, 160))

    # Ion Engine Thrusters firing golden plumes
    for ex in [170, 210]:
        d.rectangle([ex - 6, 102, ex + 6, 112], fill=(45, 45, 55, 255), outline=(255, 170, 0, 255))
        d.polygon([(ex - 5, 112), (ex + 5, 112), (ex, 138)], fill=(255, 200, 50, 200))
        d.polygon([(ex - 2, 112), (ex + 2, 112), (ex, 126)], fill=(255, 255, 255, 255))

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w4_layer1.png"))
    print("Generated bg_w4_layer1.png")

def make_w4_layer2():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Glowing Copper Thermal Heat Pipes & Radiator Fins
    d.line([(0, 150), (w, 150)], fill=(255, 140, 0, 255), width=3)
    d.line([(0, 156), (w, 156)], fill=(180, 80, 10, 255), width=2)
    # Heat sink fins
    for fx in range(10, w, 8):
        d.line([(fx, 142), (fx, 150)], fill=(255, 200, 80, 240), width=2)

    # Laser Uplink Emitter Beam firing into sky
    beam_x = 192
    d.line([(beam_x, 0), (beam_x, 90)], fill=(255, 214, 0, 180), width=3)
    d.line([(beam_x, 0), (beam_x, 90)], fill=(255, 255, 255, 240), width=1)

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w4_layer2.png"))
    print("Generated bg_w4_layer2.png")


# =========================================================================
# WORLD 5: ROOTKIT CORE / KERNEL PANIC GLITCH VOID
# =========================================================================

def make_w5_layer0():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(im)

    # Dark Crimson Abyss
    for y in range(h):
        ratio = y / float(h)
        r = int(10 + 28 * ratio)
        g = int(2 + 4 * ratio)
        b = int(4 + 8 * ratio)
        d.line([(0, y), (w, y)], fill=(r, g, b, 255))

    # Dual 3D Perspective Grid (Floor & Ceiling vanishing to horizon y=96)
    horizon_y = 96
    def draw_grid_h(ld):
        for y in range(horizon_y, h, 6):
            persp = (y - horizon_y) / float(h - horizon_y)
            ld.line([(0, y), (w, y)], fill=(255, 23, 68, int(25 + 130 * persp)))
        for y in range(0, horizon_y, 6):
            persp = (horizon_y - y) / float(horizon_y)
            ld.line([(0, y), (w, y)], fill=(255, 23, 68, int(25 + 130 * persp)))
    im = blend_layer(im, draw_grid_h)

    center_x = 192
    def draw_grid_v(ld):
        for offset in range(-240, 241, 24):
            bx = center_x + int(offset * 2.2)
            tx = center_x + int(offset * 0.2)
            ld.line([(tx, horizon_y), (bx, h)], fill=(255, 42, 85, 55))
            ld.line([(tx, horizon_y), (bx, 0)], fill=(255, 42, 85, 55))
    im = blend_layer(im, draw_grid_v)

    # Red Lightning Arcs
    def draw_lightning(ld):
        random.seed(666)
        for lx in [80, 300]:
            cur_x = lx
            for ly in range(0, horizon_y - 15, 6):
                next_x = cur_x + random.randint(-4, 4)
                ld.line([(cur_x, ly), (next_x, ly + 6)], fill=(255, 80, 110, 220), width=1)
                cur_x = next_x
    im = blend_layer(im, draw_lightning)

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w5_layer0.png"))
    print("Generated bg_w5_layer0.png")

def make_w5_layer1():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Colossal Corrupted CPU Core Monolith at center
    cx, cy = 192, 96
    cw, ch = 90, 80
    d.rectangle([cx - cw//2, cy - ch//2, cx + cw//2, cy + ch//2], fill=(16, 4, 8, 250), outline=(255, 23, 68, 255), width=2)
    # Gold CPU pins around perimeter
    for px in range(cx - cw//2 + 4, cx + cw//2 - 4, 5):
        d.line([(px, cy - ch//2 - 3), (px, cy - ch//2)], fill=(255, 214, 0, 255))
        d.line([(px, cy + ch//2), (px, cy + ch//2 + 3)], fill=(255, 214, 0, 255))

    # Demonic Glowing Cyber Eye at core
    d.ellipse([cx - 24, cy - 14, cx + 24, cy + 14], fill=(40, 6, 14, 255), outline=(255, 23, 68, 255), width=2)
    d.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=(255, 23, 68, 255))
    d.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=(255, 255, 255, 255))

    # Floating Corrupted BSOD Windows
    for bx, by in [(45, 45), (285, 40)]:
        d.rectangle([bx, by, bx + 55, by + 35], fill=(8, 12, 35, 230), outline=(0, 229, 255, 200), width=1)
        d.rectangle([bx, by, bx + 55, by + 8], fill=(0, 120, 215, 255))
        d.line([(bx + 4, by + 14), (bx + 45, by + 14)], fill=(255, 255, 255, 200))
        d.line([(bx + 4, by + 20), (bx + 35, by + 20)], fill=(255, 42, 85, 220))

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w5_layer1.png"))
    print("Generated bg_w5_layer1.png")

def make_w5_layer2():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Chromatic Aberration RGB split horizontal glitch slices
    random.seed(1337)
    for _ in range(12):
        gy = random.randint(20, h - 30)
        gx = random.randint(10, w - 80)
        gw = random.randint(30, 90)
        d.rectangle([gx, gy, gx + gw, gy + 2], fill=(0, 240, 255, 180)) # Cyan shift
        d.rectangle([gx + 3, gy + 1, gx + gw + 3, gy + 3], fill=(255, 20, 80, 180)) # Red shift
        d.rectangle([gx + 1, gy + 1, gx + gw - 1, gy + 2], fill=(255, 255, 255, 230)) # Overlap core

    # Corrupted pulsing crimson conduits
    d.line([(0, 160), (w, 160)], fill=(255, 23, 68, 240), width=3)
    d.line([(0, 166), (w, 166)], fill=(140, 10, 30, 220), width=2)

    for y in range(h):
        im.putpixel((w - 1, y), im.getpixel((0, y)))

    im.save(os.path.join(art_dir, "bg_w5_layer2.png"))
    print("Generated bg_w5_layer2.png")


# =========================================================================
# HIGH-CONTRAST GROUND & PLATFORM TILES (WORLDS 2 - 5)
# =========================================================================

def make_ground_w2():
    gw, gh = 32, 16
    im = Image.new("RGBA", (gw, gh), (10, 16, 32, 255))
    d = ImageDraw.Draw(im)

    # Substrate: Dark Server Rack Chassis
    for y in range(gh):
        for x in range(gw):
            base_b = 32 + ((x * 5 + y * 7) % 7) * 2
            im.putpixel((x, y), (12, 18, base_b, 255))

    # Vertical cooling slots / copper traces
    for vx in [6, 14, 22, 28]:
        for vy in range(3, gh - 1):
            im.putpixel((vx, vy), (20, 50, 95, 255))
    # RJ45 pin cluster
    for px, py in [(8, 6), (18, 6), (12, 11), (24, 11)]:
        d.rectangle([px, py, px + 1, py + 1], fill=(0, 229, 255, 255))

    # Top Rim (CRITICAL CONTRAST LAYER)
    # Row 0: Brilliant white-cyan specular highlight line
    for x in range(gw):
        spec = 255 if (x % 4 in (1, 2)) else 230
        im.putpixel((x, 0), (spec, spec, 255, 255))
    # Row 1: Vivid Electric Blue Energy Rail
    for x in range(gw):
        im.putpixel((x, 1), (0, 180, 255, 255))
    # Row 2: Deep Dark Bevel (Contrast Separation Shadow)
    for x in range(gw):
        im.putpixel((x, 2), (4, 6, 14, 255))
    # Bottom seam
    for x in range(gw):
        im.putpixel((x, gh - 1), (6, 10, 20, 255))

    im.save(os.path.join(art_dir, "ground_w2.png"))
    print("Saved ground_w2.png")

def make_platform_oneway_w2():
    ow, oh = 32, 8
    im = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))

    # Catwalk grating body (Rows 3 to 6) - high opacity, server tray grid
    for y in range(3, oh - 1):
        for x in range(ow):
            is_grid = ((x + y) % 4 == 0) or ((x - y) % 4 == 0) or (x in (0, 1, ow-2, ow-1))
            if is_grid:
                im.putpixel((x, y), (41, 121, 255, 245))
            else:
                im.putpixel((x, y), (10, 16, 32, 220)) # Dark interior backing

    # Endcaps
    for y in range(1, oh):
        im.putpixel((0, y), (0, 229, 255, 255))
        im.putpixel((1, y), (20, 80, 160, 255))
        im.putpixel((ow - 2, y), (20, 80, 160, 255))
        im.putpixel((ow - 1, y), (0, 229, 255, 255))

    # Row 0: Brilliant white specular edge
    for x in range(ow):
        im.putpixel((x, 0), (235, 245, 255, 255))
    # Row 1: Vivid Electric Blue rail
    for x in range(ow):
        im.putpixel((x, 1), (0, 210, 255, 255))
    # Row 2: Deep dark bevel shadow
    for x in range(ow):
        im.putpixel((x, 2), (4, 8, 16, 255))
    # Bottom edge: Violet optical underglow
    for x in range(ow):
        im.putpixel((x, oh - 1), (124, 77, 255, 240))

    im.save(os.path.join(art_dir, "platform_oneway_w2.png"))
    print("Saved platform_oneway_w2.png")


def make_ground_w3():
    gw, gh = 32, 16
    im = Image.new("RGBA", (gw, gh), (6, 18, 24, 255))
    d = ImageDraw.Draw(im)

    for y in range(gh):
        for x in range(gw):
            base_g = 18 + ((x * 3 + y * 5) % 6) * 2
            im.putpixel((x, y), (6, base_g, 26, 255))

    for vx in [5, 13, 21, 27]:
        for vy in range(3, gh - 1):
            im.putpixel((vx, vy), (10, 65, 75, 255))

    # Top Rim: Aquamarine Highlight
    for x in range(gw):
        spec = 255 if (x % 4 in (1, 2)) else 235
        im.putpixel((x, 0), (spec, 255, 255, 255))
    for x in range(gw):
        im.putpixel((x, 1), (0, 255, 210, 255))
    for x in range(gw):
        im.putpixel((x, 2), (2, 8, 12, 255))
    for x in range(gw):
        im.putpixel((x, gh - 1), (4, 12, 16, 255))

    im.save(os.path.join(art_dir, "ground_w3.png"))
    print("Saved ground_w3.png")

def make_platform_oneway_w3():
    ow, oh = 32, 8
    im = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))

    for y in range(3, oh - 1):
        for x in range(ow):
            is_grid = ((x + y) % 4 == 0) or ((x - y) % 4 == 0) or (x in (0, 1, ow-2, ow-1))
            if is_grid:
                im.putpixel((x, y), (0, 200, 180, 245))
            else:
                im.putpixel((x, y), (6, 18, 24, 220))

    for y in range(1, oh):
        im.putpixel((0, y), (0, 255, 220, 255))
        im.putpixel((1, y), (0, 140, 120, 255))
        im.putpixel((ow - 2, y), (0, 140, 120, 255))
        im.putpixel((ow - 1, y), (0, 255, 220, 255))

    for x in range(ow):
        im.putpixel((x, 0), (230, 255, 250, 255))
    for x in range(ow):
        im.putpixel((x, 1), (0, 255, 220, 255))
    for x in range(ow):
        im.putpixel((x, 2), (2, 8, 10, 255))
    for x in range(ow):
        im.putpixel((x, oh - 1), (0, 180, 200, 240))

    im.save(os.path.join(art_dir, "platform_oneway_w3.png"))
    print("Saved platform_oneway_w3.png")


def make_ground_w4():
    gw, gh = 32, 16
    im = Image.new("RGBA", (gw, gh), (24, 18, 10, 255))
    d = ImageDraw.Draw(im)

    for y in range(gh):
        for x in range(gw):
            base_r = 24 + ((x * 5 + y * 7) % 6) * 3
            im.putpixel((x, y), (base_r, 16, 8, 255))

    for vx in [6, 14, 22, 28]:
        for vy in range(3, gh - 1):
            im.putpixel((vx, vy), (90, 60, 20, 255))

    # Top Rim: Solar Gold Highlight
    for x in range(gw):
        spec = 255 if (x % 4 in (1, 2)) else 235
        im.putpixel((x, 0), (255, 255, spec, 255))
    for x in range(gw):
        im.putpixel((x, 1), (255, 190, 0, 255))
    for x in range(gw):
        im.putpixel((x, 2), (14, 8, 2, 255))
    for x in range(gw):
        im.putpixel((x, gh - 1), (18, 12, 4, 255))

    im.save(os.path.join(art_dir, "ground_w4.png"))
    print("Saved ground_w4.png")

def make_platform_oneway_w4():
    ow, oh = 32, 8
    im = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))

    for y in range(3, oh - 1):
        for x in range(ow):
            is_grid = ((x + y) % 4 == 0) or ((x - y) % 4 == 0) or (x in (0, 1, ow-2, ow-1))
            if is_grid:
                im.putpixel((x, y), (255, 170, 0, 245))
            else:
                im.putpixel((x, y), (24, 16, 8, 220))

    for y in range(1, oh):
        im.putpixel((0, y), (255, 214, 0, 255))
        im.putpixel((1, y), (180, 110, 0, 255))
        im.putpixel((ow - 2, y), (180, 110, 0, 255))
        im.putpixel((ow - 1, y), (255, 214, 0, 255))

    for x in range(ow):
        im.putpixel((x, 0), (255, 250, 230, 255))
    for x in range(ow):
        im.putpixel((x, 1), (255, 200, 20, 255))
    for x in range(ow):
        im.putpixel((x, 2), (12, 8, 2, 255))
    for x in range(ow):
        im.putpixel((x, oh - 1), (255, 120, 0, 240))

    im.save(os.path.join(art_dir, "platform_oneway_w4.png"))
    print("Saved platform_oneway_w4.png")


def make_ground_w5():
    gw, gh = 32, 16
    im = Image.new("RGBA", (gw, gh), (20, 6, 10, 255))
    d = ImageDraw.Draw(im)

    for y in range(gh):
        for x in range(gw):
            base_r = 20 + ((x * 7 + y * 3) % 7) * 2
            im.putpixel((x, y), (base_r, 4, 8, 255))

    for vx in [6, 14, 22, 28]:
        for vy in range(3, gh - 1):
            im.putpixel((vx, vy), (85, 15, 25, 255))

    # Top Rim: Crimson Glitch Highlight
    for x in range(gw):
        spec = 255 if (x % 4 in (1, 2)) else 235
        im.putpixel((x, 0), (255, spec, spec, 255))
    for x in range(gw):
        im.putpixel((x, 1), (255, 23, 68, 255))
    for x in range(gw):
        im.putpixel((x, 2), (12, 2, 4, 255))
    for x in range(gw):
        im.putpixel((x, gh - 1), (16, 4, 6, 255))

    im.save(os.path.join(art_dir, "ground_w5.png"))
    print("Saved ground_w5.png")

def make_platform_oneway_w5():
    ow, oh = 32, 8
    im = Image.new("RGBA", (ow, oh), (0, 0, 0, 0))

    for y in range(3, oh - 1):
        for x in range(ow):
            is_grid = ((x + y) % 4 == 0) or ((x - y) % 4 == 0) or (x in (0, 1, ow-2, ow-1))
            if is_grid:
                im.putpixel((x, y), (255, 42, 85, 245))
            else:
                im.putpixel((x, y), (20, 6, 10, 220))

    for y in range(1, oh):
        im.putpixel((0, y), (255, 60, 100, 255))
        im.putpixel((1, y), (160, 15, 40, 255))
        im.putpixel((ow - 2, y), (160, 15, 40, 255))
        im.putpixel((ow - 1, y), (255, 60, 100, 255))

    for x in range(ow):
        im.putpixel((x, 0), (255, 235, 240, 255))
    for x in range(ow):
        im.putpixel((x, 1), (255, 23, 68, 255))
    for x in range(ow):
        im.putpixel((x, 2), (12, 2, 4, 255))
    for x in range(ow):
        im.putpixel((x, oh - 1), (255, 0, 50, 240))

    im.save(os.path.join(art_dir, "platform_oneway_w5.png"))
    print("Saved platform_oneway_w5.png")


if __name__ == "__main__":
    # World 2
    make_w2_layer0()
    make_w2_layer1()
    make_w2_layer2()
    make_ground_w2()
    make_platform_oneway_w2()

    # World 3
    make_w3_layer0()
    make_w3_layer1()
    make_w3_layer2()
    make_ground_w3()
    make_platform_oneway_w3()

    # World 4
    make_w4_layer0()
    make_w4_layer1()
    make_w4_layer2()
    make_ground_w4()
    make_platform_oneway_w4()

    # World 5
    make_w5_layer0()
    make_w5_layer1()
    make_w5_layer2()
    make_ground_w5()
    make_platform_oneway_w5()

    print("ALL WORLDS (2-5) PARALLAX LAYERS AND TILES SUCCESSFULLY GENERATED!")
