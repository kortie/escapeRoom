#!/usr/bin/env python3
"""맵 3의 배경음악, 주변 소리, 효과음을 합성한다. 외부 음원을 쓰지 않는다.

  python tools/audio/make_newyear.py [출력 폴더 [이름 ...]]      (numpy, scipy, soundfile 필요)

  newyear_bed    굿거리 장단의 장구와 가야금. 처음부터 들린다.
  newyear_theme  단소와 눈송이 같은 종소리. 떡국을 완성한 뒤 들어온다. 두 층은 길이와 음계가 같다.
음계는 도 레 미 솔 라다. 까치와 종이 쓰는 음(솔 도 레 미)도 여기서 골라 배경음악과 어긋나지 않는다.
"""
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
import numpy as np
import soundfile as sf
sys.path.insert(0, str(Path(__file__).parent))
import make_kitchen as mk
import make_sfx as ms
from make_kitchen import Loop, hz, marimba, pluck, shaker, smooth
from make_sfx import SR, band, click, knock, low, noise, partials, put, room, seed, time

STEP = 60 / 78 / 3                                                      # 셋잇단 하나. 한 마디는 12개다.
BARS, BAR = 24, 12 * STEP
mk.N = round(BARS * BAR * SR)                                            # Loop의 길이
NOTES = {"G": 783.99, "C": 1046.5, "D": 1174.66, "E": 1318.51}

# 마디마다 바탕음과 가야금이 짚는 음
CHORDS = [c.split() for c in ["C3 G3 C4 E4", "A2 E3 A3 C4", "D3 A3 D4 E4", "G2 D3 G3 D4", "C3 G3 C4 E4", "A2 E3 A3 E4", "D3 G3 A3 D4", "C3 G3 C4 G4"] +
          ["A2 E3 A3 C4", "A2 E3 G3 C4", "D3 A3 D4 G4", "G2 D3 G3 D4", "A2 E3 A3 C4", "C3 G3 C4 E4", "D3 A3 D4 E4", "G2 D3 G3 D4"] + ["C3 G3 C4 E4", "A2 E3 A3 C4", "D3 A3 D4 E4", "G2 D3 G3 D4", "C3 G3 C4 E4", "A2 E3 A3 E4", "D3 G3 A3 D4", "C3 G3 C4 G4"]]
# (마디, 자리, 음, 길이)
A = [(0, 0, "E5", 3), (0, 3, "G5", 2), (0, 5, "E5", 1), (0, 6, "D5", 3), (0, 9, "C5", 3), (1, 0, "A4", 2), (1, 2, "C5", 1), (1, 3, "D5", 3), (1, 6, "E5", 5),
     (2, 0, "D5", 2), (2, 2, "E5", 1), (2, 3, "G5", 3), (2, 6, "A5", 3), (2, 9, "G5", 2), (2, 11, "E5", 1), (3, 0, "D5", 9)]
END1 = [(4, 0, "E5", 2), (4, 2, "G5", 1), (4, 3, "A5", 3), (4, 6, "G5", 3), (4, 9, "E5", 3), (5, 0, "C5", 2), (5, 2, "D5", 1), (5, 3, "E5", 3), (5, 6, "A4", 5), (6, 0, "D5", 3), (6, 3, "E5", 2), (6, 5, "D5", 1), (6, 6, "A4", 3), (6, 9, "D5", 3), (7, 0, "C5", 9)]
END2 = END1[:9] + [(6, 0, "G5", 3), (6, 3, "E5", 2), (6, 5, "D5", 1), (6, 6, "E5", 3), (6, 9, "D5", 3), (7, 0, "C5", 10)]
MID = [(0, 0, "A5", 5), (0, 6, "G5", 2), (0, 8, "A5", 1), (0, 9, "C6", 3), (1, 0, "A5", 3), (1, 3, "G5", 3), (1, 6, "E5", 5), (2, 0, "G5", 3), (2, 3, "A5", 2), (2, 5, "G5", 1), (2, 6, "E5", 3), (2, 9, "D5", 3), (3, 0, "G5", 9),
       (4, 0, "A5", 3), (4, 3, "C6", 3), (4, 6, "D6", 3), (4, 9, "C6", 3), (5, 0, "A5", 2), (5, 2, "G5", 1), (5, 3, "E5", 3), (5, 6, "G5", 5), (6, 0, "A5", 3), (6, 3, "G5", 2), (6, 5, "E5", 1), (6, 6, "D5", 3), (6, 9, "E5", 3), (7, 0, "D5", 9)]
