import argparse
import concurrent.futures
import json
import os
import shutil
import sys
import time
import zipfile

import UnityPy
from UnityPy.enums import BuildTarget

# The embedded Python's python312._pth file switches off the rule that puts the script's own folder on sys.path, so the helper module that sits
# next to this script is not found unless its folder is added by hand. (Running with a normal Python does not need this, which is how it was missed.)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import hdr_texture_fix

KEY_BYTES = bytes.fromhex("5f6c4e3f3a3f233f3f3f3f663f1a3f3f")

MEDIA_EXTS = (".acf", ".acb", ".awb", ".usm", ".mp4")

_zf = None


def init_worker(apk_path):
    global _zf
    UnityPy.set_assetbundle_decrypt_key(KEY_BYTES)
    _zf = zipfile.ZipFile(apk_path, "r")


def load_source_manifest(path):
    try:
        with open(path, "r", encoding="utf-8") as fp:
            manifest = json.load(fp)
    except FileNotFoundError:
        return {}
    if not isinstance(manifest, dict) or manifest.get("version") != 1 or not isinstance(manifest.get("sources"), dict):
        raise ValueError(f"Invalid assetbundle source manifest: {path}")
    return manifest["sources"]


def source_signature(src_kind, src_path, apk_stat=None, apk_info=None):
    if src_kind == "APK":
        return {
            "kind": src_kind,
            "apk_size": apk_stat.st_size,
            "apk_mtime_ns": apk_stat.st_mtime_ns,
            "entry_crc": apk_info.CRC,
            "entry_size": apk_info.file_size,
            "hdr_fix": hdr_texture_fix.HDR_FIX_VERSION,
        }

    src_stat = os.stat(src_path)
    return {
        "kind": src_kind,
        "path": os.path.normcase(os.path.abspath(src_path)),
        "size": src_stat.st_size,
        "mtime_ns": src_stat.st_mtime_ns,
        "hdr_fix": hdr_texture_fix.HDR_FIX_VERSION,
    }


def save_source_manifest(path, sources):
    tmp_path = path + ".tmp"
    with open(tmp_path, "w", encoding="utf-8") as fp:
        json.dump({"version": 1, "sources": sources}, fp, sort_keys=True)
    os.replace(tmp_path, path)


# The PC form of one Android bundle: retargeted to Windows 64-bit, the HDR textures the PC player cannot read converted, and saved again with LZ4.
# `raw` is the bundle's bytes and `bname` its name (only used in the log lines). The caller has set UnityPy's decrypt key (see init_worker).
# The result depends on nothing but `raw`, so the CE update builder calls this same function to make the PC files an update step carries.
def pc_form(raw, bname=""):
    env = UnityPy.load(raw)
    env.file.version_engine = "2021.3.29f1"
    for f in env.file.files.values():
        if hasattr(f, "header"):
            f.set_version("2021.3.29f1")
            f._m_target_platform = int(BuildTarget.StandaloneWindows64)
            f.target_platform = BuildTarget.StandaloneWindows64
            f.mark_changed()

    # The PC player cannot read ASTC HDR textures (the sky and the reflection probes came out as a garbled mosaic), so store them as half-float.
    converted, unconverted = hdr_texture_fix.convert_hdr_textures(env)
    if converted:
        print(f"HDR textures converted in {bname}: {', '.join(converted)}", flush=True)
    for tex_name, reason in unconverted:
        print(f"WARNING: HDR texture {tex_name} in {bname} left as ASTC HDR: {reason}", flush=True)
    return env.file.save(packer="lz4")


def process_one(item):
    bname, src_kind, src_path, out_dir, signature, cached_signature = item
    out_p = os.path.join(out_dir, bname)
    try:
        if os.path.exists(out_p) and os.path.getsize(out_p) > 0:
            if cached_signature == signature:
                return True, bname, "skipped"

        if src_kind == "CDN":
            with open(src_path, "rb") as fp:
                raw = fp.read()
        else:
            raw = _zf.open(src_path).read()

        out_bytes = pc_form(raw, bname)
        tmp_p = out_p + ".tmp"
        with open(tmp_p, "wb") as fp:
            fp.write(out_bytes)
        os.replace(tmp_p, out_p)
        return True, bname, src_kind
    except Exception as ex:
        return False, bname, f"{src_kind}: {ex}"


