"""Generate seamless rimless subsurface ground and SafePad tiles for Worlds 1-5."""
from pathlib import Path
import re
import uuid
from PIL import Image

ROOT = Path(__file__).resolve().parent
RES_DIR = ROOT / "Assets" / "Resources" / "GeneratedArt"
PREFAB_DIR = ROOT / "Assets" / "_Prefabs" / "_GeneratedArt"

GROUND_NAMES = [f"ground_w{w}" for w in range(1, 6)]
# Map 16 output rows from src rows 2..15 so every 2x2 solder pad / LED stays intact
# and row 0 (src[2] dark seam) joins seamlessly onto row 15 (src[15] dark seam).
GROUND_SUB_ROWS = [2, 3, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 14, 15]

# SafePad is 32x32 with bright cyan top rim in rows 0..1 and identical 16-row riveted bay in 16..31.
SAFEPAD_SUB_ROWS = list(range(16, 32)) + list(range(16, 32))


def write_sprite_meta(meta_path: Path, sprite_name: str, ppu: int = 16) -> None:
    """Write a TextureImporter Sprite .meta file with Point filter, Repeat wrap, and preserved GUID."""
    guid = uuid.uuid4().hex
    if meta_path.exists():
        match = re.search(r"^guid:\s*([0-9a-fA-F]{32})", meta_path.read_text(encoding="utf-8"), re.MULTILINE)
        if match:
            guid = match.group(1).lower()

    meta_text = f"""fileFormatVersion: 2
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
  isReadable: 1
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
    wrapW: 0
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: {ppu}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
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
  - serializedVersion: 4
    buildTarget: Standalone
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
    customData:
    physicsShape: []
    bones: []
    spriteID: {uuid.uuid4().hex}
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
    meta_path.write_text(meta_text, encoding="utf-8", newline="\n")


def build_remapped_tile(src_path: Path, row_indices: list[int], out_name: str) -> None:
    """Create a rimless seamless tile by sampling specified source rows and sync to both art directories."""
    src = Image.open(src_path).convert("RGBA")
    w = src.width
    h = len(row_indices)
    out = Image.new("RGBA", (w, h))
    for dst_y, src_y in enumerate(row_indices):
        strip = src.crop((0, src_y, w, src_y + 1))
        out.paste(strip, (0, dst_y))

    for target_dir in (RES_DIR, PREFAB_DIR):
        target_dir.mkdir(parents=True, exist_ok=True)
        out_png = target_dir / f"{out_name}.png"
        out.save(out_png, format="PNG")
        write_sprite_meta(target_dir / f"{out_name}.png.meta", out_name, ppu=16)
        print(f"Wrote {out_png} ({w}x{h})")


def main() -> None:
    for base in GROUND_NAMES:
        build_remapped_tile(RES_DIR / f"{base}.png", GROUND_SUB_ROWS, f"{base}_sub")
    build_remapped_tile(RES_DIR / "safepad.png", SAFEPAD_SUB_ROWS, "safepad_sub")


if __name__ == "__main__":
    main()
