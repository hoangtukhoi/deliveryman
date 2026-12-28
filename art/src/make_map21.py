"""Dựng cảnh vật mấy map thành phố: python -X utf8 art/src/make_map21.py [số map...]   (xem map21.py, map21_phuong.py)"""
import sys

import map21 as Q
import map21_phuong as F

ks = [int(a) for a in sys.argv[1:]] or range(len(F.MAPS))
for k in ks:
    if F.MAPS[k] is None:
        continue
    c = Q.City(k)
    F.MAPS[k](c)
    c.bake()
    c.windows()
    c.save()
    c.xem(Q.ROOT / f"art/work/map21/xem{k}.png")
