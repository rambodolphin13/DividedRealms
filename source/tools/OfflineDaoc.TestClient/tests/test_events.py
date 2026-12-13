import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from tester_events import full_reply


class EventPages(unittest.TestCase):
    def test_all_pages_and_filter(self):
        def request(tool, session, kinds, since=0, until=4, **kwargs):
            self.assertEqual((tool, session, kinds, until), ('events', 'test', 'combat', 4))
            return {'cursor': since + 1, 'events': [since + 1], 'until': until,
                    'more': since < 3, 'truncated': False, 'dropped': 0}
        data = full_reply(request, 'events', session='test', kinds='combat')
        self.assertEqual(data['events'], [1, 2, 3, 4])
        self.assertFalse(data['more'])

    def test_lost_page_is_inconclusive(self):
        with self.assertRaises(RuntimeError):
            full_reply(lambda *_: {'truncated': True, 'dropped': 200, 'events': [3]}, 'fight')

    def test_repeated_cursor_stops(self):
        def request(*args, **kwargs):
            return {'cursor': 1, 'until': 2, 'more': True, 'events': [1]}
        with self.assertRaises(RuntimeError):
            full_reply(request, 'command')


if __name__ == '__main__':
    unittest.main()
