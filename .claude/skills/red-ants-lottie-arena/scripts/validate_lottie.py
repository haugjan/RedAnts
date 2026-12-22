#!/usr/bin/env python3
"""Validator für Red Ants Arena Lottie-JSON-Dateien."""
import json
import sys

ALLOWED_RGB = [
    (0.412, 0.035, 0.027),  # #690907
    (0.780, 0.090, 0.102),  # #C7171A
    (0.890, 0.847, 0.698),  # #E3D8B2
    (0.0,   0.0,   0.0),    # #000000
    (1.0,   1.0,   1.0),    # #FFFFFF
]

def color_ok(rgb):
    r, g, b = rgb[:3]
    for ar, ag, ab in ALLOWED_RGB:
        if abs(r - ar) < 0.02 and abs(g - ag) < 0.02 and abs(b - ab) < 0.02:
            return True
    return False

def check_colors(obj, path="root", errors=None):
    if errors is None:
        errors = []
    if isinstance(obj, dict):
        if obj.get("ty") == "fl" and isinstance(obj.get("c"), dict):
            val = obj["c"].get("k")
            if isinstance(val, list) and len(val) >= 3 and isinstance(val[0], (int, float)):
                if not color_ok(val):
                    errors.append(f"Unerlaubte Füllfarbe bei {path}: {val[:3]}")
        if "fc" in obj and isinstance(obj["fc"], list) and len(obj["fc"]) >= 3:
            if not color_ok(obj["fc"]):
                errors.append(f"Unerlaubte Textfarbe bei {path}: {obj['fc'][:3]}")
        for k, v in obj.items():
            check_colors(v, f"{path}.{k}", errors)
    elif isinstance(obj, list):
        for i, item in enumerate(obj):
            check_colors(item, f"{path}[{i}]", errors)
    return errors

def validate(path):
    with open(path, "r", encoding="utf-8") as f:
        data = json.load(f)

    errors = []
    for key in ("v", "fr", "ip", "op", "w", "h", "layers"):
        if key not in data:
            errors.append(f"Pflichtfeld fehlt: {key}")

    w, h = data.get("w"), data.get("h")
    if (w, h) not in [(1024, 576), (1152, 192)]:
        errors.append(f"Unerwartete Auflösung: {w}x{h} (erlaubt: 1024x576 Wand oder 1152x192 Bandenkachel)")

    errors.extend(check_colors(data))

    if errors:
        print(f"FEHLER in {path}:")
        for e in errors:
            print("  -", e)
        return False
    print(f"OK: {path} ({w}x{h}, {data.get('op')} Frames @ {data.get('fr')} fps)")
    return True

if __name__ == "__main__":
    if len(sys.argv) < 2:
        print("Nutzung: python3 validate_lottie.py <datei1.json> [datei2.json ...]")
        sys.exit(1)
    all_ok = True
    for arg in sys.argv[1:]:
        if not validate(arg):
            all_ok = False
    sys.exit(0 if all_ok else 1)
