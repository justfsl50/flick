"""Verify the checked-in downloads without installing or executing them."""
import hashlib
from pathlib import Path
import zipfile

root = Path(__file__).resolve().parent
dist = root / "dist"
version = (root / "VERSION").read_text().strip()
def filename(suffix):
    release = version
    return "Flick-" + release + "-" + suffix
expected = {
    "Windows.zip": {"Flick.exe", "Guide.md", "LICENSE.txt"},
    "macOS.zip": {"ports/mac/Flick.swift", "ports/mac/README.md", "LICENSE", "START-HERE.txt"},
    "Linux-X11.zip": {"ports/linux/flick.py", "ports/linux/app_commands.py", "ports/linux/test_routing.py",
                      "ports/linux/README.md", "LICENSE", "START-HERE.txt"},
    "x64.msi": None,
    "x64.msix": None,
}

def require(ok, message):
    if not ok:
        raise SystemExit(message)

def check():
    lines = (dist / "SHA256SUMS.txt").read_text().splitlines()
    pairs = [line.split() for line in lines]
    digests = {name: digest for digest, name in pairs}
    require(len(digests) == len(lines), "Duplicate checksum")
    require(set(digests) == {filename(name) for name in expected}, "Unexpected download list")
    readme = (root / "README.md").read_text()
    for suffix, files in expected.items():
        name = filename(suffix)
        path = dist / name
        require(hashlib.sha256(path.read_bytes()).hexdigest() == digests[name], "Bad checksum " + name)
        require("/dist/" + name + ")" in readme, "Missing download " + name)
        if files:
            with zipfile.ZipFile(path) as z:
                require(sorted(z.namelist()) == sorted(files), "Unexpected contents " + name)
                require(z.testzip() is None, "CRC failure " + name)
                for item in files:
                    if item in ("START-HERE.txt", "Flick.exe"):
                        continue
                    src = {"Guide.md": "Guide12.md", "LICENSE.txt": "LICENSE"}.get(item, item)
                    require(z.read(item).replace(b"\r\n", b"\n") ==
                            (root / src).read_bytes().replace(b"\r\n", b"\n"), "Stale " + item)
        print("Verified", name)

if __name__ == "__main__":
    check()
