"""Biến ảnh AI (Gemini) thành pixel art thật: lưới điểm đều + bảng màu ít màu, không nhoè.
   pixelize(im, art_w, colors) -> ảnh art_w px rộng, mỗi điểm 1 px, <= colors màu.
   Cách làm: thu nhỏ bằng 'mode' của từng khối (giữ màu thật, không trộn), lượng tử k-means không dither,
   rồi xoá điểm lẻ loi (1 điểm khác hẳn 4 bên) cho mảng màu sạch."""
from PIL import Image
from collections import Counter


def block_mode(im, art_w, art_h):
    im = im.convert("RGB")
    W, H = im.size
    px = im.load()
    out = Image.new("RGB", (art_w, art_h))
    op = out.load()
    for y in range(art_h):
        y0, y1 = int(y * H / art_h), max(int(y * H / art_h) + 1, int((y + 1) * H / art_h))
        for x in range(art_w):
            x0, x1 = int(x * W / art_w), max(int(x * W / art_w) + 1, int((x + 1) * W / art_w))
            c = Counter()
            for yy in range(y0, y1):
                for xx in range(x0, x1):
                    r, g, b = px[xx, yy]
                    c[(r >> 3, g >> 3, b >> 3)] += 1
            k = c.most_common(1)[0][0]
            # màu trung bình của các điểm thuộc nhóm nhiều nhất
            sr = sg = sb = n = 0
            for yy in range(y0, y1):
                for xx in range(x0, x1):
                    r, g, b = px[xx, yy]
                    if (r >> 3, g >> 3, b >> 3) == k:
                        sr += r; sg += g; sb += b; n += 1
            op[x, y] = (sr // n, sg // n, sb // n)
    return out


def despeckle(im):
    px = im.load()
    W, H = im.size
    out = im.copy()
    op = out.load()
    for y in range(1, H - 1):
        for x in range(1, W - 1):
            c = px[x, y]
            nb = [px[x - 1, y], px[x + 1, y], px[x, y - 1], px[x, y + 1]]
            if c not in nb:
                m = Counter(nb).most_common(1)[0]
                if m[1] >= 3:
                    op[x, y] = m[0]
    return out


def pixelize(im, art_w, colors=40, art_h=None):
    art_h = art_h or round(im.size[1] * art_w / im.size[0])
    small = block_mode(im, art_w, art_h)
    q = small.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, kmeans=4, dither=Image.Dither.NONE).convert("RGB")
    return despeckle(q)


if __name__ == "__main__":
    import sys
    src, dst, w, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    s = int(sys.argv[5]) if len(sys.argv) > 5 else 1
    a = pixelize(Image.open(src), w, n)
    a.resize((a.width * s, a.height * s), Image.NEAREST).save(dst)
    print(dst, a.size, len(set(a.getdata())))
