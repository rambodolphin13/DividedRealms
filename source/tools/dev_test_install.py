"""Keep a developer's Divided Realms test folder up to date with this checkout: run it after every change you want to try.

    python source/tools/dev_test_install.py [--target <folder>] [--seed <DR package folder or .zip>]
                                            [--no-build] [--world-workshop] [--keep-backups 3]

The target is --target, else the DR_DEV_TEST environment variable, else DividedRealms-test beside the main checkout
(F:/Development/DividedRealms -> F:/Development/DividedRealms-test, from any of its worktrees too). UPDATE DEV TEST.cmd
at the top of the repository runs this with the default.

First run: the target is empty, so --seed is needed: a Divided Realms release package (the folder, or the zip from the
release page, e.g. DividedRealms-DR-dev-0.1q-...zip). It is copied into the target as is; it brings the .NET runtime,
the connector, the START cmd and the clean world the launcher makes the played world from. Its RELEASE.txt and
PACKAGE MANIFEST.sha256 are moved to seed-package/, so the launcher treats the folder as a developer's install and never
offers a release update over the dev builds (Updates/ReleaseFolder.cs).

Every run (the first included):
  1. builds the server solution and the launcher in Release (incremental: only what changed is compiled), unless
     --no-build. GameServer's BuildTime is set to the commit's time, so building an unchanged tree gives the same
     bytes and nothing is copied (GameServer.csproj otherwise stamps the clock time into every build);
  2. copies the files that differ into the target, as build_modern_test_package.py installs them:
       - CoreBase/CoreDatabase/CoreServer/GameServer .dll and .pdb into runtime/server, server/lib and server/win-x64;
       - the launcher files into runtime/;
       - the repository's server language files into runtime/server/languages;
       - the world-update chain into runtime/world-updates (the launcher applies steps the played world hasn't had);
       - with --world-workshop, the World Workshop build (artifacts/world-workshop-package/WorldWorkshop);
  3. keeps every file it replaced in runtime/server-backups/dev-<yyyyMMdd-HHmmss>/ with a README.txt (what changed,
     from which commit, how to roll back), keeping only the newest --keep-backups dev-* folders;
  4. writes DEV-BUILD.txt at the top of the target: the commit, the branch and whether the tree had uncommitted changes.

The played world (runtime/data/opendaoc.sqlite3.db), accounts and settings are never touched: change the world with
World Workshop edits files and cli.py plan/apply, as for any install. Nothing is started; the script refuses to run
while the test server listens on 127.0.0.1:10330, and stops before copying if a file is locked (close the launcher).
"""
from __future__ import annotations

import argparse
import hashlib
import os
import shutil
import socket
import subprocess
import sys
import zipfile
from datetime import datetime
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
PORT = 10330
SERVER_ASSEMBLIES = [f'{a}.{e}' for a in ('CoreBase', 'CoreDatabase', 'CoreServer', 'GameServer') for e in ('dll', 'pdb')]
SERVER_FOLDERS = ('server', 'server/lib', 'server/win-x64')
LAUNCHER_FILES = ('OfflineDAoC.dll', 'OfflineDAoC.exe', 'OfflineDAoC.pdb', 'OfflineDAoC.deps.json',
                  'OfflineDAoC.runtimeconfig.json', 'Join Friend.cmd')
SERVER_BUILD = 'source/server/Release'
LAUNCHER_BUILD = 'source/tools/OfflineDaoc.Launcher/bin/Release/net10.0-windows'
LANGUAGE_SOURCE = 'source/server/GameServer/language'
WORLD_UPDATES = 'source/tools/release-baselines/modern/world-updates'
WORLD_WORKSHOP = 'artifacts/world-workshop-package/WorldWorkshop'
BACKUPS = 'runtime/server-backups'
STAMP = 'DEV-BUILD.txt'
UPDATE_FILES = ('RELEASE.txt', 'PACKAGE MANIFEST.sha256')   # what the launcher's updater needs (Updates/ReleaseFolder.cs)
SEED_KEEP = 'seed-package'


def default_target(repo: Path) -> Path:
    """DividedRealms-test beside the main checkout (the folder holding the shared .git), whichever worktree runs this."""
    common = Path(git(repo, 'rev-parse', '--path-format=absolute', '--git-common-dir') or repo / '.git')
    return common.parent.parent / 'DividedRealms-test'


def disable_updates(target: Path) -> list[str]:
    """Move the release stamp and manifest aside so the launcher never offers a release update over the dev builds."""
    moved = []
    for name in UPDATE_FILES:
        if (target / name).is_file():
            (target / SEED_KEEP).mkdir(exist_ok=True)
            shutil.move(target / name, target / SEED_KEEP / name)
            moved.append(name)
    return moved


