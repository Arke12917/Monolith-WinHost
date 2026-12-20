# Patches the prebuilt xlua.dll (runtime/BBWinHost_Data/Plugins/x86_64/xlua.dll) in place: two fixes, no source rebuild.
# Usage: python patch_xlua.py <original xlua.dll> <patched xlua.dll>. It needs pefile (pip install pefile).
# The original has md5 1138bd28e7de0cdc1f7ac42227be64c2 and the result 09a841e704ccba7b3cb8e9b71dba23ff.
# 1. sproto: todword() ended in a sign extension (cdqe), so the low word of an 8-byte value was sign-extended before the high word was ORed in.
#    Negative doubles therefore decoded as NaN. The cdqe is replaced by a two-byte nop, which keeps the zero-extended low word.
# 2. seri (pack and unpack): numbers were written and read in the machine's own order (little-endian).
#    The server (core/seri.py) and the Android and iOS clients use big-endian, so PC numbers were wrong on the wire and in saved netdisk blocks.
#    Two small functions in the free tail of .text byte-swap 2, 4 and 8 byte values, and the original call sites are pointed at them.
# Every change checks the bytes it replaces first, so the script refuses a file that is not the expected original (an already patched file included).
import struct
import sys

import pefile

# The sproto todword() instruction that sign-extends eax into rax (cdqe, ret) and its replacement (a two-byte nop, ret).
SPROTO_RVA = 0x51F6C
SPROTO_OLD = bytes([0x48, 0x98, 0xC3])
SPROTO_NEW = bytes([0x66, 0x90, 0xC3])
# Where the two new functions go: the unused end of .text's raw data (its VirtualSize 0xACB50 is smaller than its SizeOfRawData 0xACC00).
CAVE_RVA = 0xADB50
# Bytes the cave may use before the section's raw data ends.
CAVE_SIZE = 0xB0
# The function the original pack code called to write a number's bytes, and the one the original unpack code called to copy them out.
# The patch redirects each call to a byte-swapping version of the same function.
WRITE_BYTES_RVA = 0x6A610
MEMCPY_RVA = 0xAC470
# The call instructions in seri's pack (write) code that append a number or a length, with what each one writes.
WRITE_SITES = ((0x6AA38, "write qword"), (0x6AA83, "write dword"), (0x6AB22, "write word"), (0x6AB62, "write dword"),
               (0x6ABB9, "write double"), (0x6ACBC, "write long-string len16"), (0x6AD1B, "write long-string len32"))
# The call instructions in seri's unpack (read) code that copy a number or a length out of the input, with what each one reads.
READ_SITES = ((0x6B57F, "read word"), (0x6BAD9, "read long-string len16"), (0x6BB57, "read long-string len32"),
              (0x6B5D0, "read dword"), (0x6B61E, "read qword"), (0x6B6A0, "read double"))
# The size of a number is passed in r8d: 8, 4 or (otherwise) 2 bytes.
SIZE_QWORD, SIZE_DWORD = 8, 4


# The raw file offset of `rva`, found through the section table of `pe`.
def file_offset(pe, rva):
    for s in pe.sections:
        if s.VirtualAddress <= rva < s.VirtualAddress + max(s.Misc_VirtualSize, s.SizeOfRawData):
            return s.PointerToRawData + rva - s.VirtualAddress
    raise ValueError("RVA %#x is in no section" % rva)


# Replaces `old` with `new` at `rva` in `data`, after checking that the bytes there are `old`.
# `what` names the change in the log. Bytes that are already `new` are left alone.
def put(pe, data, rva, old, new, what):
    o = file_offset(pe, rva)
    current = bytes(data[o:o + len(old)])
    if current == new:
        print("already:", what)
        return
    assert current == old, "%s: unexpected bytes %s" % (what, current.hex())
    data[o:o + len(new)] = new
    print("patched:", what)


# The signed 32-bit displacement of a call or jump that ends at `end` and goes to `target`.
def rel32(end, target):
    return struct.pack("<i", target - end)


