"""Tests of dev_test_install.py: it seeds an empty folder only, copies only what changed, backs up what it replaces
and never touches the played world.

    python -m unittest discover -s source/tools/tests -v
"""
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import dev_test_install as dti  # noqa: E402


def write(path: Path, text: str) -> Path:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding='utf-8')
    return path


class DevTestInstallTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        root = Path(self.tmp.name)
        self.repo, self.target, self.package = root / 'repo', root / 'target', root / 'DividedRealms-DR-dev-0.1q-x'
        for name in dti.SERVER_ASSEMBLIES:
            write(self.repo / dti.SERVER_BUILD / 'lib' / name, 'new ' + name)
        for name in dti.LAUNCHER_FILES:
            write(self.repo / dti.LAUNCHER_BUILD / name, 'new ' + name)
        write(self.repo / dti.LANGUAGE_SOURCE / 'EN/a.txt', 'text')
        write(self.repo / dti.WORLD_UPDATES / 'world-updates.json', '{}')
        for folder in dti.SERVER_FOLDERS:
            write(self.package / 'runtime' / folder / 'GameServer.dll', 'old')
        write(self.package / 'runtime/data/opendaoc.sqlite3.db', 'played world')
        write(self.package / 'START DIVIDED REALMS.cmd', 'start')
        write(self.package / 'RELEASE.txt', 'Version=DR-dev-0.1q')
        write(self.package / 'PACKAGE MANIFEST.sha256', 'x')

    def tearDown(self):
        self.tmp.cleanup()

    def run_tool(self, *extra):
        return dti.main(['--target', str(self.target), '--repo', str(self.repo), '--no-build', *extra])

    def test_first_run_needs_a_seed(self):
        with self.assertRaises(SystemExit):
            self.run_tool()

    def test_refuses_to_seed_over_a_folder_that_is_not_an_install(self):
        write(self.target / 'notes.txt', 'mine')
        with self.assertRaises(SystemExit):
            self.run_tool('--seed', str(self.package))
        self.assertEqual((self.target / 'notes.txt').read_text(), 'mine')

    def test_seeds_from_a_zip_with_one_top_folder(self):
        archive = self.package.with_suffix('.zip')
        with zipfile.ZipFile(archive, 'w') as z:
            for p in self.package.rglob('*'):
                if p.is_file():
                    z.write(p, self.package.name + '/' + p.relative_to(self.package).as_posix())
        self.run_tool('--seed', str(archive))
        self.assertTrue((self.target / 'START DIVIDED REALMS.cmd').is_file())
        self.assertEqual((self.target / 'runtime/server/GameServer.dll').read_text(), 'new GameServer.dll')

    def test_updates_only_what_changed_and_backs_up_what_it_replaced(self):
        self.run_tool('--seed', str(self.package))
        for folder in dti.SERVER_FOLDERS:
            self.assertEqual((self.target / 'runtime' / folder / 'GameServer.dll').read_text(), 'new GameServer.dll')
        # assemblies the install doesn't have aren't added
        self.assertFalse((self.target / 'runtime/server/CoreBase.dll').exists())
        backups = list((self.target / dti.BACKUPS).glob('dev-*'))
        self.assertEqual(len(backups), 1)
        self.assertEqual((backups[0] / 'runtime/server/GameServer.dll').read_text(), 'old')
        self.assertTrue((backups[0] / 'README.txt').is_file())
        self.assertEqual((self.target / 'runtime/data/opendaoc.sqlite3.db').read_text(), 'played world')
        self.assertEqual(dti.changed(dti.plan(self.repo, self.target, False)), [])

        write(self.repo / dti.SERVER_BUILD / 'lib/GameServer.dll', 'newer')
        todo = dti.changed(dti.plan(self.repo, self.target, False))
        self.assertEqual({d.relative_to(self.target).as_posix() for _, d in todo},
                         {f'runtime/{f}/GameServer.dll' for f in dti.SERVER_FOLDERS})
        self.assertIn('Commit=', (self.target / dti.STAMP).read_text())

    def test_the_launcher_is_not_offered_release_updates_in_the_test_folder(self):
        self.run_tool('--seed', str(self.package))
        for name in dti.UPDATE_FILES:
            self.assertFalse((self.target / name).exists())
            self.assertTrue((self.target / dti.SEED_KEEP / name).is_file())
        self.assertEqual(dti.disable_updates(self.target), [])

    def test_build_time_is_fixed_per_commit(self):
        self.assertEqual(dti.build_time(dti.REPO), dti.build_time(dti.REPO))
        self.assertRegex(dti.build_time(dti.REPO), r'^\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d\.000Z$')

    def test_prune_keeps_the_newest_and_only_its_own(self):
        backups = self.target / dti.BACKUPS
        for name in ('dev-20260101-000000', 'dev-20260102-000000', 'dev-20260103-000000', 'gameserver-manual'):
            (backups / name).mkdir(parents=True)
        self.assertEqual(dti.prune(backups, 2), ['dev-20260101-000000'])
        self.assertEqual(sorted(p.name for p in backups.iterdir()),
                         ['dev-20260102-000000', 'dev-20260103-000000', 'gameserver-manual'])


if __name__ == '__main__':
    unittest.main()
