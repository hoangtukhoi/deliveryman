"""Bản tiếng Anh: gom chữ tiếng Việt trong code C# + Resources/Data/*.json, dịch theo bảng. Một bản build có cả hai tiếng
(đổi ở menu chính), code bọc chữ bằng Lang.T("...") và tra Resources/i18n/en.json lúc chạy.

  python -X utf8 tools/i18n/i18n.py extract   -> tools/i18n/todo.json (câu chưa có trong bảng dịch en/*.json)
  python -X utf8 tools/i18n/i18n.py export    -> Resources/i18n/en.json (chạy lại mỗi khi sửa bảng dịch, trước khi build)

Bảng dịch: tools/i18n/en/*.json, mỗi file là {"câu tiếng Việt": "English"} (gộp lại khi dùng)."""
import glob
import json
import os
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PROJ = ROOT / "unity/ShipperSaiGon"
SCRIPTS = PROJ / "Assets/Scripts"
DATA = PROJ / "Assets/Resources/Data"
HERE = Path(__file__).resolve().parent

VI = re.compile(r"[àáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ]", re.I)
# câu tiếng Việt không dấu (bộ lọc theo dấu không bắt được)
EXTRA = {"Anh Khoa", "Anh", "Mua", "Mua ", "Xong!", "Canh", "Ngon", "Thua!", "Giao xong ", "Khen", "Ui da!", "Hay!", "Tim Lan",
         "Cua", "Ve chai", "Ngon nha!", "Cho ", "Giao "}
# chuỗi C# thường (không @, không $): "..." với \" \\ \n
LIT = re.compile(r'(?<![@$\'])"((?:[^"\\\n]|\\.)*)"')


def dec(s):
    return re.sub(r"\\(.)", lambda m: {"n": "\n", "t": "\t", "\\": "\\", '"': '"'}.get(m.group(1), "\\" + m.group(1)), s)


def enc(s):
    return s.replace("\\", "\\\\").replace('"', '\\"').replace("\n", "\\n").replace("\t", "\\t")


def code_line(line):
    """phần code trước chú thích // (bỏ qua // nằm trong chuỗi)"""
    out, q, i = [], False, 0
    while i < len(line):
        c = line[i]
        if q:
            if c == "\\":
                i += 2
                continue
            if c == '"':
                q = False
        else:
            if c == '"':
                q = True
            elif line.startswith("//", i):
                return line[:i]
        i += 1
    return line


def thu(name):
    """file chỉ để thử (máy tự chơi, tự kiểm tra): chữ trong đó người chơi không thấy"""
    return name in ("Bot.cs", "Film.cs") or name.startswith("Test")


def cs_strings():
    res = {}
    # file thật đọc trước: câu vừa có trong Game.cs vừa có trong Bot.cs thì phải tính cho Game.cs, không thì tưởng khỏi dịch
    for f in sorted(glob.glob(str(SCRIPTS / "**/*.cs"), recursive=True), key=lambda f: (thu(os.path.basename(f)), f)):
        name = os.path.basename(f)
        if name in ("Shot.cs", "PadText.cs", "Web.cs", "TestMenu.cs"):
            continue
        for line in open(f, encoding="utf-8"):
            for m in LIT.finditer(code_line(line)):
                t = dec(m.group(1))
                if VI.search(t) or t in EXTRA:
                    res.setdefault(t, name)
    return res


TR = re.compile(r'Lang\.T\("((?:[^"\\\n]|\\.)*)"\)')


def used():
    """mọi câu cần dịch: trong Lang.T("...") và trong dữ liệu json"""
    res = dict(json_strings())
    for f in sorted(glob.glob(str(SCRIPTS / "**/*.cs"), recursive=True)):
        for line in open(f, encoding="utf-8"):
            for m in TR.finditer(code_line(line)):
                res.setdefault(dec(m.group(1)), os.path.basename(f))
    t = table()
    for p in glob.glob(str(DATA / "*.json")):  # chữ không dấu trong dữ liệu (vd "Canh") có trong bảng
        walk(json.load(open(p, encoding="utf-8")), lambda s: res.setdefault(s, os.path.basename(p)) if s in t else s)
    return res


def walk(o, fn):
    if isinstance(o, dict):
        return {k: walk(v, fn) for k, v in o.items()}
    if isinstance(o, list):
        return [walk(v, fn) for v in o]
    if isinstance(o, str):
        return fn(o)
    return o


def json_strings():
    res = {}
    for f in sorted(glob.glob(str(DATA / "*.json"))):
        name = os.path.basename(f)
        data = json.load(open(f, encoding="utf-8"))

        def grab(s):
            if VI.search(s):
                res.setdefault(s, name)
            return s
        walk(data, grab)
    return res


def table():
    t = {}
    for f in sorted(glob.glob(str(HERE / "en/*.json"))):
        t.update(json.load(open(f, encoding="utf-8")))
    return t


def extract():
    t = table()
    allv = {**used(), **cs_strings()}  # cs_strings: bắt cả câu quên bọc Lang.T
    todo = {k: v for k, v in allv.items() if k not in t}
    by = {}
    for k, src in todo.items():
        by.setdefault(src, []).append(k)
    json.dump(by, open(HERE / "todo.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    # danh sách đánh số để dịch theo số (ids/*.json: {"số": "English"}), merge ghép lại thành en/*.json
    with open(HERE / "todo.tsv", "w", encoding="utf-8") as fo:
        n = 0
        for src, l in sorted(by.items()):
            for k in l:
                n += 1
                fo.write(f"{n}\t{src}\t{enc(k)}\n")
    print(f"{len(allv)} câu, đã dịch {len(allv) - len(todo)}, còn {len(todo)} ({sum(len(k) for k in todo)} ký tự)")
    for src, l in sorted(by.items(), key=lambda x: -len(x[1])):
        print(" ", src, len(l))
    that = {k: v for k, v in todo.items() if v.endswith(".cs") and v != "Shot.cs" and not thu(v)}
    for k, src in that.items():
        print("  PHẢI DỊCH:", src, repr(k))


def export():
    """gộp en/*.json -> Resources/i18n/en.json, game đọc lúc chạy (Lang.cs). Câu không còn trong code/dữ liệu thì bỏ."""
    t = table()
    use = used()
    missing = [k for k in use if k not in t]
    out = PROJ / "Assets/Resources/i18n/en.json"
    out.parent.mkdir(parents=True, exist_ok=True)
    json.dump({k: t[k] for k in use if k in t}, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=0)
    print(f"xuất {len(use) - len(missing)} câu -> {out}; thiếu {len(missing)}")
    for k in missing:
        print("  thiếu:", k)


def merge():
    rows = {}
    for line in open(HERE / "todo.tsv", encoding="utf-8"):
        n, src, k = line.rstrip("\n").split("\t", 2)
        rows[n] = dec(k)
    got = {}
    for f in sorted(glob.glob(str(HERE / "ids/*.json"))):
        for n, en in json.load(open(f, encoding="utf-8")).items():
            if n in rows:
                got[rows[n]] = en
    t = table()
    t.update(got)
    json.dump(t, open(HERE / "en/strings.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("ghép", len(got), "câu, bảng dịch có", len(t))


if __name__ == "__main__":
    {"extract": extract, "export": export, "merge": merge}[sys.argv[1]]()
