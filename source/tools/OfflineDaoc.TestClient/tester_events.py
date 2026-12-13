"""Collect complete MCP event windows for the class and combat sweeps."""


def full_reply(request, tool, **args):
    reply = request(tool, **args)
    if not isinstance(reply, dict) or 'events' not in reply:
        return reply
    while True:
        if reply.get('truncated'):
            raise RuntimeError(f'{tool}: lost {reply.get("dropped", "some")} events, repeat this check')
        if not reply.get('more'):
            return reply
        # Continue only this snapshot, in this session, with the same kind filter.
        options = {k: args[k] for k in ('session', 'kinds') if k in args}
        page = request('events', **options, since=reply['cursor'], until=reply['until'], limit=5000)
        if not isinstance(page, dict) or 'events' not in page or page.get('cursor', 0) <= reply['cursor']:
            raise RuntimeError(f'{tool}: could not recover the next event page')
        reply['events'].extend(page['events'])
        for key in ('cursor', 'more', 'truncated', 'dropped'):
            reply[key] = page[key]