def sha(path: Path) -> str:
    h = hashlib.sha256()
    with open(path, 'rb') as f:
        for block in iter(lambda: f.read(1 << 20), b''):
            h.update(block)
    return h.hexdigest().upper()


def git(repo: Path, *args: str) -> str:
    return subprocess.run(['git', '-C', str(repo), *args], capture_output=True, text=True).stdout.strip()


def server_listening(port: int = PORT) -> bool:
    with socket.socket() as probe:
        probe.settimeout(0.5)
        return probe.connect_ex(('127.0.0.1', port)) == 0


def seed(target: Path, package: Path):
    """Copy a release package (folder or zip) into the empty target. A zip holds one top folder: its contents go in."""
    if package.is_dir():
        shutil.copytree(package, target, dirs_exist_ok=True)
        return
    with zipfile.ZipFile(package) as z:
        names = [n for n in z.namelist() if n.strip('/')]
        tops = {n.split('/')[0] for n in names}
        strip = tops.pop() + '/' if len(tops) == 1 and any('/' in n for n in names) else ''
        for info in z.infolist():
            rel = info.filename[len(strip):] if info.filename.startswith(strip) else info.filename
            if not rel or info.is_dir():
                continue
            dest = (target / rel).resolve()
            if target.resolve() not in dest.parents:
                raise SystemExit(f'{package} holds a path outside its folder: {info.filename}')
            dest.parent.mkdir(parents=True, exist_ok=True)
            with z.open(info) as src, open(dest, 'wb') as dst:
                shutil.copyfileobj(src, dst)


def plan(repo: Path, target: Path, world_workshop: bool) -> list[tuple[Path, Path]]:
    """(source, destination) pairs this checkout installs. Server assemblies go only where the target already has them."""
    runtime = target / 'runtime'
    server = repo / SERVER_BUILD
    pairs = []
    for folder in SERVER_FOLDERS:
        for name in SERVER_ASSEMBLIES:
            source = server / 'lib' / name if (server / 'lib' / name).is_file() else server / name
            if source.is_file() and (runtime / folder / name).exists():
                pairs.append((source, runtime / folder / name))
    for name in LAUNCHER_FILES:
        pairs.append((repo / LAUNCHER_BUILD / name, runtime / name))
    languages = repo / LANGUAGE_SOURCE
    for source in sorted(languages.rglob('*.txt')) if languages.is_dir() else []:
        pairs.append((source, runtime / 'server/languages' / source.relative_to(languages)))
    chain = repo / WORLD_UPDATES
    for source in sorted(chain.glob('*.json')) if chain.is_dir() else []:
        pairs.append((source, runtime / 'world-updates' / source.name))
    if world_workshop:
        tree = repo / WORLD_WORKSHOP
        if not (tree / 'WorldWorkshop.exe').is_file():
            raise SystemExit('Build World Workshop first: python source/tools/world_editor/build_package.py')
        pairs += [(p, runtime / 'world-workshop' / p.relative_to(tree)) for p in sorted(tree.rglob('*')) if p.is_file()]
    return pairs


def changed(pairs: list[tuple[Path, Path]]) -> list[tuple[Path, Path]]:
    missing = [str(s) for s, _ in pairs if not s.is_file()]
    if missing:
        raise SystemExit('Build first (or drop --no-build); missing: ' + ', '.join(missing[:5]))
    out = []
    for source, dest in pairs:
        if dest.is_file() and dest.stat().st_size == source.stat().st_size and sha(dest) == sha(source):
            continue
        out.append((source, dest))
    return out


def install(pairs: list[tuple[Path, Path]], target: Path, backup: Path, commit: str) -> list[str]:
    """Back up what each pair replaces, then copy. Returns the target-relative paths written."""
    for _, dest in pairs:   # fail before writing anything if the launcher or server holds a file open
        if dest.is_file():
            try:
                with open(dest, 'r+b'):
                    pass
            except PermissionError:
                raise SystemExit(f'{dest} is in use: close the launcher and the server, then run again')
    written, replaced = [], []
    for source, dest in pairs:
        rel = dest.relative_to(target).as_posix()
        if dest.is_file():
            keep = backup / rel
            keep.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(dest, keep)
            replaced.append(f'{rel}  {sha(dest)}')
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source, dest)
        written.append(rel)
    if replaced:
        (backup / 'README.txt').write_text(
            f'dev_test_install.py replaced these files with commit {commit} on {backup.name[4:]}.\r\n'
            'Old SHA-256 below; the old files are in this folder under the same paths.\r\n'
            'Roll back: close the launcher and server, then copy this folder\'s files back over the target\r\n'
            '(files written new, listed in DEV-BUILD.txt but not here, can be deleted).\r\n\r\n'
            + '\r\n'.join(replaced) + '\r\n', encoding='utf-8')
    return written


