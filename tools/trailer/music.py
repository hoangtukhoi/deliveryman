# Nhạc trailer viết riêng bằng code (không dùng mẫu của ai): 120 BPM, 15 giây, chất chiptune.
import numpy as np
SR = 44100; BEAT = .5; BAR = 2.0
rng = np.random.default_rng(5)
NOTE = {n: i for i, n in enumerate(['C','C#','D','D#','E','F','F#','G','G#','A','A#','B'])}
def hz(n): return 440 * 2 ** ((NOTE[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)
def tt(d): return np.arange(int(d * SR)) / SR
def tri(p): p = p % 1; return np.where(p < .5, p * 4 - 1, 3 - p * 4)
def pulse(p, w=.5): return np.where(p % 1 < w, 1., -1.)
def lowpass(x, k):  # lọc một cực bằng FFT cho nhanh
    f = np.fft.rfftfreq(len(x), 1 / SR); return np.fft.irfft(np.fft.rfft(x) / np.sqrt(1 + (f / k) ** 2), len(x))

class Mix:
    def __init__(s, sec): s.a = np.zeros((int(sec * SR) + SR * 3, 2))
    def add(s, t, x, v=1, pan=0):
        i = int(t * SR); x = x[:len(s.a) - i]
        s.a[i:i + len(x), 0] += x * v * min(1, 1 - pan); s.a[i:i + len(x), 1] += x * v * min(1, 1 + pan)

def env(d, a=.004, r=.03, dec=0):
    t = tt(d); return np.minimum(1, t / a) * np.minimum(1, (d - t) / r) * np.exp(-t * dec)
def lead(n, d): t = tt(d); f = hz(n); ph = f * t + .004 * f / 6 * np.sin(2 * np.pi * 5.5 * t) * np.minimum(1, t * 3); return lowpass(pulse(ph, .25) * .5 + tri(ph) * .5, 5200) * env(d, dec=2.2)
def pluck(n, d): t = tt(d); f = hz(n); return (tri(f * t) * .7 + np.sin(4 * np.pi * f * t) * .3) * env(d, .002, .05, 5)
def bell(n, d): t = tt(d); f = hz(n); return (np.sin(2 * np.pi * f * t) + .35 * np.sin(2 * np.pi * f * 3.01 * t) * np.exp(-t * 6)) * env(d, .003, .2, 2.4)
def bass(n, d): t = tt(d); f = hz(n); return (tri(f * t) * .9 + lowpass(pulse(f * t), 500) * .4) * env(d, .003, .02, 2)
def pad(ns, d): t = tt(d); return sum(tri(hz(n) * t) + tri(hz(n) * 1.004 * t) for n in ns) * env(d, .25, .35) / len(ns) / 2
def kick(): t = tt(.28); return np.sin(2 * np.pi * (48 * t + 5.2 * (1 - np.exp(-t * 32)))) * np.exp(-t * 11)
def snare(): t = tt(.22); n = rng.uniform(-1, 1, len(t)); return (n - lowpass(n, 900)) * np.exp(-t * 17) * .8 + np.sin(2 * np.pi * 190 * t) * np.exp(-t * 26) * .6
def hat(o=0): t = tt(.2 if o else .05); n = rng.uniform(-1, 1, len(t)); return (n - lowpass(n, 6500)) * np.exp(-t * (16 if o else 70))
def crash(): t = tt(2.2); n = rng.uniform(-1, 1, len(t)); return (n - lowpass(n, 4200)) * np.exp(-t * 2.2)
def riser(d): t = tt(d); n = rng.uniform(-1, 1, len(t)); return (n - lowpass(n, 2500)) * (t / d) ** 2.5 * np.minimum(1, (d - t) * 60)

CH = {'C': ('C3', ['C4','E4','G4']), 'G': ('G2', ['B3','D4','G4']), 'Am': ('A2', ['C4','E4','A4']), 'F': ('F2', ['C4','F4','A4'])}
# giai điệu: 8 nốt móc đơn mỗi ô; '-' là ngân, '.' là nghỉ

def line(m, bar, txt, f, v, pan=0):
    ns = txt.split(); i = 0
    while i < len(ns):
        n = ns[i]; j = i + 1
        while j < len(ns) and ns[j] == '-': j += 1
        if n not in '.-': m.add(bar * BAR + i * .25, f(n, (j - i) * .25 + (.5 if f is bell else 0)), v, pan)
        i = j

def build():
    m = Mix(15); dr = Mix(15)
    # 0-4: má dặn, chỉ có chuông
    for b, c, t in ((0, 'C', 'E5 - - - G5 - A5 -'), (1, 'G', 'G5 - - D5 - - . .')):
        m.add(b * BAR, pad(CH[c][1], BAR + .2), .22); line(m, b, t, bell, .22)
        for k, n in enumerate(CH[c][1] + [CH[c][1][1]]): m.add(b * BAR + k * .5, pluck(n, .6), .13, .3)
    dr.add(2.75, riser(1.25), .28)
    for k in range(4): dr.add(3.5 + k * .125, snare(), .14 + k * .07)
    # 4-10: chạy
    for b, c, t in ((2, 'C', 'G5 - E5 G5 C6 - A5 G5'), (3, 'G', 'A5 - G5 D5 G5 - . G5'), (4, 'Am', 'A5 C6 A5 G5 E5 - G5 A5')):
        root, ch = CH[c]; up = root[0] + str(int(root[-1]) + 1)
        line(m, b, t, lead, .17, -.12); line(m, b, t, bell, .05, .4); m.add(b * BAR, pad(ch, BAR + .05), .13)
        for k in range(8): m.add(b * BAR + k * .25, bass(up if k % 4 == 3 else root, .22), .34)
        for k in range(16): m.add(b * BAR + k * .125, pluck(ch[(k * 2 + k // 3) % 3], .16), .075, .45 if k % 2 else -.45)
        for q in range(4):
            t0 = b * BAR + q * BEAT
            dr.add(t0, kick(), .62); dr.add(t0 + .25, hat(q == 3), .2, .25)
            if q % 2: dr.add(t0, snare(), .4)
            for s in (0, .125, .375): dr.add(t0 + s, hat(), .09, -.2)
    dr.add(4, crash(), .3); dr.add(8, crash(), .22)
    # 10-12: đêm, trống nghỉ, dồn lên tên game
    m.add(10, pad(CH['F'][1], 2.1), .26); line(m, 5, 'C6 - A5 - G5 - A5 B5', bell, .24); m.add(10, bass('F2', 1.8), .3)
    dr.add(10.5, riser(1.5), .34)
    for k in range(4): dr.add(11.5 + k * .125, snare(), .16 + k * .08)
    # 12-15: tên game
    for n in ('C3', 'C4', 'E4', 'G4', 'C5', 'G5', 'C6'): m.add(12, bell(n, 2.8), .11)
    line(m, 6, 'C6 - G5 E5 G5 - C6 -', lead, .15); m.add(12, pad(CH['C'][1], 3), .2)
    for k in range(8): m.add(12 + k * .25, bass('C3' if k < 7 else 'G2', .22), .3)
    for q in range(4):
        dr.add(12 + q * BEAT, kick(), .6); dr.add(12 + q * BEAT + .25, hat(), .18)
        if q % 2: dr.add(12 + q * BEAT, snare(), .36)
    dr.add(12, crash(), .42); dr.add(14, kick(), .75); dr.add(14, crash(), .2); m.add(14, bass('C2', .9), .4)
    for n in ('C4', 'G4', 'E5', 'C6'): m.add(14, bell(n, 1), .13)
    x = m.a.copy()
    for d, g in ((.1875, .22), (.375, .16), (.5625, .09)):               # vang nhẹ
        k = int(d * SR); e = np.zeros_like(x); e[k:] = m.a[:-k, ::-1]; x += e * g
    return (x + dr.a)[:15 * SR]
