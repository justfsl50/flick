"""Assemble preview downloads from the tested Windows build and platform sources."""
import argparse
import hashlib
import shutil
import zipfile
from pathlib import Path

from verify_downloads import check, dist, expected, filename, root


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--bin", type=Path, default=root / "bin", help="Verified preview build directory")
    args = parser.parse_args()
    dist.mkdir(exist_ok=True)
    sums = []
    for suffix, members in expected.items():
        target = dist / filename(suffix)
        if members is None:
            shutil.copyfile(args.bin / target.name, target)
        else:
            with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as archive:
                for member in sorted(members):
                    if member == "START-HERE.txt":
                        platform = "mac" if suffix.startswith("mac") else "linux"
                        archive.writestr(member, f"Experimental source. Read ports/{platform}/README.md for setup and tests.")
                    else:
                        src = {"Guide.md": root / "Guide12.md", "LICENSE.txt": root / "LICENSE",
                               "Flick.exe": args.bin / "Flick.exe"}.get(member, root / member)
                        archive.write(src, member)
        sums.append(hashlib.sha256(target.read_bytes()).hexdigest() + "  " + target.name)
    (dist / "SHA256SUMS.txt").write_text("\n".join(sums) + "\n", encoding="ascii")
    check()


if __name__ == "__main__":
    main()
