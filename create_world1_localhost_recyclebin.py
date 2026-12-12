import os
import math
import random
from PIL import Image, ImageDraw, ImageFont

art_dir = r"d:\unity\game-collab\packet-courier\Assets\Resources\GeneratedArt"
os.makedirs(art_dir, exist_ok=True)

# -----------------------------------------------------------------------------
# Helper: Generate Unity Sprite .meta file with FullRect (spriteMeshType: 0)
# -----------------------------------------------------------------------------
def write_sprite_meta(meta_path, guid, ppu=16, border=(0,0,0,0)):
    meta_content = f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: {border[0]}, y: {border[1]}, z: {border[2]}, w: {border[3]}}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationMethod: 0
  spriteTessellationDetail: -1
  spriteGeometrySubdivision: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
    if not os.path.exists(meta_path):
        with open(meta_path, "w", encoding="utf-8") as f:
            f.write(meta_content)

# -----------------------------------------------------------------------------
# 1. World 1 Layer 0 (Far Sky / CRT Matrix Void / Localhost Terminal & Recycle Bin)
# -----------------------------------------------------------------------------
def _blend_layer(base_im, draw_fn):
    layer = Image.new("RGBA", base_im.size, (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(layer))
    return Image.alpha_composite(base_im, layer)

def make_layer0():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 255))
    d = ImageDraw.Draw(im)

    # Dark CRT phosphor void gradient
    for y in range(h):
        ratio = y / float(h)
        # Deep dark emerald twilight to CRT terminal darkness
        r = int(2 + 4 * ratio)
        g = int(8 + 16 * ratio)
        b = int(5 + 10 * ratio)
        d.line([(0, y), (w, y)], fill=(r, g, b, 255))

    # CRT scanlines
    def draw_scanlines(ld):
        for y in range(0, h, 2):
            ld.line([(0, y), (w, y)], fill=(0, 0, 0, 45))
    im = _blend_layer(im, draw_scanlines)

    horizon_y = 128
    # Wireframe Perspective Grid Floor (bottom 65 pixels)
    def draw_grid_h(ld):
        for y in range(horizon_y, h, 6):
            persp = (y - horizon_y) / float(h - horizon_y)
            alpha = int(40 + 130 * persp)
            ld.line([(0, y), (w, y)], fill=(0, 255, 120, alpha))
    im = _blend_layer(im, draw_grid_h)

    # Vanishing perspective lines
    center_x = 192
    def draw_grid_v(ld):
        for offset in range(-240, 241, 24):
            bottom_x = center_x + int(offset * 2.2)
            top_x = center_x + int(offset * 0.3)
            ld.line([(top_x, horizon_y), (bottom_x, h)], fill=(0, 255, 140, 55))
    im = _blend_layer(im, draw_grid_v)

    # Phosphor Matrix Rain Streamers (seamless x wrapping)
    def draw_rain(ld):
        random.seed(127001)
        for col_x in range(4, w, 16):
            stream_len = random.randint(15, 45)
            start_y = random.randint(0, horizon_y - 20)
            for i in range(stream_len):
                py = (start_y + i * 4) % horizon_y
                fade = 1.0 - (i / float(stream_len))
                green = int(120 + 135 * fade)
                ld.point((col_x, py), fill=(0, green, 80, int(fade * 180)))
                if i == stream_len - 1:
                    # Leading bright white-green droplet
                    ld.point((col_x, py), fill=(200, 255, 220, 240))
                    ld.point((col_x + 1, py), fill=(0, 255, 120, 150))
    im = _blend_layer(im, draw_rain)

    # Giant CRT Monitor in the sky: "127.0.0.1 // LOCALHOST"
    m1_x1, m1_y1, m1_x2, m1_y2 = 36, 18, 164, 76
    def draw_monitor_base(ld):
        ld.rectangle([m1_x1, m1_y1, m1_x2, m1_y2], fill=(4, 18, 12, 220), outline=(0, 255, 130, 200))
    im = _blend_layer(im, draw_monitor_base)

    def draw_monitor_ui(ld):
        random.seed(127001)
        ld.rectangle([m1_x1 + 3, m1_y1 + 3, m1_x2 - 3, m1_y2 - 3], outline=(0, 180, 90, 120))
        ld.rectangle([m1_x1 + 4, m1_y1 + 4, m1_x2 - 4, m1_y1 + 14], fill=(0, 60, 35, 230))
        ld.ellipse([m1_x1 + 8, m1_y1 + 7, m1_x1 + 12, m1_y1 + 11], fill=(0, 255, 120, 255))
        ld.ellipse([m1_x1 + 16, m1_y1 + 7, m1_x1 + 20, m1_y1 + 11], fill=(0, 200, 255, 255))
        for ty in range(m1_y1 + 20, m1_y2 - 8, 8):
            line_w = random.randint(40, 100)
            ld.line([(m1_x1 + 10, ty), (m1_x1 + 10 + line_w, ty)], fill=(0, 255, 140, 175), width=2)
            if ty == m1_y1 + 20:
                ld.rectangle([m1_x1 + 10 + line_w + 4, ty - 1, m1_x1 + 10 + line_w + 10, ty + 3], fill=(0, 255, 180, 240))
    im = _blend_layer(im, draw_monitor_ui)

    # Giant Wireframe Recycle Bin Icon (Right): at x = 220..340, y = 16..84
    rb_cx = 280
    rb_cy = 50
    def draw_bin_base(ld):
        ld.polygon([(rb_cx - 28, rb_cy - 20), (rb_cx + 28, rb_cy - 20),
                    (rb_cx + 20, rb_cy + 26), (rb_cx - 20, rb_cy + 26)],
                   fill=(6, 24, 20, 210), outline=(0, 230, 255, 230))
        ld.rectangle([rb_cx - 32, rb_cy - 26, rb_cx + 32, rb_cy - 21], fill=(10, 40, 35, 240), outline=(0, 255, 200, 255))
        ld.rectangle([rb_cx - 10, rb_cy - 31, rb_cx + 10, rb_cy - 26], fill=(0, 255, 200, 255))
        ld.rectangle([rb_cx - 36, rb_cy + 30, rb_cx + 36, rb_cy + 38], fill=(0, 30, 25, 200), outline=(0, 255, 160, 180))
    im = _blend_layer(im, draw_bin_base)

    def draw_bin_details(ld):
        for rib_x in [-14, -5, 5, 14]:
            ld.line([(rb_cx + rib_x, rb_cy - 18), (rb_cx + int(rib_x * 0.75), rb_cy + 24)], fill=(0, 255, 180, 160), width=1)
        arrow_color = (0, 255, 140, 230)
        p1 = (rb_cx, rb_cy - 8)
        p2 = (rb_cx + 10, rb_cy + 10)
        p3 = (rb_cx - 10, rb_cy + 10)
        ld.line([p1, p2, p3, p1], fill=arrow_color, width=2)
        ld.line([(rb_cx - 30, rb_cy + 34), (rb_cx + 30, rb_cy + 34)], fill=(0, 255, 180, 220), width=2)
    im = _blend_layer(im, draw_bin_details)

    # Wrap-around edge smoothing (ensure x=0 and x=383 match)
    for y in range(h):
        c0 = im.getpixel((0, y))
        im.putpixel((w - 1, y), c0)

    im.save(os.path.join(art_dir, "bg_w1_layer0.png"))
    write_sprite_meta(os.path.join(art_dir, "bg_w1_layer0.png.meta"), "w1_layer0_localhost_fullrect_001")
    print("Generated bg_w1_layer0.png")

