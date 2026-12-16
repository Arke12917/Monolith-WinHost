import argparse
import UnityPy


def main():
    ap = argparse.ArgumentParser(description="Migrate Unity TagManager tags, layers, and sorting layers from APK globalgamemanagers.")
    ap.add_argument("--apk-ggm", required=True, help="Path to APK globalgamemanagers")
    ap.add_argument("--win-ggm", required=True, help="Path to Windows BBWinHost_Data/globalgamemanagers")
    args = ap.parse_args()

    env_apk = UnityPy.load(args.apk_ggm)
    apk_tm_obj = next(o for o in env_apk.objects if o.type.name == "TagManager")
    apk_tt = apk_tm_obj.read_typetree()

    env_win = UnityPy.load(args.win_ggm)
    win_tm_obj = next(o for o in env_win.objects if o.type.name == "TagManager")
    win_tt = win_tm_obj.read_typetree()

    win_tt["tags"] = list(apk_tt["tags"])
    win_tt["layers"] = list(apk_tt["layers"])
    win_tt["m_SortingLayers"] = list(apk_tt["m_SortingLayers"])
    win_tm_obj.save_typetree(win_tt)

    out_bytes = env_win.file.save()
    with open(args.win_ggm, "wb") as f:
        f.write(out_bytes)
    print(f"Migrated TagManager (tags={len(apk_tt['tags'])}, sortingLayers={len(apk_tt['m_SortingLayers'])}) -> {args.win_ggm}")


if __name__ == "__main__":
    main()