MELODY = [(b + o, q, n, d) for o, part in ((0, A + END1), (8, MID), (16, A + END2)) for b, q, n, d in part]


def deong(r, v): t = time(.7); return (np.sin(2 * np.pi * np.cumsum(84 + 34 * np.exp(-t * 26)) / SR) * np.exp(-t * 7) + low(noise(r, .7), 500) * np.exp(-t * 40)) * v      # 북편
def deok(r, v): t = time(.22); return (partials(t, 410, ((1, .6, 26), (1.59, .4, 34), (2.3, .3, 44))) + band(noise(r, .22), 1500, 6000) * np.exp(-t * 60) * .5) * v           # 채편
def danso(r, f, s, v):
    """처음에 살짝 끌어올리고 길게 끌면 떠는 대나무 피리."""
    t = time(s); wob = 1 + .011 * np.sin(2 * np.pi * 5.1 * t) * np.clip((t - .28) / .3, 0, 1); ph = 2 * np.pi * np.cumsum(f * wob * (1 - .045 * np.exp(-t * 20))) / SR; e = np.minimum(1, t / .05) * np.minimum(1, (s - t) / .09) * (1 - .25 * t / s)
    return (np.sin(ph) + .16 * np.sin(2 * ph) + .07 * np.sin(3 * ph) + band(r.standard_normal(len(t)), f * .9, f * 3) * .13) * e * v
def snowbell(f, v, s=1.8): t = time(s); return partials(t, f, ((1, 1, 3.2), (2.76, .28, 6), (5.4, .10, 12))) * np.minimum(1, t / .002) * v


def bed(r):
    s, k = Loop(), Loop()
    for b, (root, *top) in enumerate(CHORDS):
        for q, n, v in ((0, root, .62), (2, top[1], .26), (3, top[0], .34), (5, top[1], .24), (6, top[2], .36), (8, top[1], .24), (9, top[0], .32), (11, top[2] if b % 2 else top[1], .24)):
            s.add(b * BAR + q * STEP + r.normal(0, .004), pluck(r, hz(n), 1.5 if q == 0 else 1.0, 2600, .35), v, -.25 + .04 * q)
        for q, v in ((0, .30), (6, .14), (7, .16)): k.add(b * BAR + q * STEP, deong(r, v), 1, -.15)
        for q, v in ((3, .10), (5, .06), (9, .10), (11, .07)) + (((10, .05),) if b % 4 == 3 else ()): k.add(b * BAR + q * STEP + r.normal(0, .003), deok(r, v), 1, .3)
        for q in range(0, 12, 3): k.add(b * BAR + q * STEP, shaker(r, .028), 1, .55)
    return s.wet(r, 1.5, .32, 5200) + k.wet(r, 1.0, .22, 6000)


def theme(r):
    w, m = Loop(), Loop()
    for b, q, n, d in MELODY:
        t = b * BAR + q * STEP + r.normal(0, .005); w.add(t, danso(r, hz(n), max(.2, d * STEP * .97), .30), 1, .12)
        if q % 3 == 0: m.add(t + .004, snowbell(hz(n) * 2, .055), 1, -.35)
    for b, (_, *top) in enumerate(CHORDS):
        for i, q in enumerate((2, 5, 8, 11)): m.add(b * BAR + q * STEP, snowbell(hz(top[i % 3]) * 4, .032), 1, .5 if i % 2 else -.5)
    return w.wet(r, 1.9, .42, 5200) + m.wet(r, 2.2, .45, 8000)


def room_tone(r):
    """따뜻한 방. 문밖의 바람과 화로 안에서 튀는 숯 소리."""
    n = 32 * SR; t = np.arange(n)[:, None] / n * 2 * np.pi; x = smooth(r, n, 70, 480) * .030 * (.8 + .2 * np.sin(2 * t))
    for _ in range(46): y = click(r, r.uniform(1400, 3600), 260, .05) * r.uniform(.01, .05); p = r.uniform(.2, .8); np.add.at(x, (r.integers(n) + np.arange(len(y))) % n, y[:, None] * [1 - p, p])
    return x


