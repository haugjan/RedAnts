# Lottie JSON-Bausteine (Bodymovin 5.7.4)

Verwende diese geprüften Snippets als Vorlage, um Syntaxfehler im JSON zu vermeiden.

## 1. Standard Easing-Kurven
- **Impact (aggressiv):** `"o": {"x": [0.16], "y": [0.90]}, "i": {"x": [0.28], "y": [1.00]}`
- **Calm (ruhig):** `"o": {"x": [0.35], "y": [0.00]}, "i": {"x": [0.25], "y": [1.00]}`
- **Wipe (Wischer):** `"o": {"x": [0.60], "y": [0.00]}, "i": {"x": [0.40], "y": [1.00]}`

## 2. Weiss-Blitz (3 Frames, Overscan 1600x900)
```json
{
  "a": 1,
  "k": [
    {"t": 28, "s": [65]},
    {"t": 31, "s": [0]}
  ]
}
```

## 3. Punch-In (Auftauchen mit Überschwinger)
```json
{
  "a": 1,
  "k": [
    {"i": {"x": [0.28], "y": [1.0]}, "o": {"x": [0.16], "y": [0.9]}, "t": 0, "s": [58, 58, 100]},
    {"i": {"x": [0.25], "y": [1.0]}, "o": {"x": [0.35], "y": [0.0]}, "t": 5, "s": [106, 106, 100]},
    {"t": 9, "s": [100, 100, 100]}
  ]
}
```

## 4. Logo-Asset Platzhalter
```json
{
  "id": "logo_red_ants",
  "w": 500,
  "h": 500,
  "u": "",
  "p": "logo-red-ants.png",
  "e": 0
}
```