# -----------------------------------------------------------------------------
# 2. World 1 Layer 1 (Mid Infrastructure / Memory Dumps, Trash Drawers, LEDs)
# -----------------------------------------------------------------------------
def make_layer1():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    # Piles of discarded server racks, floppy dump stacks, and memory banks
    random.seed(404127)
    
    # Structural silhouettes at bottom
    for col in range(0, w, 48):
        rack_w = 42
        rack_h = random.randint(65, 115)
        rx1 = col + 3
        rx2 = rx1 + rack_w
        ry1 = h - rack_h
        ry2 = h

        # Server rack / trash drawer chassis
        d.rectangle([rx1, ry1, rx2, ry2], fill=(8, 22, 18, 235), outline=(0, 180, 120, 220))
        # Slots / modular drive bays
        for slot_y in range(ry1 + 8, ry2 - 10, 14):
            d.rectangle([rx1 + 4, slot_y, rx2 - 4, slot_y + 9], fill=(14, 34, 28, 240), outline=(0, 120, 80, 160))
            # Blinking LED indicators (Green, Amber, Red for corrupted/deleted status)
            led_color = random.choice([
                (0, 255, 120, 255),  # Normal OK
                (255, 180, 20, 255), # Corrupted warning
                (255, 40, 60, 255),  # Deleted / Null
                (0, 220, 255, 255)   # Loopback active
            ])
            d.rectangle([rx1 + 7, slot_y + 3, rx1 + 10, slot_y + 6], fill=led_color)
            d.rectangle([rx1 + 13, slot_y + 3, rx1 + 16, slot_y + 6], fill=(0, 255, 120, 200))
            # Drive label / byte bar
            d.line([(rx1 + 20, slot_y + 4), (rx2 - 8, slot_y + 4)], fill=(0, 160, 100, 180), width=1)

        # Hanging severed ribbon cables between racks
        next_rx = (rx2 + 12)
        if next_rx < w:
            for c_i in range(3):
                sag = random.randint(12, 28)
                p_start = (rx2, ry1 + 15 + c_i * 6)
                p_end = (next_rx, ry1 + 25 + c_i * 6)
                p_mid = ((p_start[0] + p_end[0]) // 2, max(p_start[1], p_end[1]) + sag)
                d.line([p_start, p_mid, p_end], fill=(0, 140, 100, 180), width=1)

    # Discarded Floppy Disk & Core Dump Pile at x=160..240
    pile_x = 180
    for f in range(6):
        fy = h - 25 - f * 8
        fx = pile_x + (f % 2) * 8 - 4
        # Floppy square
        d.rectangle([fx, fy, fx + 32, fy + 22], fill=(12, 38, 30, 245), outline=(0, 230, 140, 220))
        # Metal shutter
        d.rectangle([fx + 8, fy, fx + 24, fy + 8], fill=(40, 100, 80, 255))
        # White paper label with "CORE.DUMP" / "0xDEAD" text scratch
        d.rectangle([fx + 4, fy + 11, fx + 28, fy + 18], fill=(0, 60, 45, 240))
        d.line([(fx + 6, fy + 14), (fx + 26, fy + 14)], fill=(0, 255, 180, 220), width=1)

    # Wrap-around edge consistency
    for y in range(h):
        c0 = im.getpixel((0, y))
        im.putpixel((w - 1, y), c0)

    im.save(os.path.join(art_dir, "bg_w1_layer1.png"))
    write_sprite_meta(os.path.join(art_dir, "bg_w1_layer1.png.meta"), "w1_layer1_localhost_fullrect_002")
    print("Generated bg_w1_layer1.png")

# -----------------------------------------------------------------------------
# 3. World 1 Layer 2 (Near Circuit Layer / Severed Pipes, Glowing Sparks, Shreds)
# -----------------------------------------------------------------------------
def make_layer2():
    w, h = 384, 192
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    random.seed(98765)

    # Overhead severed conduits and hanging cables from ceiling
    for x in range(12, w, 64):
        drop_h = random.randint(25, 55)
        # Conduit pipe
        d.rectangle([x, 0, x + 8, drop_h], fill=(16, 45, 35, 230), outline=(0, 200, 140, 240))
        # Severed jagged edge at bottom
        d.polygon([(x, drop_h), (x + 4, drop_h + 5), (x + 8, drop_h)], fill=(0, 255, 180, 255))
        # Electric spark drips falling from severed tips
        for s in range(3):
            sy = drop_h + 8 + s * 14
            if sy < h - 40:
                spark_col = (0, 255, 255, 220) if s % 2 == 0 else (0, 255, 120, 240)
                d.rectangle([x + 3, sy, x + 5, sy + 3], fill=spark_col)

    # Ambient background circuit traces (soft diagonal conduits, no deceptive horizontal platform bars)
    for bx in range(0, w, 48):
        # Diagonal bus trace with soft alpha (does not mimic horizontal platforms)
        d.line([(bx, h), (bx + 24, h - 36)], fill=(0, 180, 100, 70), width=1)
        d.line([(bx + 24, h - 36), (bx + 40, h - 36)], fill=(0, 200, 120, 75), width=1)
        d.rectangle([bx + 39, h - 38, bx + 42, h - 35], fill=(0, 255, 180, 110))

    # Shredded packet envelopes floating in the air: "TCP [DROP]"
    for env_i, (ex, ey) in enumerate([(80, 90), (220, 105), (320, 80)]):
        # Tilted envelope
        d.polygon([(ex, ey), (ex + 22, ey - 4), (ex + 26, ey + 12), (ex + 4, ey + 16)], 
                  fill=(15, 50, 40, 235), outline=(255, 80, 90, 240))
        # Envelope flap
        d.line([(ex, ey), (ex + 13, ey + 6), (ex + 22, ey - 4)], fill=(255, 100, 110, 220), width=1)
        # Red "[X] DROP" stamp
        d.line([(ex + 6, ey + 4), (ex + 18, ey + 10)], fill=(255, 40, 60, 255), width=2)
        d.line([(ex + 18, ey + 4), (ex + 6, ey + 10)], fill=(255, 40, 60, 255), width=2)

    # Wrap-around edge consistency
    for y in range(h):
        c0 = im.getpixel((0, y))
        im.putpixel((w - 1, y), c0)

    im.save(os.path.join(art_dir, "bg_w1_layer2.png"))
    write_sprite_meta(os.path.join(art_dir, "bg_w1_layer2.png.meta"), "w1_layer2_localhost_fullrect_003")
    print("Generated bg_w1_layer2.png")

# -----------------------------------------------------------------------------
# 4. Upgraded Ambient Cyber Particle Sprites (16x16 / 32x8)
# -----------------------------------------------------------------------------
def make_particles():
    # 1. particle_binary_0 (16x16)
    im0 = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d0 = ImageDraw.Draw(im0)
    # Bright phosphor outer glow
    d0.rectangle([3, 2, 12, 13], outline=(0, 160, 80, 110))
    d0.rectangle([4, 3, 11, 12], outline=(0, 255, 120, 220))
    # Core white-green
    d0.rectangle([5, 4, 10, 11], outline=(180, 255, 210, 255))
    im0.save(os.path.join(art_dir, "particle_binary_0.png"))
    write_sprite_meta(os.path.join(art_dir, "particle_binary_0.png.meta"), "part_bin0_001", ppu=16)

    # 2. particle_binary_1 (16x16)
    im1 = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d1 = ImageDraw.Draw(im1)
    # Outer glow
    d1.rectangle([6, 2, 9, 13], fill=(0, 180, 90, 120))
    # Core digit '1'
    d1.line([(7, 4), (7, 12)], fill=(210, 255, 230, 255), width=2)
    d1.line([(5, 5), (7, 3)], fill=(0, 255, 130, 240), width=1)
    d1.line([(5, 12), (10, 12)], fill=(0, 255, 130, 240), width=1)
    im1.save(os.path.join(art_dir, "particle_binary_1.png"))
    write_sprite_meta(os.path.join(art_dir, "particle_binary_1.png.meta"), "part_bin1_002", ppu=16)

    # 3. particle_cyber_spark (16x16 diamond 4-point star)
    im_sp = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d_sp = ImageDraw.Draw(im_sp)
    cx, cy = 8, 8
    # Cyan outer rays
    d_sp.line([(cx, 1), (cx, 15)], fill=(0, 220, 255, 180), width=1)
    d_sp.line([(1, cy), (15, cy)], fill=(0, 220, 255, 180), width=1)
    # Diagonals
    d_sp.line([(cx - 3, cy - 3), (cx + 3, cy + 3)], fill=(0, 255, 180, 140), width=1)
    d_sp.line([(cx - 3, cy + 3), (cx + 3, cy - 3)], fill=(0, 255, 180, 140), width=1)
    # Core diamond
    d_sp.polygon([(cx, cy - 3), (cx + 3, cy), (cx, cy + 3), (cx - 3, cy)], fill=(255, 255, 255, 255))
    im_sp.save(os.path.join(art_dir, "particle_cyber_spark.png"))
    write_sprite_meta(os.path.join(art_dir, "particle_cyber_spark.png.meta"), "part_spark_003", ppu=16)

    # 4. particle_del_bit (16x16 trash 'X' bit)
    im_del = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d_del = ImageDraw.Draw(im_del)
    # Amber-red 'X' with dashed box
    d_del.rectangle([2, 2, 13, 13], outline=(255, 120, 30, 130))
    d_del.line([(4, 4), (11, 11)], fill=(255, 220, 100, 255), width=2)
    d_del.line([(11, 4), (4, 11)], fill=(255, 220, 100, 255), width=2)
    im_del.save(os.path.join(art_dir, "particle_del_bit.png"))
    write_sprite_meta(os.path.join(art_dir, "particle_del_bit.png.meta"), "part_del_004", ppu=16)

    # 5. particle_data_glitch (32x8 scanline fragment)
    im_gl = Image.new("RGBA", (32, 8), (0, 0, 0, 0))
    d_gl = ImageDraw.Draw(im_gl)
    # Chromatic aberration bars
    d_gl.rectangle([0, 1, 28, 4], fill=(0, 240, 255, 180)) # Cyan
    d_gl.rectangle([4, 3, 31, 6], fill=(255, 20, 100, 180)) # Magenta
    d_gl.rectangle([6, 2, 26, 5], fill=(255, 255, 255, 230)) # White overlap core
    im_gl.save(os.path.join(art_dir, "particle_data_glitch.png"))
    write_sprite_meta(os.path.join(art_dir, "particle_data_glitch.png.meta"), "part_glitch_005", ppu=16)

    # 6. particle_loopback_ring (16x16 ring)
    im_ring = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d_ring = ImageDraw.Draw(im_ring)
    d_ring.ellipse([2, 2, 13, 13], outline=(0, 255, 180, 220), width=1)
    d_ring.ellipse([4, 4, 11, 11], outline=(0, 200, 255, 160), width=1)
    d_ring.rectangle([7, 7, 8, 8], fill=(255, 255, 255, 255)) # center ping dot
    im_ring.save(os.path.join(art_dir, "particle_loopback_ring.png"))
    write_sprite_meta(os.path.join(art_dir, "particle_loopback_ring.png.meta"), "part_ring_006", ppu=16)
    print("Generated all 6 cyber particle sprites.")

if __name__ == "__main__":
    make_layer0()
    make_layer1()
    make_layer2()
    make_particles()
    print("SUCCESS: World 1 Localhost/RecycleBin textures & particles created.")