def yard(r):
    """눈 내린 밤 마당. 낮은 바람, 모닥불, 멀리서 가끔 울리는 풍경."""
    n = 40 * SR; t = np.arange(n)[:, None] / n * 2 * np.pi; x = smooth(r, n, 120, 700) * .030 * (.7 + .3 * np.sin(2 * t + 1)) + smooth(r, n, 1200, 4000) * .004 * (.6 + .4 * np.sin(3 * t))
    for _ in range(90): y = click(r, r.uniform(900, 3000), 220, .06) * r.uniform(.01, .06); p = r.uniform(.4, .9); np.add.at(x, (r.integers(n) + np.arange(len(y))) % n, y[:, None] * [1 - p, p])
    for _ in range(9): y = low(snowbell(r.choice([1568, 2093, 2349, 2637]), .035, 2.6), 5200); p = r.uniform(.1, .5); np.add.at(x, (r.integers(n) + np.arange(len(y))) % n, y[:, None] * [1 - p, p])
    return x


def seq(s, *parts):
    y = np.zeros(int(s * SR)); [put(y, *p) for p in parts]; return y
def doll(r): return seq(.5, (0, knock(r, 340, 46, .2)), (.09, knock(r, 420, 60, .15), .6))
def bowl(r): return seq(.8, (0, partials(time(.7), 1180, ((1, .6, 9), (2.4, .3, 14), (4.2, .12, 22)))), (0, knock(r, 300, 60, .12), .5))
def plop(r): t = time(.3); return seq(.4, (0, np.sin(2 * np.pi * np.cumsum(300 + 1900 * t) / SR) * np.exp(-t * 20)), (.02, band(noise(r, .2), 500, 2600) * np.exp(-time(.2) * 24), .35))
def burp(r): t = time(.75); f = 92 + 24 * np.sin(np.pi * t / .75) + 9 * np.sin(2 * np.pi * 13 * t); return low(np.tanh(3 * np.sin(2 * np.pi * np.cumsum(f) / SR)) * (1 + .5 * np.sin(2 * np.pi * 27 * t)), 760) * np.sin(np.pi * t / .75) ** .6
def dial(r): return seq(.3, (0, click(r, 1500, 80, .2)), (.03, knock(r, 260, 60, .15), .6))
def stuck(r): return seq(.7, *((i * .11, click(r, 780 + 90 * (i % 2), 50, .2), 1 - .2 * i) for i in range(4)), (.02, knock(r, 120, 24, .3), .8))
def fuse(r): t = time(1.3); return band(noise(r, 1.3) * (.35 + (r.random(len(t)) > .9985).astype(float) * 9), 2200, 9000) * np.minimum(1, t / .05) * np.minimum(1, (1.3 - t) / .3)
def fizzle(r): t = time(.9); return band(noise(r, .9), 1200, 6000) * np.exp(-t * 5) * .5 + np.sin(2 * np.pi * np.cumsum(700 * np.exp(-t * 3)) / SR) * np.exp(-t * 6) * .4
def bigbell(r):
    """커다란 범종. 두 음이 겹쳐 천천히 일렁인다."""
    t = time(8.); y = partials(t, 108, ((1, 1, .28), (1.013, .8, .28), (2.02, .5, .55), (2.74, .45, .8), (4.07, .28, 1.4), (5.5, .16, 2.4), (7.3, .08, 4))) * np.minimum(1, t / .003); put(y, 0, knock(r, 70, 14, .5), .9); return room(r, y, 2.6, .35, 3500)
def snore(r):
    t = time(2.4); part = lambda a, s: np.clip(np.sin(np.pi * np.clip((t - a) / s, 0, 1)), 0, 1); return low(noise(r, 2.4), 520) * part(0, 1.1) * (1 + .8 * np.sin(2 * np.pi * 24 * t)) + np.sin(2 * np.pi * np.cumsum(620 - 170 * t) / SR) * part(1.3, .9) * .16