# The machine code of the swapping writer: like the original write helper, but it byte-swaps the 2, 4 or 8 byte value first.
# The value is swapped into a stack copy and the original helper is called with the copy. `call_rva` is where it will be placed.
def build_swapped_write(call_rva):
    code = bytearray([0x48, 0x83, 0xEC, 0x38,                    # sub rsp, 0x38 (room for the copy and the shadow space)
                      0x41, 0x83, 0xF8, SIZE_QWORD, 0x74, 0x00,  # cmp r8d, 8 ; je qword (displacement filled in below)
                      0x41, 0x83, 0xF8, SIZE_DWORD, 0x74, 0x00]) # cmp r8d, 4 ; je dword (filled in below)
    jump_qword, jump_dword = 9, 15
    code += bytes([0x0F, 0xB7, 0x02, 0x66, 0xC1, 0xC0, 0x08, 0x66, 0x89, 0x44, 0x24, 0x20, 0xEB, 0x00])   # word: load, rol ax 8, store, jmp go
    jump_go_word = len(code) - 1
    dword_at = len(code)
    code += bytes([0x8B, 0x02, 0x0F, 0xC8, 0x89, 0x44, 0x24, 0x20, 0xEB, 0x00])                           # dword: load, bswap, store, jmp go
    jump_go_dword = len(code) - 1
    qword_at = len(code)
    code += bytes([0x48, 0x8B, 0x02, 0x48, 0x0F, 0xC8, 0x48, 0x89, 0x44, 0x24, 0x20])                     # qword: load, bswap, store
    go_at = len(code)
    code += bytes([0x48, 0x8D, 0x54, 0x24, 0x20, 0xE8, 0, 0, 0, 0])                                       # rdx = the copy ; call the original write helper
    call_end = len(code)
    code += bytes([0x48, 0x83, 0xC4, 0x38, 0xC3])                                                          # add rsp, 0x38 ; ret
    code[jump_qword], code[jump_dword] = qword_at - (jump_qword + 1), dword_at - (jump_dword + 1)
    code[jump_go_word], code[jump_go_dword] = go_at - (jump_go_word + 1), go_at - (jump_go_dword + 1)
    code[call_end - 4:call_end] = rel32(call_rva + call_end, WRITE_BYTES_RVA)
    return code


# The machine code of the swapping copy: like memcpy(dest = rcx, src = rdx, size = r8d), but the 2, 4 or 8 bytes are byte-swapped on the way.
def build_swapped_copy():
    code = bytearray([0x41, 0x83, 0xF8, SIZE_QWORD, 0x74, 0x00, 0x41, 0x83, 0xF8, SIZE_DWORD, 0x74, 0x00,
                      0x0F, 0xB7, 0x02, 0x66, 0xC1, 0xC0, 0x08, 0x66, 0x89, 0x01, 0xC3])                 # word: load, rol ax 8, store, ret
    dword_at = len(code)
    code += bytes([0x8B, 0x02, 0x0F, 0xC8, 0x89, 0x01, 0xC3])                                             # dword: load, bswap, store, ret
    qword_at = len(code)
    code += bytes([0x48, 0x8B, 0x02, 0x48, 0x0F, 0xC8, 0x48, 0x89, 0x01, 0xC3])                           # qword: load, bswap, store, ret
    code[5], code[11] = qword_at - 6, dword_at - 12
    return code


# Writes both new functions into the cave and returns the RVA of the swapping copy (the writer is at CAVE_RVA).
def install_cave(pe, data):
    start = file_offset(pe, CAVE_RVA)
    assert data[start:start + CAVE_SIZE] == bytes(CAVE_SIZE), "the cave is not empty"
    writer = build_swapped_write(CAVE_RVA)
    copier = build_swapped_copy()
    assert len(writer) + len(copier) <= CAVE_SIZE
    data[start:start + len(writer)] = writer
    data[start + len(writer):start + len(writer) + len(copier)] = copier
    print("cave: writer %#x, copier %#x, %d bytes" % (CAVE_RVA, CAVE_RVA + len(writer), len(writer) + len(copier)))
    return CAVE_RVA + len(writer)


# Points the call at `site` from `old_target` to `new_target` (an E8 call with a 32-bit displacement).
def redirect(pe, data, site, old_target, new_target, what):
    put(pe, data, site, b"\xE8" + rel32(site + 5, old_target), b"\xE8" + rel32(site + 5, new_target), what)


# Makes .text's VirtualSize equal its raw size, so that the loader maps the cave (its first bytes are past the old VirtualSize).
def cover_cave(pe, data):
    text = [s for s in pe.sections if s.Name.startswith(b".text")][0]
    header = text.get_file_offset() + 8
    data[header:header + 4] = struct.pack("<I", text.SizeOfRawData)


# Reads `src_path`, applies both fixes and writes the result to `dst_path`.
def main(src_path, dst_path):
    pe = pefile.PE(src_path)
    with open(src_path, "rb") as fh:
        data = bytearray(fh.read())
    put(pe, data, SPROTO_RVA, SPROTO_OLD, SPROTO_NEW, "sproto todword sign extension")
    copier_rva = install_cave(pe, data)
    for site, what in WRITE_SITES:
        redirect(pe, data, site, WRITE_BYTES_RVA, CAVE_RVA, "seri " + what)
    for site, what in READ_SITES:
        redirect(pe, data, site, MEMCPY_RVA, copier_rva, "seri " + what)
    cover_cave(pe, data)
    with open(dst_path, "wb") as fh:
        fh.write(data)
    print("wrote", dst_path)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
