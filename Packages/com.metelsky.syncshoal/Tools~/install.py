"""Install the current clean SyncShoal commit in a game, preserving local edits."""
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile

root = Path(__file__).resolve().parents[1]
game = Path(sys.argv[1]).resolve()
name = "com.metelsky.syncshoal"
target = game / "Packages" / name
pin = game / "Packages" / "syncshoal.revision"


def git(*args):
    return subprocess.check_output(["git", *args], cwd=root).decode().strip()


if Path(git("rev-parse", "--show-toplevel")).resolve() != root or git("status", "--porcelain"):
    sys.exit("Use a clean standalone SyncShoal checkout")
if name in json.loads((game / "Packages/manifest.json").read_text())["dependencies"]:
    sys.exit("Resolve existing manifest dependency first")
if target.is_symlink() or pin.is_symlink() or target.exists() != pin.exists():
    sys.exit("Unmanaged package or missing revision")
if target.exists():
    old = pin.read_text().strip()
    expected = set(git("ls-tree", "-r", "--name-only", old).splitlines())
    actual = {p.relative_to(target).as_posix() for p in target.rglob("*") if p.is_file()}
    if expected != actual or any(p.is_symlink() for p in target.rglob("*")):
        sys.exit("Package files changed locally")
    for path in expected:
        if (target / path).read_bytes() != subprocess.check_output(["git","show",old+":"+path],cwd=root):
            sys.exit("Local edit in " + path)
    if old == git("rev-parse", "HEAD"):
        print("Already synchronized", old)
        sys.exit(0)
    subprocess.run(["git","merge-base","--is-ancestor",old,"HEAD"],cwd=root,check=True)

with TemporaryDirectory(dir=game) as tmp:
    temp = Path(tmp)
    staged = temp / "package"
    git("archive", "--format=zip", "-o", str(temp / "release.zip"), "HEAD")
    with ZipFile(temp / "release.zip") as archive:
        archive.extractall(staged)
    if json.loads((staged / "package.json").read_text())["name"] != name:
        sys.exit("Unexpected package ID")
    revision = git("rev-parse", "HEAD")
    (temp / "revision").write_text(revision + "\n")
    if target.exists():
        target.rename(temp / "previous")
    try:
        staged.rename(target)
        (temp / "revision").replace(pin)
    except BaseException:
        if target.exists():
            target.rename(staged)
        if (temp / "previous").exists():
            (temp / "previous").rename(target)
        raise
    print("Installed", revision, "in", game)
