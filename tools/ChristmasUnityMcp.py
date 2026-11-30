"""Small standard-library client for the user's existing local Unity MCP server."""
import json
from pathlib import Path
import urllib.request
import urllib.error
import sys


def rpc(method, params=None, retry=True):
    session = Path('Temp/christmas-mcp-session.txt').read_text().strip()
    request = urllib.request.Request('http://127.0.0.1:8080/mcp',
        data=json.dumps(dict(jsonrpc='2.0', id=1, method=method, params=params or {})).encode(),
        headers={'Content-Type': 'application/json', 'Accept': 'application/json, text/event-stream', 'Mcp-Session-Id': session})
    try:
        with urllib.request.urlopen(request, timeout=50) as response:
            text = response.read().decode()
    except urllib.error.HTTPError as error:
        if error.code != 404 or not retry:
            raise
        initialize = urllib.request.Request('http://127.0.0.1:8080/mcp',
            data=json.dumps(dict(jsonrpc='2.0', id=1, method='initialize', params=dict(protocolVersion='2024-11-05', capabilities={}, clientInfo=dict(name='codex', version='1')))).encode(),
            headers={'Content-Type': 'application/json', 'Accept': 'application/json, text/event-stream'})
        with urllib.request.urlopen(initialize, timeout=10) as response:
            response.read()
            Path('Temp/christmas-mcp-session.txt').write_text(response.headers['mcp-session-id'])
        return rpc(method, params, retry=False)
    if text.startswith('event:'):
        messages = [json.loads(line[6:]) for line in text.splitlines() if line.startswith('data: ')]
        return next(message for message in messages if message.get('id') == 1)
    return json.loads(text)


if __name__ == '__main__':
    print(json.dumps(rpc(sys.argv[1], json.loads(sys.argv[2]) if len(sys.argv) > 2 else {}), ensure_ascii=True))
