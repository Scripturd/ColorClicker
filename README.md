# ColorClicker

Every 5 seconds, scans the whole desktop for the first pixel matching a target color and left-clicks it. Default target is **RGB (166, 202, 76)**.

"First pixel" = scanning top row to bottom, left to right — so the topmost, then leftmost match wins.

## Run

```
run.bat
```

Or directly:

```
dotnet bin\Release\net10.0-windows\ColorClicker.dll
```

Press **Ctrl+C** to stop.

## Options

| Option | Default | Meaning |
|---|---|---|
| `--color=R,G,B` | `166,202,76` | Target color |
| `--tolerance=N` | `0` | Allowed per-channel difference (0 = exact match) |
| `--interval=MS` | `5000` | Milliseconds between scans |

Example — match with a little slack, every 3 s:

```
run.bat --color=166,202,76 --tolerance=10 --interval=3000
```

## Build

```
dotnet build -c Release
```

## Notes

- Scans the **virtual screen** (all monitors).
- If no matching pixel is found, it logs "Not found" and waits for the next interval.
- Exact-match (`--tolerance=0`) can miss anti-aliased/scaled pixels — bump tolerance a few points if it never finds your target.
