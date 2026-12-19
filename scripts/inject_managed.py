import argparse
import json
import os
import re
import shutil
import subprocess

EXCLUDE_HOT = {"0_XIGNCode3.dll", "2_GooglePlayGamesUtil.dll"}
BCL_SKIP_EXACT = {
    "mscorlib.dll", "netstandard.dll", "Mono.Security.dll",
    "AOTMain.dll", "HiveSDKv4.dll", "Unpacker.dll", "XIGNCode3.dll",
    "GooglePlayGamesUtil.dll", "HostBootstrap.dll", "CriWareImpl.dll",
    "Pathfinding.Ionic.Zip.Reduced.dll", "LitJson.dll", "UniRx.Async.dll",
    "DOTween.dll", "DOTween.Modules.dll", "Cinemachine.dll", "Newtonsoft.Json.dll",
}


def main():
    ap = argparse.ArgumentParser(description="Inject and patch managed DLLs into BBWinHost_Data.")
    ap.add_argument("--hotupdate", required=True, help="Directory with extracted hot-update DLLs")
    ap.add_argument("--dummy", required=True, help="Directory with Il2CppDumper DummyDlls")
    ap.add_argument("--data-dir", required=True, help="Target BBWinHost_Data directory")
    ap.add_argument("--winpatcher", required=True, help="Path to WinPatcher.exe")
    ap.add_argument("--criwarepatcher", default="", help="Path to CriWarePatcher.exe")
    ap.add_argument("--criware-native", default="", help="Path to Windows cri_ware_unity.dll")
    ap.add_argument("--bundles-dir", default="", help="Path to repacked win64 assetbundles directory")
    args = ap.parse_args()

    managed_dir = os.path.join(args.data_dir, "Managed")
    sa_json = os.path.join(args.data_dir, "ScriptingAssemblies.json")
    os.makedirs(managed_dir, exist_ok=True)

    injected = []

    # 1. Copy hot-update DLLs (stripping <N>_ prefix)
    for fn in sorted(os.listdir(args.hotupdate)):
        if not fn.endswith(".dll") or fn in EXCLUDE_HOT:
            continue
        clean_name = re.sub(r"^\d+_", "", fn)
        dst = os.path.join(managed_dir, clean_name)
        shutil.copy2(os.path.join(args.hotupdate, fn), dst)
        injected.append(clean_name)
        print(f"  [HotUpdate] {fn} -> Managed/{clean_name}")

    # 2. Copy missing non-BCL / non-core-engine DLLs from DummyDll/
    dummy_copied = []
    for fn in sorted(os.listdir(args.dummy)):
        if not fn.endswith(".dll"):
            continue
        if fn in BCL_SKIP_EXACT or fn.startswith("System") or fn.startswith("Mono."):
            continue
        if fn == "UnityEngine.dll" or (fn.startswith("UnityEngine.") and fn.endswith("Module.dll")):
            continue
        dst = os.path.join(managed_dir, fn)
        if os.path.exists(dst):
            continue
        shutil.copy2(os.path.join(args.dummy, fn), dst)
        dummy_copied.append(fn)
        injected.append(fn)

    print(f"  [DummyDll] Copied {len(dummy_copied)} missing non-Unity/non-BCL DLLs into Managed/")

    # 3. Update ScriptingAssemblies.json with type = 16 (include any non-BCL shims/packages present in Managed/)
    sa = json.load(open(sa_json, "r", encoding="utf-8"))
    existing = set(sa["names"])
    added = 0
    # Assemblies that are registered even when this script did not inject them (they ship in runtime/ or are copied elsewhere).
    # DOTweenPro.dll and DOTweenPro.Scripts.dll are the real replacements in runtime/; step 2 skips the dummy copies because
    # the files already exist, so without these two entries the game would never register them.
    ensure_registered = list(injected) + [
        "Cinemachine.dll", "DOTween.dll", "DOTween.Modules.dll", "DOTweenPro.dll", "DOTweenPro.Scripts.dll",
        "Newtonsoft.Json.dll",
        "LitJson.dll", "UniRx.Async.dll", "AOTMain.dll", "HostBootstrap.dll",
        "CriWareImpl.dll", "Pathfinding.Ionic.Zip.Reduced.dll", "Unpacker.dll",
        "HiveSDKv4.dll", "XIGNCode3.dll", "GooglePlayGamesUtil.dll",
    ]
    for name in ensure_registered:
        if name not in existing and os.path.exists(os.path.join(managed_dir, name)):
            sa["names"].append(name)
            sa["types"].append(16)
            existing.add(name)
            added += 1

    with open(sa_json, "w", encoding="utf-8") as f:
        json.dump(sa, f, separators=(",", ":"))
    print(f"Updated ScriptingAssemblies.json: added {added} entries (total={len(sa['names'])})")

    # 4. Run WinPatcher on post-build managed DLLs
    for target_dll in ["Assembly-CSharp.dll", "GameUpdate.dll", "UnityEngine.UnityWebRequestModule.dll", "DOTween.dll", "DOTween.Modules.dll"]:
        ac_dll = os.path.join(managed_dir, target_dll)
        if not os.path.exists(ac_dll):
            continue
        res = subprocess.run([args.winpatcher, ac_dll], capture_output=True, text=True)
        if res.stdout.strip():
            print(res.stdout.strip())
        if res.returncode != 0:
            print("WinPatcher STDERR:", res.stderr.strip())
            raise SystemExit(res.returncode)

    # 5. Run CriWarePatcher if DummyDll\CriWare.dll and native cri_ware_unity.dll exist
    dummy_cri = os.path.join(args.dummy, "CriWare.dll")
    cri_impl = os.path.join(managed_dir, "CriWareImpl.dll")
    out_cri = os.path.join(managed_dir, "CriWare.dll")
    if args.criwarepatcher and os.path.exists(args.criwarepatcher) and os.path.exists(dummy_cri) and args.criware_native and os.path.exists(args.criware_native):
        cres = subprocess.run([args.criwarepatcher, dummy_cri, args.criware_native, cri_impl, out_cri], capture_output=True, text=True)
        if cres.stdout.strip():
            print(cres.stdout.strip())
        if cres.returncode != 0:
            print("CriWarePatcher STDERR:", cres.stderr.strip())
            raise SystemExit(cres.returncode)
    else:
        print("  [CriWarePatcher] Skipped (cri_ware_unity.dll or CriWarePatcher not provided)")

    # 6. Link StreamingAssets\assetbundles -> --bundles-dir (if not already placed inside StreamingAssets\assetbundles)
    if args.bundles_dir:
        sa_dir = os.path.join(args.data_dir, "StreamingAssets")
        os.makedirs(sa_dir, exist_ok=True)
        ab_link = os.path.join(sa_dir, "assetbundles")
        if os.path.abspath(ab_link) != os.path.abspath(args.bundles_dir):
            if os.path.lexists(ab_link):
                subprocess.run(["cmd", "/c", "rmdir", ab_link], check=False)
                if os.path.lexists(ab_link):
                    shutil.rmtree(ab_link)
            jres = subprocess.run(["cmd", "/c", "mklink", "/J", ab_link, os.path.abspath(args.bundles_dir)], capture_output=True, text=True)
            print(jres.stdout.strip())
            if jres.returncode != 0:
                print("mklink STDERR:", jres.stderr.strip())
                raise SystemExit(jres.returncode)


if __name__ == "__main__":
    main()
