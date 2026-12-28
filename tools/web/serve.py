# Máy chủ nhỏ để chơi thử bản web trên máy mình (hoặc điện thoại cùng wifi: http://<địa chỉ máy>:8123).
import sys
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
SimpleHTTPRequestHandler.extensions_map.update({'.wasm': 'application/wasm', '.js': 'text/javascript', '.data': 'application/octet-stream'})
class H(SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Cache-Control', 'no-cache'); super().end_headers()
    def log_message(self, *a): pass
ThreadingHTTPServer((sys.argv[2] if len(sys.argv) > 2 else '127.0.0.1', int(sys.argv[1]) if len(sys.argv) > 1 else 8123), H).serve_forever()
