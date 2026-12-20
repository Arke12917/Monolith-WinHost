# Binary patches in `runtime/`

Two prebuilt files in `runtime/` are patched copies of the originals, made without rebuilding xLua or the Unity player.
**Rebuilding xLua or the Unity player, or replacing these two files with fresh ones, removes the fixes.**
Re-apply them with the tools in this folder. The original and patched md5 values below let you check which version you have.

| file | original md5 | patched md5 | tool |
|---|---|---|---|
| `runtime/BBWinHost_Data/Plugins/x86_64/xlua.dll` | `1138bd28e7de0cdc1f7ac42227be64c2` | `09a841e704ccba7b3cb8e9b71dba23ff` | `xlua/patch_xlua.py` |
| `runtime/BBWinHost_Data/Managed/Unity.TextMeshPro.dll` | `8a96f6970d9bb4694b6bc93916937efb` | `9062065d9eab84c3a8091eaa0514d237` | `textmeshpro/PatchTmpSettings.cs` |

The originals are the files at the parent of the commits that changed them (`c886cbb^` and `c47f158^`).

## xlua.dll

`python patches/xlua/patch_xlua.py <original xlua.dll> <patched xlua.dll>` (needs `pefile`). It reproduces the patched file byte for byte.
It checks the bytes it replaces, so it refuses any file that is not the expected original.

1. **sproto negative doubles.** `todword()` (RVA `0x51F6C`) ended in `cdqe` (`48 98 C3`), which sign-extends the low word of an 8-byte value before the high word is ORed in.
   Negative doubles decoded as NaN: hub frames with negative crop offsets rendered smeared, and the decoration screen showed `Position (nan,0)`.
   The patch replaces `48 98` with a two-byte nop (`66 90`).
2. **seri endianness.** `seri` pack and unpack wrote and read numbers in the machine's own (little-endian) order.
   The server (`core/seri.py` in Cerulean Eternity) and the Android and iOS clients use big-endian.
   On PC that showed hero ids instead of names in the training-room HUD, garbled `c2gs_call_scene` arguments (the reset-dummy and refill interactables did nothing)
   and saved netdisk blocks with reversed numbers.
   The patch writes two small functions into the unused end of `.text` (RVA `0xADB50`, 0xB0 bytes available): one byte-swaps a 2, 4 or 8 byte value and calls the original write function,
   the other is a byte-swapping copy. It then points the original call sites at them:
   - pack (call to the write function at RVA `0x6A610`): `0x6AA38` qword, `0x6AA83` dword, `0x6AB22` word, `0x6AB62` dword, `0x6ABB9` double, `0x6ACBC` and `0x6AD1B` long-string lengths (16 and 32 bit);
   - unpack (call to `memcpy` at RVA `0xAC470`): `0x6B57F` word, `0x6B5D0` dword, `0x6B61E` qword, `0x6B6A0` double, `0x6BAD9` and `0x6BB57` long-string lengths (16 and 32 bit).

   `.text`'s `VirtualSize` is raised to its raw size, so the loader maps the new code.
   The whole patch changes 150 bytes in 16 places: the section header, the sproto instruction, the 13 call sites and the cave.

If you rebuild xLua from source instead, make the same two changes in its sources: no sign extension of the low word in sproto's 8-byte path, and big-endian numbers in `seri`.

## Unity.TextMeshPro.dll

`dotnet run -c Release` in `patches/textmeshpro` (arguments: the original dll, the patched dll, the folder with the game's `Managed` assemblies). It uses Mono.Cecil from NuGet. Running it on a patched file prints `already patched`.

The `TMP Settings` asset in this build has null links (default font and sprite asset, style sheet, both line-break text assets).
`TMP_Settings.LoadLinebreakingRules` threw inside `GetCharacters(null)` and left a rules table whose dictionaries were null.
Every text with CJK or full-width characters then failed in `GenerateTextMesh` and stayed blank (notice window bodies), and `UpdateSDFScale` threw on every frame.
The patch inserts `if (file == null) return new Dictionary<int, char>();` at the start of `TMP_Settings.GetCharacters(TextAsset)`.

Cecil writes the assembly itself, so a rebuilt output can differ from the shipped file in bytes (the shipped one was written by another Cecil build).
The method's IL is identical: compare the IL of `TMPro.TMP_Settings.GetCharacters` in both files (for example with `ilspycmd -il -t TMPro.TMP_Settings <dll>`).
