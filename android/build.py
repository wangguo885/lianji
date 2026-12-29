"""Build the offline Android app with JDK 17, SDK Platform 35 and Build Tools 35."""
import argparse
import os
from pathlib import Path
import secrets
import shutil
import subprocess
import tempfile
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parents[1]
src = root / "android"
parser = argparse.ArgumentParser()
parser.add_argument("--init-key", action="store_true", help="Create an independent signing identity once")
args = parser.parse_args()
sdk = Path(os.environ.get("ANDROID_HOME") or os.environ.get("ANDROID_SDK_ROOT") or "sdk").resolve()
tools = Path(os.environ.get("LIANJI_TOOLS", sdk / "build-tools/35.0.0")).resolve()
platform = Path(os.environ.get("LIANJI_ANDROID_JAR", sdk / "platforms/android-35/android.jar")).resolve()
keys = Path(os.environ.get("LIANJI_KEY_DIR", Path.home() / ".lianji-community")).resolve()
if keys == root or root in keys.parents:
    raise SystemExit("Choose a signing directory outside the source tree.")
store = keys / "community.p12"
password = keys / "password.txt"
out = root / "dist"
out.mkdir(exist_ok=True)
ext = ".exe" if os.name == "nt" else ""

def java(name):
    if os.environ.get("JAVA_HOME"):
        return Path(os.environ["JAVA_HOME"]) / "bin" / (name + ext)
    return name

def run(*parts):
    # Use relative paths for SDK tools that mishandle non-ASCII parent folders on Windows.
    def arg(p):
        if isinstance(p, Path) and p.anchor == root.anchor:
            return os.path.relpath(p, root)
        return str(p)
    subprocess.run([str(parts[0]), *map(arg, parts[1:])], cwd=root, check=True)

def sign(*parts):
    run(java("java"), "-jar", tools / "lib/apksigner.jar", *parts)

if not platform.is_file() or not (tools / "lib/d8.jar").is_file():
    raise SystemExit("Set ANDROID_HOME and install Platform 35 and Build Tools 35.0.0.")
if args.init_key:
    if store.exists() or password.exists():
        raise SystemExit("A signing identity already exists. Omit --init-key.")
    keys.mkdir(mode=0o700, parents=True, exist_ok=True)
    with password.open("x", encoding="ascii") as stream:
        password.chmod(0o600)
        stream.write(secrets.token_urlsafe(40))
    run(java("keytool"), "-genkeypair", "-keystore", store, "-storetype", "PKCS12",
        "-storepass:file", password, "-alias", "community", "-keyalg", "RSA",
        "-keysize", "3072", "-validity", "12000", "-dname", "CN=Lianji")
    store.chmod(0o600)
if not store.is_file() or not password.is_file():
    raise SystemExit("Missing signing identity. Supply LIANJI_KEY_DIR or use --init-key for the first build.")

with tempfile.TemporaryDirectory(dir=out) as tmp:
    work = Path(tmp)
    assets = work / "assets"
    classes = work / "classes"
    assets.mkdir()
    classes.mkdir()
    shutil.copyfile(root / "index.html", assets / "index.html")
    aapt = tools / ("aapt2" + ext)
    align = tools / ("zipalign" + ext)
    unsigned = work / "unsigned.apk"
    aligned = work / "aligned.apk"
    apk = work / "Lianji.apk"
    run(aapt, "compile", "--dir", src / "res", "-o", work / "res.zip")
    run(aapt, "link", "-I", platform, "--manifest", src / "AndroidManifest.xml",
        "-A", assets, "-o", unsigned, work / "res.zip")
    run(java("javac"), "-encoding", "UTF-8", "--release", "8", "-classpath", platform,
        "-d", classes, src / "MainActivity.java")
    run(java("java"), "-cp", tools / "lib/d8.jar", "com.android.tools.r8.D8",
        "--lib", platform, "--min-api", "26", "--output", work, *classes.rglob("*.class"))
    with ZipFile(unsigned, "a", ZIP_DEFLATED) as bundle:
        bundle.write(work / "classes.dex", "classes.dex")
    run(align, "-f", "4", unsigned, aligned)
    sign("sign", "--ks", store, "--ks-pass", "file:" + str(password), "--out", apk, aligned)
    sign("verify", "--verbose", apk)
    run(align, "-c", "4", apk)
    with ZipFile(apk) as bundle:
        if bundle.read("assets/index.html") != (root / "index.html").read_bytes():
            raise SystemExit("Asset verification failed.")
    shutil.copyfile(apk, out / apk.name)
print("Built dist/Lianji.apk")
