# -*- coding: utf-8 -*-
"""Ghép chuyện của bản 1.2 vào data/events.json (chạy lại bao nhiêu lần cũng được, cùng id thì thay).  python -X utf8 tools/v12/add_events.py"""
import json, re, sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
import friends_events, trend_events
P = Path(__file__).resolve().parents[2] / "data/events.json"
raw = P.read_text(encoding="utf8")
d = json.loads(raw)
new = friends_events.EV + trend_events.EV
ids = {e["id"] for e in new}
assert len(ids) == len(new)
d["events"] = [e for e in d["events"] if e["id"] not in ids] + new
KEYS = {"money", "rating", "conscience", "reputation", "time", "fuel", "bike_hp", "relationship"}
for e in new:
    for s in e["dialogue"]: assert s["speaker"] in ("system", "random") or s["speaker"] in d["npcs"], s
    for c in e["choices"]:
        for o in c["outcomes"]: assert set(o.get("effects", {})) <= KEYS, (e["id"], o)
P.write_text(json.dumps(d, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
f = P.with_name("food.json"); t = json.loads(f.read_text(encoding="utf8"))
t["places"].update({
 "tiem_thuoc_bac": {"name": "Tiệm thuốc bắc", "open": 7, "close": 20, "menu": [
   {"name": "Trà gừng", "icon": "tra-gung", "price": 15000, "full": 3, "hp": 4, "buff": "am"},
   {"name": "Thuốc thang tẩm bổ", "icon": "thuoc-thang", "price": 80000, "hp": 28, "cure": "cold", "buff": "sung"},
   {"name": "Cao dán đau lưng", "icon": "cao-dan", "price": 35000, "hp": 12},
   {"name": "Hoạt huyết an thần", "icon": "thuoc-bo", "price": 45000, "hp": 8, "cure": "stomach", "buff": "tinh"}]},
 "cafe_bo_song": {"name": "Cà phê Bờ Biển", "open": 6, "close": 23, "menu": [
   {"name": "Cà phê sữa đá", "icon": "cafe-sua", "price": 25000, "full": 3, "buff": "tinh"},
   {"name": "Kem dâu dừa", "icon": "kem-dau", "price": 35000, "full": 12, "buff": "vui"},
   {"name": "Cơm tấm sườn biển", "icon": "com-suon", "price": 55000, "full": 60, "buff": "nolau"}]},
 "kem_oc_que": {"name": "Kem ốc quế", "open": 9, "close": 22, "menu": [
   {"name": "Kem ốc quế", "icon": "kem-oc-que", "price": 15000, "full": 6, "buff": "vui"},
   {"name": "Kem dâu", "icon": "kem-dau", "price": 20000, "full": 8, "buff": "vui"},
   {"name": "Kem đặc biệt ba tầng", "icon": "kem-dac-biet", "price": 45000, "full": 18, "hp": 3, "buff": "vui"}]},
})
f.write_text(json.dumps(t, ensure_ascii=False, indent=2) + "\n", encoding="utf8")
print("events", len(d["events"]), "mới", len(new))
