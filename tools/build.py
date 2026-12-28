"""Builds the installer: checks the mods in mods.json, packs everything into payload.zip, compiles and tests.

New mod or new version: change mods.json, then run  python tools/build.py
The finished exe lands in release/<installer version>/.
"""
import hashlib, io, json, os, shutil, subprocess, sys, tempfile, zipfile
from concurrent.futures import ThreadPoolExecutor
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)
LOADER, CPP2IL = "0.7.5", "2022.1.0-pre-release.21"  # the second one is the version MelonLoader 0.7.5 asks for
# The three official downloads, checked so that nothing else can get into the installer.
VENDOR = {
    "MelonLoader.x64.zip": "d9907a43f57b8301e5564273e06c143b2acff10df1dfa3722f07ef7ad628e9fc",
    "dotnet-runtime-6.0.36-win-x64.zip": "c077ccc342c5571ceb7a3c06d1dfbc99b989ed5a6e0f3a0b0b450531c1259615",
    "Cpp2IL-net9-win-x64-run51661816589.zip": "280460f5f499405a524cae98c69f08cb7e9e919642ce0ef9699dcb7fde4cffcc",
}

def vendor(name):
    data = open("vendor/" + name, "rb").read()
    want = VENDOR[name]
    got = hashlib.sha256(data).hexdigest()
    if want != got: sys.exit(f"vendor/{name} is not the expected file: {got}")
    return zipfile.ZipFile(io.BytesIO(data))

def pack():
    catalog = json.load(open("mods.json", encoding="utf-8"))
    with zipfile.ZipFile("payload.zip", "w", zipfile.ZIP_DEFLATED, compresslevel=9) as out:
        for prefix, name in (("loader/", "MelonLoader.x64.zip"), ("dotnet/", "dotnet-runtime-6.0.36-win-x64.zip"), ("cpp2il/", "Cpp2IL-net9-win-x64-run51661816589.zip")):
            z = vendor(name)
            for i in z.infolist():
                if not i.is_dir(): out.writestr(prefix + i.filename.replace("\\", "/"), z.read(i))
        for f in sorted(os.listdir("licences")): out.write("licences/" + f, "licences/" + f)
        for m in catalog["mods"]:
            dll = open(f"{m['source']}/pkg/Mods/{m['file']}", "rb").read()
            # The DLL itself must say the same name and version as the list.
            name, version = m["name"].encode(), m["version"].encode()
            if bytes([len(name)]) + name + bytes([len(version)]) + version not in dll: sys.exit(f"{m['file']} is not {m['name']} {m['version']}")
            out.writestr("mods/" + m["file"], dll)
            picture = Image.open(f"{m['source']}/{m['picture']}").convert("RGB"); picture.thumbnail((1120, 630), Image.LANCZOS)
            buffer = io.BytesIO(); picture.save(buffer, "JPEG", quality=88)
            m["picture"] = "pictures/" + m["file"].replace(".dll", ".jpg"); out.writestr(m["picture"], buffer.getvalue()); del m["source"]
        catalog.update(loader=LOADER, cpp2il=CPP2IL)
        out.writestr("mods.json", json.dumps(catalog))
    return catalog

def run(*args):
    r = subprocess.run(args, capture_output=True, text=True)
    if r.returncode: sys.exit((r.stdout + r.stderr)[-4000:])
    return r.stdout

if __name__ == "__main__":
    catalog = pack(); version = catalog["installer"]
    run("dotnet", "build", "JumpSpaceModInstaller.csproj", "-c", "Release", "-v", "q", "-nologo", f"-p:Version={version}")
    # Core test and window test side by side.
    pictures = os.path.join(tempfile.gettempdir(), "installer-pictures")
    with ThreadPoolExecutor() as pool:
        for text in pool.map(lambda a: run("dotnet", "run", "--project", *a), (["tests", "-c", "Release"], ["tests-ui", "-c", "Release", "--", pictures])): print(text)
    os.makedirs(f"release/{version}", exist_ok=True)
    exe = shutil.copy("bin/Release/net48/JumpSpaceModInstaller.exe", f"release/{version}/JumpSpaceModInstaller-{version}.exe")
    print(exe, f"{os.path.getsize(exe) / 1048576:.1f} MB")
