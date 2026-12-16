import argparse
import concurrent.futures
import os
import shutil
import time
import zipfile

import UnityPy
from UnityPy.enums import BuildTarget

KEY_BYTES = bytes.fromhex("5f6c4e3f3a3f233f3f3f3f663f1a3f3f")

PATCHED_APK_KEEP = {
    "6712a05740da999dbb9427c4fbb05d64.ab",  # gameconfigs.prefab
    "71b12531d9b9cfa36956f94bbdffb590.ab",  # luagame.txt
    "eb6c803368441cf46b616f2008ca930c.ab",  # luaconfig.txt
    "4f095a943dde518f607197f8697e862c.ab",  # luabehavior.txt
    "1f17bd6348f825acffa7f9758705c960.ab",  # luacsshare.txt
    "5d591fc0e0caccd96ce6d5299949ea85.ab",  # luarawconfig
    "99b4010a6bac7552758dda5cf1cdb3e8.ab",  # jsonconfig.txt
    "b0f3320fb81556f2c9d6fbb8b7f17f30.ab",  # gameupdate.dll
    "7e7a3c98bff5941d4742e962f0956d51.ab",  # hotfix.dll
    "3a1d5f812beb5f5855b9d6addfb4e33a.ab",  # aot.dll
}

MEDIA_EXTS = (".acf", ".acb", ".awb", ".usm", ".mp4")

_zf = None


def init_worker(apk_path):
    global _zf
    UnityPy.set_assetbundle_decrypt_key(KEY_BYTES)
    _zf = zipfile.ZipFile(apk_path, "r")


def process_one(item):
    bname, src_kind, src_path, out_dir = item
    out_p = os.path.join(out_dir, bname)
    if os.path.exists(out_p) and os.path.getsize(out_p) > 0:
        return True, bname, "skipped"

    try:
        if src_kind == "CDN":
            with open(src_path, "rb") as fp:
                raw = fp.read()
        else:
            raw = _zf.open(src_path).read()

        env = UnityPy.load(raw)
        env.file.version_engine = "2021.3.29f1"
        for f in env.file.files.values():
            if hasattr(f, "header"):
                f.set_version("2021.3.29f1")
                f._m_target_platform = int(BuildTarget.StandaloneWindows64)
                f.target_platform = BuildTarget.StandaloneWindows64
                f.mark_changed()

        out_bytes = env.file.save(packer="lz4")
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
        apk_entries = [n for n in zf.namelist() if n.startswith("assets/assetbundles/") and n.endswith(".ab")]

    tasks = {}
    for n in apk_entries:
        bname = os.path.basename(n)
        tasks[bname] = (bname, "APK", n, args.out)

    cdn_overrides = 0
    for bname, path in cdn_map.items():
        if bname in tasks:
            cdn_overrides += 1
        tasks[bname] = (bname, "CDN", path, args.out)

    work = [tasks[k] for k in sorted(tasks)]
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