def baa(r):
    t = time(.95); f = 330 * (1 + .05 * np.sin(2 * np.pi * 8.5 * t)) * (1 - .10 * t); ph = 2 * np.pi * np.cumsum(f) / SR; x = sum(np.sin(k * ph) / k for k in range(1, 15)); x = band(x, 620, 1150) * 1.1 + band(x, 1700, 2700) * .8 + low(x, 420) * .3
    return room(r, x * np.minimum(1, t / .05) * np.minimum(1, (.95 - t) / .25) * (1 - .35 * (np.sin(2 * np.pi * 8.5 * t) > 0)), .5, .15)
def flutter(r): return seq(1.2, *((i * .085 + .02 * (i % 2), band(noise(r, .08), 350, 2600) * np.sin(np.pi * time(.08) / .08) ** 2, .9 - .06 * i) for i in range(12)))
def door_slide(r): t = time(1.0); return seq(1.4, (0, band(noise(r, 1.0), 240, 1900) * np.sin(np.pi * t) ** .5 * (.7 + .3 * np.sin(2 * np.pi * 15 * t)) * .6), (.95, knock(r, 150, 26, .3), 1.1))
def gate(r): return room(r, seq(2.6, (0, ms.unlock(r)[:SR], .8), (.5, ms.creak(r), .7), (1.9, knock(r, 80, 12, .6), .8)), 1.0, .3)
def fireworks(r):
    y = np.zeros(int(7.5 * SR))
    for at, big in ((0, 1), (1.1, .7), (1.9, .9), (2.9, .7), (3.6, 1), (4.4, .8)):
        t = time(.55); put(y, at, np.sin(2 * np.pi * np.cumsum(900 + 1500 * t) / SR) * np.sin(np.pi * t / .55) * .10 * big); b = time(1.6); put(y, at + .5, low(noise(r, 1.6), 420) * np.exp(-b * 5) * 2.6 * big + np.sin(2 * np.pi * 62 * b) * np.exp(-b * 7) * .8 * big)
        put(y, at + .75, band(noise(r, 1.4) * (r.random(int(1.4 * SR)) > .995) * 6, 1800, 8000) * np.exp(-time(1.4) * 2.4), .55 * big)
    return room(r, y, 1.8, .35, 4500)
def tune(notes, step): return seq(len(notes) * step + 1.6, *((i * step, marimba(hz(n), .5) + snowbell(hz(n) * 2, .22, 1.1)) for i, n in enumerate(notes)))
def solve(r): return room(r, tune(("G4", "C5", "D5", "E5", "G5"), .10), 1.0, .28)
def pickup(r): return tune(("E5", "A5"), .09)
def coins(r): return seq(1.3, *((a, partials(time(.7), f, ((1, .5, 9), (1.52, .4, 12), (2.7, .25, 18)))) for a, f in ((0, 2300), (.09, 2680), (.16, 2120), (.27, 2900), (.36, 2450))), (.1, band(noise(r, .3), 900, 4000) * np.exp(-time(.3) * 14), .2))
def pour(r): t = time(1.0); return seq(1.2, (0, band(noise(r, 1.0), 350, 2200) * np.sin(np.pi * t) * .45), *((a, plop(r), .35) for a in r.uniform(0, .7, 10)))


LOOPS = {"newyear_bed": (bed, -21), "newyear_theme": (theme, -22), "room": (room_tone, -37), "yard": (yard, -33)}
SOUNDS = {**{f.__name__: f for f in (doll, bowl, plop, pour, burp, dial, stuck, fuse, fizzle, bigbell, snore, solve, baa, flutter, gate, fireworks, pickup, coins)}, "slide": door_slide,
          **{f"chime_{n}": (lambda r, f=f: ms.chime(r, f)) for n, f in NOTES.items()}, **{f"bird_{n}": (lambda r, f=f: ms.bird(r, f)) for n, f in NOTES.items()}}


if __name__ == "__main__":
    mk.LOOPS, mk.SOUNDS = LOOPS, SOUNDS                                  # 저장과 크기 맞추기는 맵 2의 make를 같이 쓴다.
    mk.OUT = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).parents[2] / "unity/Assets/_Project/Maps/NewYear/Audio"); (mk.OUT / "Sfx").mkdir(parents=True, exist_ok=True)
    import multiprocessing
    with ProcessPoolExecutor(6, mp_context=multiprocessing.get_context("fork")) as pool: print("\n".join(pool.map(mk.make, sys.argv[2:] or [*LOOPS, *SOUNDS])))
