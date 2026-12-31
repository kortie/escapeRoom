#!/usr/bin/env python3
"""맵 1의 효과음을 합성한다. 외부 음원을 쓰지 않는다.

  python tools/audio/make_sfx.py [출력 폴더]      (numpy, scipy, soundfile 필요)

새의 노래와 풍경은 주제 선율과 같은 음(도 레 미 솔)이라 배경음악과 어긋나지 않는다.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt

SR = 44100
NOTE = {"do": 523.25, "re": 587.33, "mi": 659.26, "sol": 783.99}
OUT = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).parents[2] / "unity/Assets/_Project/Maps/Mansion/Audio/Sfx")


def seed(name): return np.random.default_rng(sum(ord(c) * (i + 7) for i, c in enumerate(name)))
def time(s): return np.arange(int(s * SR)) / SR
def noise(r, s): return r.standard_normal(int(s * SR))
def band(x, lo, hi, order=2): return sosfilt(butter(order, [lo, hi], "band", fs=SR, output="sos"), x)
def low(x, f): return sosfilt(butter(2, f, fs=SR, output="sos"), x)


def put(y, at, x, gain=1.):
    i = int(at * SR); n = min(len(x), len(y) - i)
    if n > 0: y[i:i + n] += x[:n] * gain


def partials(t, f, parts): return sum(a * np.sin(2 * np.pi * f * r * t) * np.exp(-t * d) for r, a, d in parts)


def room(r, x, seconds, wet, dark=5000):
    t = time(seconds * 1.3); ir = r.standard_normal(len(t)) * 10 ** (-3 * t / seconds); ir[:int(.012 * SR)] = 0; ir = band(ir, 180, dark); ir /= np.sqrt((ir ** 2).sum())
    return np.concatenate([x, np.zeros(len(t))]) * (1 - wet * .4) + np.pad(fftconvolve(x, ir), (0, 1))[:len(x) + len(t)] * wet


def click(r, f=2400, decay=120, s=.15):
    t = time(s); return partials(t, f, ((1, 1, decay), (1.63, .6, decay * 1.4), (2.71, .4, decay * 2))) + noise(r, s) * np.exp(-t * 500) * .7


def knock(r, f=140, decay=22, s=.4):
    t = time(s); return np.sin(2 * np.pi * f * t * (1 + .3 * np.exp(-t * 40))) * np.exp(-t * decay) + low(noise(r, s), 900) * np.exp(-t * 70) * 2


def tick(r): return click(r, 2100, 100) * .6
def unlock(r):
    y = np.zeros(int(.8 * SR)); put(y, 0, click(r, 1500, 60)); put(y, .13, click(r, 1900, 80), .7); put(y, .26, knock(r, 180, 30), 1.1); return room(r, y, .8, .35)
def creak(r):
    s = 1.6; t = time(s); rate = 38 + 26 * np.sin(np.pi * t / s) + 5 * np.sin(2 * np.pi * 2.3 * t); ph = np.cumsum(rate) / SR; pulse = np.exp(-(ph % 1) * 9) * (.7 + .3 * r.random(int(ph[-1]) + 2)[ph.astype(int)])
    y = band(pulse * (1 + .4 * noise(r, s)), 280, 1500) * np.sin(np.pi * np.clip(t / s, 0, 1)) ** .7; put(y, 1.35, knock(r, 95, 18, .25), .25); return room(r, y, 1.4, .5, 3500)
def book(r):
    s = .28; t = time(s); y = band(noise(r, s), 500, 5200) * np.sin(np.pi * t / s) ** 2 * .7; put(y, .2, knock(r, 210, 60, .08), .5); return y
def book_back(r):
    y = np.zeros(int(.7 * SR))
    for i in range(4): put(y, .09 * i, book(r), .5); put(y, .09 * i + .2, knock(r, 170 + 12 * i, 40, .2), .6)
    return y
def panel(r):
    s = 1.0; t = time(s); y = low(noise(r, s), 520) * np.sin(np.pi * t / s) ** .5 * 1.4; put(y, .78, knock(r, 90, 14, .22), 1.6); return room(r, y, .9, .35)
def gear_in(r):
    y = np.zeros(int(.5 * SR)); put(y, 0, click(r, 1350, 38, .4)); put(y, .09, click(r, 1700, 50, .3), .6); return y
def gear_out(r): return click(r, 1150, 40, .35) * .8
def clash(r):
    y = np.zeros(int(.6 * SR))
    for i in range(6): put(y, .055 * i, click(r, 900 + 130 * (i % 3), 55, .2), 1 - i * .12)
    return y
def train(r):
    y = np.zeros(int(4.2 * SR))
    for i in range(44): put(y, .05 + i * .09, click(r, 1700 if i % 2 else 1400, 130), .5 * min(1, i / 6) * min(1, (44 - i) / 12))
    y += low(noise(r, 4.2), 300) * .12 * np.sin(np.pi * np.arange(len(y)) / len(y)); return room(r, y, .8, .3)
def step(r):
    y = np.zeros(int(.22 * SR)); put(y, 0, knock(r, 620, 70, .1)); put(y, 0, click(r, 1250, 110), .3); return y
def footsteps(r):
    y = np.zeros(int(5.2 * SR))
    for i in range(9): put(y, .1 + i * .52 + r.normal(0, .01), low(step(r), 1300 if i % 2 else 1100), .5 + .06 * i)
    return room(r, y, 1.6, .65, 1800)                                  # 위층에서 들린다.
def bird(r, f):
    s = .72; t = time(s); vib = 1 + .010 * np.sin(2 * np.pi * 22 * t) * np.clip(t * 6, 0, 1); chirp = 1 + .10 * np.exp(-t * 38); ph = 2 * np.pi * np.cumsum(f * 2 * vib * chirp) / SR
    env = np.clip(t / .015, 0, 1) * np.exp(-t * 2.2) * np.clip((s - t) / .12, 0, 1); y = (np.sin(ph) + .18 * np.sin(2 * ph) + .06 * np.sin(3 * ph)) * env + band(noise(r, s), 2500, 7000) * env * .05; return room(r, y, 1.0, .3)
def chime(r, f):
    t = time(4.2); y = partials(t, f, ((1, 1, .9), (1.002, .5, 1.0), (2.756, .45, 2.0), (5.404, .22, 4.2), (8.93, .10, 8))); put(y, 0, noise(r, .02) * np.exp(-time(.02) * 300), .25); return room(r, y * np.clip(t / .001, 0, 1), 1.8, .3, 7000)
def fountain(r):
    y = np.zeros(int(3.0 * SR)); t = time(3.0); y += low(noise(r, 3.0), 260) * np.clip(t * 3, 0, 1) * np.clip((2.4 - t) * 2, 0, 1) * 1.6
    for i in range(26): put(y, .2 + r.random() * 2.2, np.sin(2 * np.pi * r.uniform(500, 1600) * time(.05) * (1 + 4 * time(.05))) * np.exp(-time(.05) * 90), .25)
    put(y, 2.2, knock(r, 75, 10, .7), 1.6); return room(r, y, 1.2, .35)
def shimmer(r):
    y = np.zeros(int(3.6 * SR))
    for i, n in enumerate(("sol", "mi", "do", "re", "sol", "mi", "do")): put(y, .13 * i, partials(time(2.4), NOTE[n] * (2 if i < 4 else 4), ((1, 1, 2), (3, .2, 6))), .35 * .9 ** i)
    return room(r, y, 2.4, .6, 8000)
def lens(r):
    y = np.zeros(int(3.8 * SR)); put(y, 0, click(r, 2900, 40, .3), .7); put(y, .25, shimmer(r)[:int(3.4 * SR)], .8); return y
def lever(r):
    y = np.zeros(int(.5 * SR)); put(y, 0, knock(r, 160, 28)); put(y, .06, click(r, 1000, 60), .6); return y
def cover(r):
    y = np.zeros(int(1.9 * SR)); put(y, 0, unlock(r)[:SR], .8); put(y, .35, panel(r), .9); return y
def insert(r):
    y = np.zeros(int(.7 * SR)); put(y, 0, click(r, 800, 26, .5)); put(y, .14, knock(r, 120, 20), 1.1); return y
def ratchet(r):
    y = np.zeros(int(.3 * SR)); put(y, 0, click(r, 1200, 70, .25)); put(y, .03, knock(r, 200, 45, .2), .7); return y
def bell(r, f=196., s=6.):
    t = time(s); y = partials(t, f, ((.5, .6, .35), (1, 1, .55), (1.19, .7, .8), (1.5, .4, 1.0), (2, .8, .9), (2.51, .3, 1.8), (2.66, .25, 2), (3.01, .3, 2.4), (4.1, .2, 3.5))); return y * np.clip(t / .002, 0, 1)
def bells(r):
    y = np.zeros(int(19 * SR))
    for i in range(6): put(y, .4 + i * 2.35, bell(r, 196 if i % 2 == 0 else 220, 6), 1)
    return room(r, y, 3.2, .45, 4000)
def thunder(r):
    s = 6.; t = time(s); env = np.zeros(len(t))
    for at, g, d in ((.1, 1, 2.2), (.55, .7, 1.6), (1.3, .55, 1.0), (2.4, .3, .8)): env += g * np.clip((t - at) / .06, 0, 1) * np.exp(-np.clip(t - at, 0, None) * d)
    return low(low(noise(r, s), 170), 260) * env * 3 + low(noise(r, s), 700) * env ** 2 * .3
def pickup(r):
    y = np.zeros(int(.8 * SR)); put(y, 0, partials(time(.7), 1046.5, ((1, 1, 7), (2, .3, 11))), .7); put(y, .09, partials(time(.7), 1568, ((1, 1, 7), (2, .3, 11))), .7); return y
def door(r):
    y = np.zeros(int(3.4 * SR)); put(y, 0, unlock(r)[:SR]); put(y, .5, creak(r), .9); put(y, 2.2, low(creak(r), 700), .4); return y
def night():
    """비가 그친 밤: 잔잔한 바람과 풀벌레, 처마에서 떨어지는 물방울. 끊김 없이 반복된다."""
    r = seed("night"); n = 32 * SR; f = np.fft.rfftfreq(n, 1 / SR); t = np.arange(n) / SR
    air = lambda lo, hi: (lambda x: x / x.std())(np.fft.irfft(np.fft.rfft(r.standard_normal(n)) / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 3), n))
    out = np.zeros((n, 2))
    for c in (0, 1): out[:, c] = air(90, 420) * (.06 + .025 * np.sin(2 * np.pi * t * 2 / 32 + c))
    for k, (freq, pan, rate) in enumerate(((3900, .2, 7), (4350, .8, 9), (3650, .55, 6))):
        gate = np.clip(np.sin(2 * np.pi * t * rate / 32 + k * 2) * 3, 0, 1); trill = np.clip(np.sin(2 * np.pi * t * round(28 + 5 * k)), 0, 1) ** 2; x = np.sin(2 * np.pi * round(freq * 32) / 32 * t) * gate * trill * .012
        out[:, 0] += x * (1 - pan); out[:, 1] += x * pan
    for _ in range(26):
        d = time(.09); y = np.sin(2 * np.pi * r.uniform(700, 1500) * d * (1 + 2.5 * d)) * np.exp(-d * 60) * r.uniform(.03, .10); p = r.random(); out[(r.integers(n) + np.arange(len(d))) % n] += y[:, None] * [1 - p, p]
    return out


SOUNDS = {"tick": tick, "unlock": unlock, "creak": creak, "book": book, "book_back": book_back, "panel": panel, "gear_in": gear_in, "gear_out": gear_out, "gear_clash": clash, "gear_train": train, "step": step,
          "footsteps": footsteps, "fountain": fountain, "shimmer": shimmer, "lens": lens, "lever": lever, "cover": cover, "crank_in": insert, "crank": ratchet, "bells": bells, "thunder": thunder, "pickup": pickup, "front_door": door,
          **{f"bird_{n}": (lambda r, f=f: bird(r, f)) for n, f in NOTE.items()}, **{f"chime_{n}": (lambda r, f=f: chime(r, f)) for n, f in NOTE.items()}}


def make(name):
    x = night() if name == "night" else SOUNDS[name](seed(name)); x = np.asarray(x, float)
    if name != "night":
        k = np.nonzero(np.abs(x) > np.abs(x).max() * .002)[0][-1]; x = x[:min(len(x), k + SR // 10)]; f = min(len(x) // 4, SR // 20); x[-f:] *= np.linspace(1, 0, f); x = x / np.abs(x).max() * .8
    else: x = x / np.abs(x).max() * .5
    with sf.SoundFile(OUT / f"{name}.ogg", "w", SR, 1 if x.ndim == 1 else 2, format="OGG", subtype="VORBIS", compression_level=.5) as f:
        for i in range(0, len(x), SR): f.write(x[i:i + SR])
    return f"{name} {len(x) / SR:.1f}초"


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(8) as pool: print(", ".join(pool.map(make, [*SOUNDS, "night"])))