def stage_media(cdn_root, apk_path, out_dir):
    staged = 0
    if cdn_root and os.path.isdir(cdn_root):
        for root, dirs, files in os.walk(cdn_root):
            dirs[:] = [d for d in dirs if d.lower() not in ("apk", "win64_assetbundles", "game", "blackbeaconpublic")]
            for fn in files:
                if fn.lower().endswith(MEDIA_EXTS):
                    dst = os.path.join(out_dir, fn)
                    if not os.path.exists(dst):
                        src = os.path.join(root, fn)
                        try:
                            os.link(src, dst)
                        except OSError:
                            shutil.copy2(src, dst)
                        staged += 1
    with zipfile.ZipFile(apk_path, "r") as zf:
        for n in zf.namelist():
            if n.lower().endswith(MEDIA_EXTS):
                fn = os.path.basename(n)
                dst = os.path.join(out_dir, fn)
                if not os.path.exists(dst):
                    with zf.open(n) as src_fp, open(dst, "wb") as dst_fp:
                        shutil.copyfileobj(src_fp, dst_fp)
                    staged += 1
    print(f"Staged {staged} media files (.acf/.acb/.awb/.usm/.mp4) into {out_dir}")


def main():
    ap = argparse.ArgumentParser(description="Decrypt and repack Black Beacon AssetBundles for Win64.")
    ap.add_argument("--apk", required=True, help="Path to patched BlackBeacon_Global.apk")
    ap.add_argument("--cdn", default="", help="Path to patched CDN / game data folder")
    ap.add_argument("--out", required=True, help="Output directory for repacked Win64 AssetBundles")
    ap.add_argument("--workers", type=int, default=min(10, os.cpu_count() or 4))
    args = ap.parse_args()

    t0 = time.time()
    os.makedirs(args.out, exist_ok=True)

    cdn_map = {}
    if args.cdn and os.path.isdir(args.cdn):
        for root, dirs, files in os.walk(args.cdn):
            dirs[:] = [d for d in dirs if d.lower() not in ("apk", "win64_assetbundles", "game", "blackbeaconpublic")]
            for fn in files:
                if fn.endswith(".ab"):
                    cdn_map[fn] = os.path.join(root, fn)

    with zipfile.ZipFile(args.apk, "r") as zf:
        apk_infos = {
            info.filename: info
            for info in zf.infolist()
            if info.filename.startswith("assets/assetbundles/") and info.filename.endswith(".ab")
        }
        apk_entries = list(apk_infos)

    manifest_path = os.path.join(args.out, ".bulk_repack_manifest.json")
    cached_sources = load_source_manifest(manifest_path)
    apk_stat = os.stat(args.apk)
    tasks = {}
    for n in apk_entries:
        bname = os.path.basename(n)
        tasks[bname] = (bname, "APK", n, args.out)

    cdn_overrides = 0
    for bname, path in cdn_map.items():
        if bname in tasks:
            cdn_overrides += 1
        tasks[bname] = (bname, "CDN", path, args.out)

    work = []
    current_sources = {}
    for bname in sorted(tasks):
        task = tasks[bname]
        apk_info = apk_infos.get(task[2]) if task[1] == "APK" else None
        signature = source_signature(task[1], task[2], apk_stat, apk_info)
        current_sources[bname] = signature
        work.append((*task, signature, cached_sources.get(bname)))
    print(f"APK bundles: {len(apk_entries)}, CDN bundles: {len(cdn_map)}, CDN overrides: {cdn_overrides}, Total unique: {len(work)}")

    ok = 0
    skipped = 0
    failed = []
    done = 0

    with concurrent.futures.ProcessPoolExecutor(max_workers=args.workers, initializer=init_worker, initargs=(args.apk,)) as ex:
        for success, bname, info in ex.map(process_one, work, chunksize=32):
            done += 1
            if success:
                ok += 1
                if info == "skipped":
                    skipped += 1
            else:
                failed.append((bname, info))
            if done % 1000 == 0 or done == len(work):
                elapsed = time.time() - t0
                print(f"[{done}/{len(work)}] ok={ok} (skipped={skipped}), failed={len(failed)}, elapsed={elapsed:.1f}s", flush=True)

    stage_media(args.cdn, args.apk, args.out)

    if not failed:
        save_source_manifest(manifest_path, current_sources)

    total_bytes = sum(os.path.getsize(os.path.join(args.out, f)) for f in os.listdir(args.out) if os.path.isfile(os.path.join(args.out, f)))
    elapsed = time.time() - t0
    print(f"\n=== SUMMARY ===")
    print(f"Total succeeded: {ok}/{len(work)} (skipped={skipped}), failed: {len(failed)}")
    print(f"Elapsed: {elapsed:.1f}s, Output size: {total_bytes / (1024**3):.2f} GB")
    if failed:
        print("First 10 failures:")
        for b, err in failed[:10]:
            print(f"  {b}: {err}")
        raise SystemExit(1)


if __name__ == "__main__":
    main()
