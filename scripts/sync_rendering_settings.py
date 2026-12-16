import argparse
import UnityPy


def main():
    ap = argparse.ArgumentParser(description="Sync Linear color space, GraphicsSettings, and QualitySettings from APK globalgamemanagers.")
    ap.add_argument("--apk-ggm", required=True, help="Path to APK globalgamemanagers")
    ap.add_argument("--win-ggm", required=True, help="Path to Windows BBWinHost_Data/globalgamemanagers")
    args = ap.parse_args()

    env_apk = UnityPy.load(args.apk_ggm)
    apk_gfx = next(o for o in env_apk.objects if o.type.name == "GraphicsSettings").read_typetree()
    apk_qual = next(o for o in env_apk.objects if o.type.name == "QualitySettings").read_typetree()

    env_win = UnityPy.load(args.win_ggm)
    win_ps_obj = next(o for o in env_win.objects if o.type.name == "PlayerSettings")
    win_gfx_obj = next(o for o in env_win.objects if o.type.name == "GraphicsSettings")
    win_qual_obj = next(o for o in env_win.objects if o.type.name == "QualitySettings")

    ps_tt = win_ps_obj.read_typetree()
    ps_tt["m_ActiveColorSpace"] = 1
    win_ps_obj.save_typetree(ps_tt)

    gfx_tt = win_gfx_obj.read_typetree()
    for k in ("m_TierSettings_Tier1", "m_TierSettings_Tier2", "m_TierSettings_Tier3", "m_Deferred", "m_DeferredReflections"):
        if k in apk_gfx and k in gfx_tt:
            gfx_tt[k] = apk_gfx[k]
    win_gfx_obj.save_typetree(gfx_tt)

    qual_tt = win_qual_obj.read_typetree()
    qual_tt["m_QualitySettings"] = list(apk_qual["m_QualitySettings"])
    qual_tt["m_CurrentQuality"] = apk_qual.get("m_CurrentQuality", 0)
    win_qual_obj.save_typetree(qual_tt)

    out_bytes = env_win.file.save()
    with open(args.win_ggm, "wb") as f:
        f.write(out_bytes)
    print(f"Synced Linear ColorSpace + GraphicsSettings + QualitySettings -> {args.win_ggm}")


if __name__ == "__main__":
    main()
