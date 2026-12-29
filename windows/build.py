"""Build the standalone offline Windows desktop wrapper (dist/Lianji.exe) using .NET Framework csc.exe."""
import os
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
win_dir = root / "windows"
out_dir = win_dir / "dist"
out_dir.mkdir(parents=True, exist_ok=True)
exe = out_dir / "Lianji.exe"

candidates = [
    Path(os.environ.get("LIANJI_CSC", "")),
    Path(r"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"),
    Path(r"C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"),
]
csc = next((p for p in candidates if str(p) and p.is_file()), None)
if csc is None:
    raise SystemExit("csc.exe (.NET Framework 4.x) not found. Set LIANJI_CSC to its path.")

resources = [
    ("index.html", "index.html"),
    ("manifest.webmanifest", "manifest.webmanifest"),
    ("icons/icon-192.png", "icons/icon-192.png"),
    ("icons/icon-512.png", "icons/icon-512.png"),
    ("icons/favicon.svg", "icons/favicon.svg"),
]
for rel, _ in resources:
    if not (root / rel).is_file():
        raise SystemExit(f"Missing required asset: {rel}")

cmd = [
    str(csc),
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/codepage:65001",
    "/utf8output",
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    f"/win32icon:{win_dir / 'lianji.ico'}",
    f"/out:{exe}",
]
for rel, logical in resources:
    cmd.append(f"/resource:{root / rel},{logical}")
cmd.append(str(win_dir / "Lianji.cs"))

subprocess.run(cmd, cwd=root, check=True)
print(f"Built {exe.relative_to(root)} ({exe.stat().st_size} bytes)")

with tempfile.TemporaryDirectory() as tmp:
    report = Path(tmp) / "self-test.txt"
    proc = subprocess.run([str(exe), f"--self-test={report}"], timeout=20)
    text = report.read_text(encoding="utf-8-sig") if report.is_file() else ""
    print(text.strip())
    if proc.returncode != 0 or not text.startswith("SELF_TEST_OK"):
        raise SystemExit(f"Self-test failed (exit={proc.returncode}).")
