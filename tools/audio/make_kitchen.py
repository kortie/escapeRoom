#!/usr/bin/env python3
"""맵 2의 배경음악, 주변 소리, 효과음을 합성한다. 외부 음원을 쓰지 않는다.

  python tools/audio/make_kitchen.py [출력 폴더 [이름 ...]]      (numpy, scipy, soundfile 필요)

  kitchen_bed    살금살금 걷는 피치카토와 우쿨렐레. 처음부터 들린다.
  kitchen_theme  마림바와 휘파람. 저울을 푼 뒤 들어온다. 두 층은 길이와 화음이 같다.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import fftconvolve
sys.path.insert(0, str(Path(__file__).parent))
import make_sfx
from make_sfx import SR, seed, time, noise, band, low, put, partials, room, click, knock

BEAT = 60 / 112
BARS, BAR = 32, 4 * BEAT
N = round(BARS * BAR * SR)
SEMI = dict(zip(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"], range(12)))
hz = lambda n: 440 * 2 ** ((SEMI[n[:-1]] + 12 * (int(n[-1]) + 1) - 69) / 12)


class Loop:
    def __init__(self): self.x = np.zeros((N, 2))
    def add(self, at, y, gain=1., pan=0.):
        a = (pan + 1) * np.pi / 4; np.add.at(self.x, (round(at * SR) + np.arange(len(y))) % N, y[:, None] * gain * [np.cos(a), np.sin(a)])
    def wet(self, r, seconds, wet, dark):
        n = int(seconds * 1.4 * SR); t = np.arange(n)[:, None] / SR; ir = r.standard_normal((n, 2)) * 10 ** (-3 * t / seconds); ir[:int(.012 * SR)] = 0; ir = np.stack([low(band(ir[:, c], 200, dark), dark) for c in (0, 1)], 1); ir /= np.sqrt((ir ** 2).sum(0))
        d = np.vstack([self.x, self.x]); return self.x * (1 - wet / 2) + np.stack([fftconvolve(d[:, c], ir[:, c])[N:2 * N] for c in (0, 1)], 1) * wet


def pluck(r, f, seconds, dark, body=.0):
    """카플러스-스트롱 줄 소리."""
    n = int(seconds * SR); p = int(SR / f - .5); exc = low(r.uniform(-1, 1, p), dark); y = np.zeros(n); y[:p] = exc - exc.mean(); frac = SR / f - .5 - p; g = .5 ** (1 / (f * seconds * .22))
    for i in range(p, n, p):                                            # 한 주기씩 한꺼번에 계산한다.
        k = min(p, n - i); prev = y[i - p:i - p + k]; before = np.concatenate([[y[i - p - 1] if i > p else 0], prev[:-1]]); y[i:i + k] = g * ((.5 + frac / 2) * before + (.5 - frac / 2) * prev)
    t = np.arange(n) / SR; return (y / np.abs(y).max() + body * np.sin(2 * np.pi * f * t) * np.exp(-t * 6)) * np.minimum(1, (n - np.arange(n)) / 600)


def marimba(f, v): t = time(1.1); return partials(t, f, ((1, 1, 6), (3.93, .32, 16), (9.6, .10, 38))) * np.minimum(1, t / .002) * v
def whistle(r, f, s, v):
    t = time(s); vib = 1 + .006 * np.sin(2 * np.pi * 5.6 * t) * np.clip(t / .25 - .4, 0, 1); ph = 2 * np.pi * np.cumsum(f * vib * (1 - .03 * np.exp(-t * 28))) / SR; e = np.minimum(1, t / .04) * np.minimum(1, (s - t) / .07)
    return (np.sin(ph) + .06 * np.sin(2 * ph) + band(r.standard_normal(len(t)), f * .8, f * 1.3) * .10) * e * v
def shaker(r, v): t = time(.09); return band(r.standard_normal(len(t)), 5000, 12000) * np.minimum(1, t / .012) * np.exp(-t * 48) * v
def snap(r): t = time(.12); return band(r.standard_normal(len(t)), 1300, 4200) * np.exp(-t * 70)


# 다장조. 여덟 마디마다 A A' B A'.
A = ["C2 E4 G4 C5", "A1 E4 G4 C5", "D2 F4 A4 C5", "G1 F4 G4 B4", "C2 E4 G4 C5", "E2 E4 G#4 B4", "F2 F4 A4 C5", "G1 F4 G4 B4"]
A2 = A[:4] + ["C2 E4 G4 C5", "A1 G4 A4 C#5", "D2 F4 G4 B4", "C2 E4 G4 C5"]
B = ["F2 F4 A4 C5", "F2 F4 G#4 C5", "C2 E4 G4 C5", "A1 G4 A4 C#5", "D2 F#4 A4 C5", "D2 F4 A4 C5", "G1 F4 A4 B4", "G1 F4 G4 B4"]
CHORDS = [c.split() for c in A + A2 + B + A2]
HOOK = [(0, 0, "G5", .5), (0, .5, "E5", .5), (0, 1.5, "C5", .5), (0, 2, "D5", .5), (0, 2.5, "E5", 1), (1, 0, "G5", .5), (1, .5, "A5", .5), (1, 1.5, "G5", 1.5),
        (2, 0, "F5", .5), (2, .5, "D5", .5), (2, 1.5, "A4", .5), (2, 2, "C5", .5), (2, 2.5, "D5", 1), (3, 0, "F5", .5), (3, .5, "E5", .5), (3, 1.5, "D5", 1.5)]
E1 = [(4, 0, "G5", .5), (4, .5, "E5", .5), (4, 1.5, "C5", .5), (4, 2, "E5", .5), (4, 2.5, "G5", 1), (5, 0, "G#5", .5), (5, .5, "B5", .5), (5, 1.5, "E5", 1.5), (6, 0, "A5", 1), (6, 1.5, "C6", .5), (6, 2.5, "A5", 1), (7, 0, "G5", 1), (7, 1.5, "F5", .5), (7, 2, "D5", 1)]
E2 = [(4, 0, "G5", .5), (4, .5, "E5", .5), (4, 1.5, "C5", .5), (4, 2, "E5", .5), (4, 2.5, "G5", 1), (5, 0, "A5", .5), (5, .5, "C#6", .5), (5, 1.5, "A5", 1.5), (6, 0, "F5", .5), (6, .5, "A5", .5), (6, 1.5, "B4", .5), (6, 2.5, "D5", 1), (7, 0, "C5", 2)]
BR = [(0, 0, "A5", 1.5), (0, 2, "C6", 1.5), (1, 0, "G#5", 1.5), (1, 2, "C6", 1.5), (2, 0, "G5", 1), (2, 1.5, "E5", .5), (2, 2, "G5", 1.5), (3, 0, "A5", 3), (4, 0, "F#5", 1.5), (4, 2, "A5", 1.5), (5, 0, "F5", 1.5), (5, 2, "A5", 1.5), (6, 0, "B5", 1), (6, 1.5, "A5", .5), (6, 2, "G5", 1.5), (7, 1, "D5", .5), (7, 2, "F5", .5), (7, 3, "B5", .5)]
MELODY = [(b + o, q, n, d) for o, part in ((0, HOOK + E1), (8, HOOK + E2), (16, BR), (24, HOOK + E2)) for b, q, n, d in part]


def bed(r):
    s, k = Loop(), Loop()
    for b, (root, *top) in enumerate(CHORDS):
        fifth = hz(root) * (1.5 if b % 8 != 5 else 1.26)
        for q, f in ((0, hz(root)), (2, fifth)) + (((3.5, hz(root) * 1.122),) if b % 4 == 3 else ()): s.add(b * BAR + q * BEAT, pluck(r, f * 2 if f < 60 else f, 1.0, 900, .9), .62, -.1)
        for q in (1, 3):
            for i, n in enumerate(top): s.add(b * BAR + q * BEAT + i * .011 + r.normal(0, .004), pluck(r, hz(n), .55, 4200), .20 + .03 * (q == 3), .35)
        if b % 2: s.add(b * BAR + 2.5 * BEAT, pluck(r, hz(top[-1]), .5, 5000), .16, -.45)
        for e in range(8): k.add(b * BAR + e * BEAT / 2, shaker(r, .055 if e % 2 else .03), 1, .5)
        for q in (1, 3): k.add(b * BAR + q * BEAT, snap(r), .05, -.3)
    return s.wet(r, 1.1, .30, 5200) + k.wet(r, .9, .25, 8000)


def theme(r):
    m, w = Loop(), Loop()
    for b, q, n, d in MELODY:
        t = b * BAR + q * BEAT + r.normal(0, .005); m.add(t, marimba(hz(n) / 2, .55), 1, -.15); m.add(t + .004, marimba(hz(n), .30), 1, .1)
        if b >= 8 and b < 24 or b >= 28: w.add(t, whistle(r, hz(n), max(.22, d * BEAT * .95), .20), 1, .25)
    for b, (_, *top) in enumerate(CHORDS):
        for i, e in enumerate((1, 3, 4, 6, 7)): m.add(b * BAR + e * BEAT / 2, marimba(hz(top[i % 3]), .10), 1, .5)
    return m.wet(r, 1.3, .30, 6500) + w.wet(r, 1.6, .40, 6000)


def smooth(r, n, lo, hi):
    f = np.fft.rfftfreq(n, 1 / SR)[:, None]; x = np.fft.irfft(np.fft.rfft(r.standard_normal((n, 2)), axis=0) / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 3), n, axis=0); return x / x.std()


def tweets(r, out, count, gain):
    for _ in range(count):
        at, p, f, v = r.integers(len(out)), r.uniform(.1, .9), r.uniform(2300, 4600), r.uniform(.3, 1) * gain; kind = r.integers(3)
        for i in range(r.integers(2, 7)):
            s = r.uniform(.05, .13); t = time(s); bend = {0: 1 - 1.4 * t, 1: 1 + 1.8 * t, 2: 1 + .05 * np.sin(2 * np.pi * 38 * t)}[kind]; y = np.sin(2 * np.pi * np.cumsum(f * bend) / SR) * np.sin(np.pi * t / s) ** 1.4 * v
            np.add.at(out, (at + int(i * SR * (.10 + .05 * kind)) + np.arange(len(y))) % len(out), y[:, None] * [1 - p, p])


def room_tone(r):
    """냉장고의 낮은 울림과 창밖에서 들려오는 새소리."""
    n = 32 * SR; t = np.arange(n)[:, None] / SR; x = smooth(r, n, 60, 420) * .030 + sum(a * np.sin(2 * np.pi * f * t + p) for f, a, p in ((60, .014, 0), (120, .010, 1), (240, .003, 2))) * (1 + .15 * np.sin(2 * np.pi * t / 8)); far = np.zeros((n, 2)); tweets(r, far, 16, .035)
    return x + np.stack([low(far[:, c], 2600) for c in (0, 1)], 1)
def garden(r): n = 40 * SR; t = np.arange(n)[:, None] / n * 2 * np.pi; x = smooth(r, n, 180, 1600) * .030 * (.75 + .25 * np.sin(3 * t)) + smooth(r, n, 2500, 7000) * .006 * (.6 + .4 * np.sin(2 * t + 1)); tweets(r, x, 44, .10); return x


def scale_put(r): y = np.zeros(int(1.1 * SR)); put(y, 0, knock(r, 210, 34)); t = time(1.0); put(y, .01, partials(t, 1480, ((1, .5, 5), (2.71, .3, 8), (5.2, .12, 14))) * .45); return y
def scale_take(r): t = time(.7); return partials(t, 1720, ((1, .5, 9), (2.71, .3, 14))) * np.minimum(1, t / .004)
def jar(r): t = time(.42); x = band(noise(r, .42), 500, 2600) * np.sin(np.pi * t / .42) * .35; put(x, .30, knock(r, 420, 60, .11)); put(x, .30, partials(time(.11), 2900, ((1, .3, 40),))); return x
def card(r): y = band(noise(r, .16), 900, 6000) * np.exp(-time(.16) * 38); put(y, .03, knock(r, 520, 70, .12) * .8); return y
def card_back(r): return card(r)[::-1] * np.exp(-time(len(card(r)) / SR) * 6)
def motor(r, s, a, b): t = time(s); f = np.linspace(a, b, len(t)); ph = 2 * np.pi * np.cumsum(f) / SR; return (np.sin(ph) + .5 * np.sin(2 * ph) + .3 * np.sin(5 * ph) + band(noise(r, s), 600, 3200) * .35) * np.minimum(1, t / .08) * np.minimum(1, (s - t) / .2)
def beep(f, s): t = time(s); return np.tanh(2 * np.sin(2 * np.pi * f * t)) * np.minimum(1, t / .005) * np.minimum(1, (s - t) / .02)
def robot(r): y = np.zeros(int(1.5 * SR)); put(y, 0, beep(880, .09), .35); put(y, .12, beep(1320, .13), .35); put(y, .25, motor(r, 1.2, 90, 170), .5); return y
def bump(r): y = np.zeros(int(1.0 * SR)); put(y, 0, knock(r, 95, 16)); put(y, .02, knock(r, 330, 40), .4); t = time(.6); put(y, .22, np.sin(2 * np.pi * np.cumsum(260 + 240 * np.sin(2 * np.pi * 5.5 * t) * np.exp(-t * 4)) / SR) * np.exp(-t * 6), .5); return y
def lost(r): y = np.zeros(int(.9 * SR)); [put(y, i * .24, beep(f, .2), .4) for i, f in enumerate((660, 560, 440))]; return y
def happy(r): y = np.zeros(int(1.2 * SR)); [put(y, i * .11, beep(f, .1), .35) for i, f in enumerate((784, 988, 1175, 1568, 1175, 1568))]; put(y, .6, motor(r, .6, 160, 230), .35); return y
def mirror(r): t = time(.7); return partials(t, 2250, ((1, .5, 7), (1.51, .3, 9), (3.1, .2, 14))) * np.minimum(1, t / .003) + band(noise(r, .7), 2500, 7000) * np.exp(-t * 26) * .4
def cork(r): y = np.zeros(int(.35 * SR)); t = time(.1); put(y, .05, np.sin(2 * np.pi * np.cumsum(320 + 2600 * t) / SR) * np.exp(-t * 32)); put(y, 0, band(noise(r, .06), 700, 2500) * .3); return y
def drop(r): t = time(.22); y = np.sin(2 * np.pi * np.cumsum(620 + 5200 * t) / SR) * np.exp(-t * 26); return y
def pour(r): t = time(.9); y = band(noise(r, .9), 400, 2400) * np.sin(np.pi * t / .9) * .3; [put(y, r.uniform(0, .65), drop(r), r.uniform(.2, .6)) for _ in range(14)]; return y
def hiccup(r): y = np.zeros(int(1.5 * SR)); [put(y, a, drop(r), g) for a, g in zip(np.sort(r.uniform(0, .6, 12)), r.uniform(.2, .6, 12))]; t = time(.2); [put(y, a, np.sin(2 * np.pi * np.cumsum(f + 1900 * t) / SR) * np.exp(-t * 14)) for a, f in ((.65, 300), (1.05, 380))]; return y
def climb(r): y = np.zeros(int(1.7 * SR)); [put(y, .1 + i * .24, click(r, 1500 + 130 * i, 60, .2), .6) for i in range(6)]; return y
def slide(r): t = time(2.0); f = np.linspace(420, 1500, len(t)) ; return np.sin(2 * np.pi * np.cumsum(f[::-1]) / SR) * np.sin(np.pi * t / 2) * .35 + band(noise(r, 2.0), 900, 4200) * np.sin(np.pi * t / 2) * .28
def wings(r): t = time(1.8); f = 92 + 14 * np.sin(2 * np.pi * 1.4 * t); ph = 2 * np.pi * np.cumsum(f) / SR; return (np.tanh(3 * np.sin(ph)) * .4 + np.sin(4 * ph) * .15) * np.sin(np.pi * t / 1.8) ** .7
def tin(r): y = np.zeros(int(1.0 * SR)); put(y, 0, click(r, 1900, 60, .2)); t = time(.9); put(y, .06, partials(t, 930, ((1, .4, 7), (2.3, .3, 9), (4.1, .2, 12)))); return y
def tune(notes, step): y = np.zeros(int((len(notes) * step + 1.2) * SR)); [put(y, i * step, marimba(hz(n), .6)) for i, n in enumerate(notes)]; return y
def solve(r): return room(r, tune(("G4", "C5", "E5", "G5"), .10), .8, .25)
def bloom(r): y = np.zeros(int(2.4 * SR)); [put(y, i * .09, partials(time(1.4), hz(n), ((1, .5, 3), (2, .2, 5), (3.01, .1, 7)))) for i, n in enumerate(("C5", "E5", "G5", "B5", "D6", "E6", "G6"))]; return room(r, y, 1.4, .4)
def poof(r): t = time(1.3); y = low(noise(r, 1.3), 900) * np.exp(-t * 7) * 2 + band(noise(r, 1.3), 2000, 8000) * np.exp(-t * 4) * .15; put(y, 0, knock(r, 80, 12)); return y
def sparkle(r): y = np.zeros(int(3.2 * SR)); [put(y, a, partials(time(1.2), hz(n), ((1, .4, 4), (2.76, .1, 8)))) for a, n in zip(np.linspace(0, 1.5, 13), "C5 E5 G5 C6 B5 G5 E5 G5 C6 E6 G6 E6 C7".split())]; return room(r, y, 1.6, .45)
def pickup(r): y = np.zeros(int(.9 * SR)); put(y, 0, marimba(hz("E5"), .7)); put(y, .09, marimba(hz("B5"), .7)); return y
def paper(r): t = time(.45); return band(noise(r, .45), 1500, 9000) * (np.exp(-t * 16) + .7 * np.exp(-((t - .22) / .05) ** 2))


LOOPS = {"kitchen_bed": (bed, -20), "kitchen_theme": (theme, -21), "room": (room_tone, -36), "garden": (garden, -30)}
SOUNDS = {f.__name__: f for f in (scale_put, scale_take, jar, card, card_back, robot, bump, lost, happy, mirror, cork, drop, pour, hiccup, climb, slide, wings, tin, solve, bloom, poof, sparkle, pickup, paper)}


def make(name):
    r = seed(name)
    if name in LOOPS:
        f, rms = LOOPS[name]; x = f(r); x = x - x.mean(0); x *= 10 ** (rms / 20) / np.sqrt((x ** 2).mean()); x = np.tanh(x / .8) * .8; path = OUT / f"{name}.ogg"
    else:
        x = np.asarray(SOUNDS[name](r), float); k = np.nonzero(np.abs(x) > np.abs(x).max() * .002)[0][-1]; x = x[:min(len(x), k + SR // 10)]; f = min(len(x) // 4, SR // 20); x[-f:] *= np.linspace(1, 0, f); x = x / np.abs(x).max() * .8; path = OUT / "Sfx" / f"{name}.ogg"
    with sf.SoundFile(path, "w", SR, x.shape[1] if x.ndim == 2 else 1, format="OGG", subtype="VORBIS", compression_level=.45) as f:
        for i in range(0, len(x), SR): f.write(x[i:i + SR])      # 한 번에 쓰면 libsndfile Vorbis가 죽는다.
    y, _ = sf.read(path); jumps = np.abs(np.diff(np.concatenate([y[-3:], y[:3]]), axis=0)).max() if name in LOOPS else 0
    return f"{name} {len(y) / SR:.1f}초 RMS {20 * np.log10(np.sqrt((y ** 2).mean())):.0f}dB 최대 {np.abs(y).max():.2f} 이음매 {jumps:.3f}"


if __name__ == "__main__":
    OUT = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).parents[2] / "unity/Assets/_Project/Maps/Kitchen/Audio"); (OUT / "Sfx").mkdir(parents=True, exist_ok=True)
    with ProcessPoolExecutor(6) as pool: print("\n".join(pool.map(make, sys.argv[2:] or [*LOOPS, *SOUNDS])))
