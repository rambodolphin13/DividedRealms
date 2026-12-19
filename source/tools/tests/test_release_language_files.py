"""The release package takes the repository's language files, not the install's copies (DR-717)."""
import sys
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

try:
    import build_modern_test_package as package
except Exception as error:  # the builder imports local-only modules on some machines
    package = None
    IMPORT_ERROR = error


@unittest.skipIf(package is None, 'build_modern_test_package cannot be imported here')
class ReleaseLanguageFiles(unittest.TestCase):
    def setUp(self):
        self.root = Path(tempfile.mkdtemp())
        self.addCleanup(lambda: __import__('shutil').rmtree(self.root, ignore_errors=True))
        self.source = self.root / 'repo' / package.LANGUAGE_SOURCE
        self.runtime = self.root / 'runtime'
        self.target = self.runtime / 'server/languages'
        (self.source / 'EN/Commands').mkdir(parents=True)
        (self.target / 'EN/Commands').mkdir(parents=True)

    def test_stale_and_missing_files_are_replaced_and_others_left_alone(self):
        (self.source / 'EN/Same.txt').write_text('same')
        (self.target / 'EN/Same.txt').write_text('same')
        (self.source / 'EN/Commands/PlayerCommands.txt').write_text('new line')
        (self.target / 'EN/Commands/PlayerCommands.txt').write_text('old')
        (self.source / 'EN/New.txt').write_text('new file')
        (self.target / 'EN/InstallOnly.txt').write_text('keep')

        changed = package.install_language_files(self.root / 'repo', self.runtime)

        self.assertEqual(sorted(changed), ['server/languages/EN/Commands/PlayerCommands.txt', 'server/languages/EN/New.txt'])
        self.assertEqual((self.target / 'EN/Commands/PlayerCommands.txt').read_text(), 'new line')
        self.assertEqual((self.target / 'EN/New.txt').read_text(), 'new file')
        self.assertEqual((self.target / 'EN/InstallOnly.txt').read_text(), 'keep')

    def test_a_repository_without_language_files_changes_nothing(self):
        self.assertEqual(package.install_language_files(self.root / 'elsewhere', self.runtime), {})


if __name__ == '__main__':
    unittest.main()
