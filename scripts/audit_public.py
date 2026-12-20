import argparse
import os

ap = argparse.ArgumentParser()
ap.add_argument("--root", default=os.path.abspath(os.path.join(os.path.dirname(__file__), "..")))
ROOT = os.path.abspath(ap.parse_args().root)

FORBIDDEN_EXTS = {".ab", ".apk", ".acb", ".awb", ".acf", ".usm", ".mp4", ".log"}
# DOTweenPro.dll and DOTweenPro.Scripts.dll are not listed: runtime/ ships our own clean-room replacements under those names (source in tools/DOTweenPro),
# not the vendor assemblies, so the names alone no longer mean a copied binary.
FORBIDDEN_FILES = {
    "cri_ware_unity.dll", "cri_mana_vpx.dll",
    "assembly-csharp.dll", "assembly-csharp-firstpass.dll",
    "8_assembly-csharp.dll", "3_gameupdate.dll", "gameupdate.dll",
    "criware.dll",
    "spine-unity.dll", "astarpathfindingproject.dll", "xcharts.runtime.dll",
    "bakeryruntimeassembly.dll", "meshbakercore.dll", "thinkinganalytics.dll",
    "thinkingsdk.dll", "uwawrapper_android.dll", "uwashared.dll",
}
TEXT_EXTS = {".cs", ".py", ".bat", ".csproj", ".md", ".txt", ".json", ".c", ".h"}

violations = []

for dirpath, dirnames, filenames in os.walk(ROOT):
    for fn in filenames:
        full = os.path.join(dirpath, fn)
        low = fn.lower()
        ext = os.path.splitext(low)[1]
        if ext in FORBIDDEN_EXTS:
            violations.append(f"Forbidden extension ({ext}): {full}")
        if low in FORBIDDEN_FILES or low.startswith("sirenix.") or low.startswith("hairibar."):
            violations.append(f"Forbidden binary: {full}")
        if fn == "audit_public.py":
            continue
        if ext in TEXT_EXTS and os.path.getsize(full) < 2_000_000:
            try:
                txt = open(full, "r", encoding="utf-8", errors="ignore").read()
                if ("blackbeacon " + "build") in txt.lower():
                    violations.append(f"Hardcoded 'BlackBeacon Build' path in: {full}")
            except OSError:
                pass

if violations:
    print(f"AUDIT FAILED ({len(violations)} violations):")
    for v in violations:
        print(" -", v)
    raise SystemExit(1)

print("AUDIT PASSED: 0 forbidden assets, 0 APK/game DLLs, 0 CRIWARE DLLs, 0 hardcoded paths.")
