# Cảnh của teaser 15 giây: chỉ khoe không khí, KHÔNG lộ sự cố / minigame / khách đặc biệt (người chơi tự gặp).
# Độ dài tính bằng giây, 120 BPM nên nửa giây là một phách.
# zoom: tâm khung cắt (điểm ảnh 1920x1080), phóng 2 lần; None = cả màn. start: bỏ bao nhiêu giây đầu của đoạn đã quay.
from collections import namedtuple
S = namedtuple('S', 'name scene sec seed zoom src start', defaults=[None, None, 0])
SHOTS = [
    S('mom', 'mom', 4, 1, None, None, 4.22),
    S('leave', 'leave', 1, 1, (960, 560)),
    S('city', 'turn-1x2x3', 3, 1, (980, 540), None, .8),
    S('storm', 'storm', 2, 3, (1080, 540), None, .7),
    S('night', 'ride-1x1.2x3x19.2', 2, 1, (1060, 540), None, .9),
    S('title', 'title', 3, 1),
]
