"""Bản 2.1.2: bụi thấp thay hàng cây ở vỉa hè mép trên mỗi khối phố, để tán cây khỏi trùm lên đường che xe (World.cs, hàm Bui). Chỉ bản giờ thật.
Cắt nguyên từ LimeZu Modern Exteriors bộ Garden và City Props (bắt buộc credit), không vẽ tay, không thu phóng.
Ra: art/final/props/bui/<tên>.png.  Chạy: python -X utf8 art/src/make_bui_v23.py  rồi  python -X utf8 art/work/v21/sync.py"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
S = Path("F:/modernexteriors-win/Modern_Exteriors_16x16/Modern_Exteriors_Complete_Singles_16x16")
OUT = ROOT / "art/final/props/bui"
OUT.mkdir(parents=True, exist_ok=True)
# tên trong game: file LimeZu. Cao nhất 29 điểm: vỉa hè rộng 16 điểm nên lấn ra mép đường nhiều nhất 13 điểm, không chạm tới giữa làn
LAY = {
    "tron": "Garden_16x16_Bush_18", "tron-la": "Garden_16x16_Bush_19", "tron-hoa": "Garden_16x16_Bush_20", "tron-hoa2": "Garden_16x16_Bush_21",
    "rao": "Garden_16x16_Bush_14", "rao-hoa": "Garden_16x16_Bush_15", "nho": "Garden_16x16_Bush_1", "nho-hoa": "Garden_16x16_Bush_3",
    "chau": "Garden_16x16_Bush_Potted_1", "chau2": "Garden_16x16_Bush_Potted_2", "chau-cao": "Garden_16x16_Bush_Potted_3", "chau-tang": "Garden_16x16_Bush_Potted_4",
    "bon-hong": "City_Props_16x16_Flower_Bush_1", "bon-cam": "City_Props_16x16_Flower_Bush_2", "bon-trang": "City_Props_16x16_Flower_Bush_3",
}
for ten, f in LAY.items():
    im = Image.open(S / f"ME_Singles_{f}.png").convert("RGBA")
    im = im.crop(im.getbbox())
    assert im.height <= 29, (ten, im.size)
    im.save(OUT / f"{ten}.png")
print("bui", len(LAY))