def prune(backups: Path, keep: int) -> list[str]:
    """Remove all but the newest `keep` dev-* backups (only this script's own; other backups are never touched)."""
    old = sorted(p for p in backups.glob('dev-*') if p.is_dir())[:-keep] if keep > 0 else []
    for p in old:
        shutil.rmtree(p)
    return [p.name for p in old]


def build_time(repo: Path) -> str:
    """The HEAD commit's time in GameServer's BuildTime shape: fixed per commit, so a rebuild changes nothing."""
    stamp = subprocess.run(['git', '-C', str(repo), 'log', '-1', '--format=%cd', '--date=format-local:%Y-%m-%dT%H:%M:%S.000Z'],
                           capture_output=True, text=True, env={**os.environ, 'TZ': 'UTC'}).stdout.strip()
    return stamp or '2000-01-01T00:00:00.000Z'


def build(repo: Path):
    config = repo / 'source/server/CoreServer/config'
    if not (config / 'serverconfig.xml').is_file() and (config / 'serverconfig.example.xml').is_file():
        shutil.copy2(config / 'serverconfig.example.xml', config / 'serverconfig.xml')
        print('Made source/server/CoreServer/config/serverconfig.xml from the example (the build needs it).')
    for project in ('source/server/Dawn of Light.sln', 'source/tools/OfflineDaoc.Launcher/OfflineDaoc.Launcher.csproj'):
        print(f'Building {project}...', flush=True)
        result = subprocess.run(['dotnet', 'build', str(repo / project), '-c', 'Release', '-v', 'q', '-nologo',
                                 f'-p:BuildTime={build_time(repo)}'])
        if result.returncode:
            raise SystemExit(f'Build failed: {project}')


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--target', type=Path, help='the test folder (made on the first run); default: DR_DEV_TEST, '
                        'else DividedRealms-test beside the main checkout')
    parser.add_argument('--seed', type=Path, help='a Divided Realms release package folder or zip, for the first run')
    parser.add_argument('--repo', type=Path, default=REPO)
    parser.add_argument('--no-build', action='store_true', help='install the existing Release builds')
    parser.add_argument('--world-workshop', action='store_true', help='also install the World Workshop build')
    parser.add_argument('--keep-backups', type=int, default=3)
    args = parser.parse_args(argv)
    repo = args.repo.resolve()
    target = (args.target or (Path(os.environ['DR_DEV_TEST']) if os.environ.get('DR_DEV_TEST') else default_target(repo))).resolve()
    print(f'Test folder: {target}', flush=True)

    if server_listening():
        raise SystemExit(f'A server listens on 127.0.0.1:{PORT}: stop it first')
    if not (target / 'runtime').is_dir():
        if args.seed is None:
            raise SystemExit(f'{target} has no runtime folder: give --seed <Divided Realms package folder or zip>')
        if target.exists() and any(target.iterdir()):
            raise SystemExit(f'{target} is not empty and has no runtime folder: refusing to seed over it')
        print(f'Seeding {target} from {args.seed}...', flush=True)
        target.mkdir(parents=True, exist_ok=True)
        seed(target, args.seed.resolve())
        if not (target / 'runtime').is_dir():
            raise SystemExit(f'{args.seed} is not a Divided Realms package (no runtime folder)')
    elif args.seed is not None:
        print('The target is already set up; --seed ignored.')
    for name in disable_updates(target):
        print(f'Moved {name} to {SEED_KEEP}/: the launcher will not offer release updates in this folder.')

    if not args.no_build:
        build(repo)
    commit = git(repo, 'rev-parse', '--short', 'HEAD')
    branch = git(repo, 'rev-parse', '--abbrev-ref', 'HEAD')
    dirty = bool(git(repo, 'status', '--porcelain', '--untracked-files=no'))
    todo = changed(plan(repo, target, args.world_workshop))
    stamp = datetime.now().strftime('%Y%m%d-%H%M%S')
    written = install(todo, target, target / BACKUPS / f'dev-{stamp}', commit) if todo else []
    pruned = prune(target / BACKUPS, args.keep_backups)
    (target / STAMP).write_text(
        f'Commit={commit}\r\nBranch={branch}\r\nUncommittedChanges={dirty}\r\nInstalled={stamp}\r\n'
        f'Repository={repo}\r\n\r\nWritten this run:\r\n' + ''.join(f'{w}\r\n' for w in written), encoding='utf-8')
    for w in written:
        print('  updated', w)
    print(f'{len(written)} file(s) updated from {branch} {commit}{" (uncommitted changes)" if dirty else ""}.'
          + (f' Removed old backups: {", ".join(pruned)}.' if pruned else ''))
    print(f'Nothing was started. Start it with "{target / "START DIVIDED REALMS.cmd"}".')
    return 0


if __name__ == '__main__':
    sys.exit(main())
