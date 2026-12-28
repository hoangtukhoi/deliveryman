# Video cách chơi gửi Poki (29 giây): nhận đơn, chạy, giao, mưa, nấu ăn, biển, đêm lễ. Không lộ sự cố / minigame / khách đặc biệt.
from shots import S
OUT = {'en': 'DeliveryMan-gameplay.mp4', 'vi': 'AnhShipper-gameplay.mp4'}
LOOPS = 4   # đoạn nhạc chạy (4–10 giây) lặp mấy lần
SHOTS = [
    S('accept', 'accept', 4, 1),
    S('pk-turn', 'turn-1x2x3', 3, 1, (980, 540), None, .8),
    S('deliver', 'deliver', 4, 1),
    S('pk-storm', 'storm', 3, 3, (1080, 540), None, .7),
    S('cook', 'cook', 3, 1),
    S('beach', 'ride-3x1.2x3x10', 4, 1, None, None, .5),
    S('fest', 'fest-0x1.2x3x18.6', 5, 1, None, None, .5),
    S('title', 'title', 3, 1),
]
CAPS = [
    ('accept', .05, 'pk-turn', '', 'Pick your orders', 900),
    ('pk-turn', .05, 'deliver', '', 'Zip through the city', 900),
    ('deliver', .05, 'pk-storm', '', 'Deliver on time', 900),
    ('pk-storm', .05, 'cook', '', 'Rain or shine', 900),
    ('cook', .05, 'beach', '', 'Cook dinner after work', 1000),
    ('beach', .05, 'fest', '', 'Explore new districts', 900),
    ('fest', .05, 'title', '', 'Celebrate all year round', 130),
]
