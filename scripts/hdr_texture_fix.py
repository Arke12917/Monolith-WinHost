"""Convert ASTC HDR textures and cubemaps in a loaded asset bundle to uncompressed half-float RGBA.

Why: the Windows PC player has no ASTC HDR support, so Unity decodes these textures on the CPU, and that decode comes out as a blocky garbled
mosaic (the Sc03 sky and the reflection probes that light the scenes). The same data decoded with astcenc is clean, and phones decode ASTC HDR
in hardware. Re-storing the pixels as RGBAHalf, a format every GPU reads, avoids the decode. bulk_repack_win64.py calls this for every bundle it
repacks, so a fresh install gets the fix without any manual step.

Needs UnityPy and astc-encoder-py, which UnityPy already depends on, so the embedded Python has both.
"""
from UnityPy.helpers.ResourceReader import get_resource_data
from astc_encoder import ASTCConfig, ASTCContext, ASTCImage, ASTCProfile, ASTCSwizzle, ASTCType

# Version of this conversion. bulk_repack_win64.py stores it in each bundle's cached signature, so raising it makes an already repacked
# install reprocess its bundles the next time the installer runs.
HDR_FIX_VERSION = 1

# Unity TextureFormat id for uncompressed half-float RGBA (4 x 16 bit). Recalled from the Unity enum, not read from a source file here.
FORMAT_RGBA_HALF = 17

# Unity TextureFormat ids of the ASTC HDR formats mapped to their block edge in texels (ASTC_HDR_4x4 .. ASTC_HDR_12x12).
# Recalled from the Unity enum; ASTC_HDR_6x6 = 68 and ASTC_HDR_8x8 = 69 were confirmed against the Sc03 and Color_05 cubemaps.
ASTC_HDR_BLOCK_EDGE = {66: 4, 67: 5, 68: 6, 69: 8, 70: 10, 71: 12}

# Bytes in one compressed ASTC block (fixed by the ASTC format, independent of block size).
ASTC_BLOCK_BYTES = 16

# Bytes in one RGBAHalf texel: four 16-bit channels.
HALF_TEXEL_BYTES = 8

# Object types that carry a texture image in the same layout (per image, all mip levels back to back).
TEXTURE_TYPES = ("Texture2D", "Cubemap")


def astc_mip_bytes(width, height, edge):
    """Size in bytes of one ASTC mip level; ASTC pads partial blocks, so the block counts round up."""
    return -(-width // edge) * -(-height // edge) * ASTC_BLOCK_BYTES


def mip_sizes(width, height, mip_count):
    """Width and height of every mip level, halving each step and never going below 1 texel."""
    return [(max(width >> m, 1), max(height >> m, 1)) for m in range(mip_count)]


def decode_level(blocks, width, height, edge):
    """Decode one ASTC HDR mip level to the bytes of a float16 RGBA image (height rows of width texels) with astcenc's HDR profile."""
    context = ASTCContext(ASTCConfig(ASTCProfile.HDR, edge, edge))
    image = ASTCImage(ASTCType.F16, width, height, 1)
    context.decompress(blocks, image, ASTCSwizzle.from_str("RGBA"))
    return bytes(image.data)


def read_source_pixels(tree, obj):
    """The texture's compressed bytes: the inline field, or the external .resS stream range named by m_StreamData."""
    stream = tree["m_StreamData"]
    if not stream["size"]:
        return bytes(tree["image data"])
    return bytes(get_resource_data(stream["path"], obj.assets_file, stream["offset"], stream["size"]))


def convert_texture(tree, obj):
    """Rewrite a texture's serialized fields in place from ASTC HDR to RGBAHalf, decoding every image and mip level.

    The converted pixels always go inline (m_StreamData emptied), so the old external stream range is simply no longer referenced.
    """
    edge = ASTC_HDR_BLOCK_EDGE[tree["m_TextureFormat"]]
    levels = mip_sizes(tree["m_Width"], tree["m_Height"], tree["m_MipCount"])
    source = read_source_pixels(tree, obj)
    source_image_size = sum(astc_mip_bytes(w, h, edge) for w, h in levels)
    if tree["m_CompleteImageSize"] != source_image_size or len(source) != source_image_size * tree["m_ImageCount"]:
        raise ValueError("image data layout is not what the format and mip count imply")
    converted = []
    for image_index in range(tree["m_ImageCount"]):
        offset = image_index * source_image_size
        for w, h in levels:
            size = astc_mip_bytes(w, h, edge)
            converted.append(decode_level(source[offset:offset + size], w, h, edge))
            offset += size
    tree["image data"] = b"".join(converted)
    tree["m_StreamData"] = {"offset": 0, "size": 0, "path": ""}
    tree["m_TextureFormat"] = FORMAT_RGBA_HALF
    tree["m_CompleteImageSize"] = sum(w * h for w, h in levels) * HALF_TEXEL_BYTES


def convert_hdr_textures(env):
    """Convert every ASTC HDR texture in a UnityPy environment; returns (converted names, [(name, error)] for textures left unchanged).

    A texture that fails is left as it was, not treated as a failed bundle: the game still starts, only that texture keeps the old look.
    """
    converted = []
    failed = []
    for obj in env.objects:
        if obj.type.name not in TEXTURE_TYPES:
            continue
        tree = obj.read_typetree()
        if tree["m_TextureFormat"] not in ASTC_HDR_BLOCK_EDGE:
            continue
        try:
            convert_texture(tree, obj)
            obj.save_typetree(tree)
            converted.append(tree["m_Name"])
        except Exception as ex:
            failed.append((tree["m_Name"], str(ex)))
    return converted, failed
