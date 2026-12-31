#!/usr/bin/env python3
"""맵 1의 배경음악과 빗소리를 합성한다. 외부 음원을 쓰지 않는다.

  python tools/audio/make_music.py [출력 폴더 [bed theme tick rain]]      (numpy, scipy, soundfile 필요)

두 층의 길이와 화음이 같아서 게임이 함께 재생하며 섞을 수 있다.
  mansion_bed    낮은 현과 드문 피아노. 처음부터 들린다.
  mansion_theme  오르골. 시계가 풀린 뒤 서서히 들어온다.
  mansion_tick   시계 초침. P6을 푼 뒤에만 들린다.
주제 선율 솔-미-도-레-솔은 P3에서 태엽 새가 부르는 노래다.
"""
import sys
from pathlib import Path
import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt, sosfiltfilt

SR = 44100
BEAT = 60 / 66
BARS, BAR = 28, 3 * BEAT          # 느린 왈츠
LENGTH = round(BARS * BAR * SR)
RNG = np.random.default_rng(1159)
NOTE = {n: i for i, n in enumerate(["C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B"])}


def hz(name):
    return 440 * 2 ** ((NOTE[name[:-1]] + 12 * (int(name[-1]) + 1) - 69) / 12)


class Track:
    """끝을 넘는 소리는 앞으로 돌려 이음매 없이 반복되게 한다."""
    def __init__(self): self.x = np.zeros((LENGTH, 2))

    def add(self, start, mono, gain=1.0, pan=0.0):
        i = (round(start * SR) + np.arange(len(mono))) % LENGTH
        a = (pan + 1) * np.pi / 4
        np.add.at(self.x, i, mono[:, None] * gain * np.array([np.cos(a), np.sin(a)]))


def reverb(x, seconds, wet, dark):
    n = int(seconds * 1.4 * SR)
    t = np.arange(n) / SR
    ir = RNG.standard_normal((n, 2)) * (10 ** (-3 * t / seconds))[:, None]
    ir[:int(0.018 * SR)] = 0
    ir = sosfilt(butter(2, [160, dark], "band", fs=SR, output="sos"), ir, axis=0)
    ir /= np.sqrt((ir ** 2).sum(0))
    doubled = np.vstack([x, x])                       # 반복 구간의 잔향을 처음에 이어 준다.
    out = np.stack([fftconvolve(doubled[:, c], ir[:, c])[LENGTH:2 * LENGTH] for c in (0, 1)], 1)
    return x * (1 - wet * 0.5) + out * wet


def musicbox(f, vel):
    t = np.arange(int(3.2 * SR)) / SR
    y = sum(a * np.exp(-t * d) * np.sin(2 * np.pi * f * r * t)
            for r, a, d in ((1, 1, 1.5), (2.0, .22, 2.6), (3.01, .12, 4), (6.27, .10, 9), (9.8, .03, 18)))
    pluck = RNG.standard_normal(len(t)) * np.exp(-t * 500) * .10
    return (y + pluck) * np.minimum(1, t / .0015) * vel


def piano(f, vel):
    t = np.arange(int(6 * SR)) / SR
    y = np.zeros_like(t)
    for k in range(1, 11):
        fk = f * k * np.sqrt(1 + .0004 * k * k)
        if fk > 6000: break
        for det in (-.25, .3):                        # 현 두 줄의 미세한 어긋남
            y += np.sin(2 * np.pi * (fk + det * .4) * t + k) * np.exp(-t * (.55 + .32 * k)) / k ** (1.9 - .3 * vel)
    felt = sosfilt(butter(2, 500, fs=SR, output="sos"), RNG.standard_normal(len(t))) * np.exp(-t * 60) * .12
    return (y * .5 + felt) * np.minimum(1, t / .006) * vel


def strings(f, seconds, vel):
    n = int((seconds + 2.4) * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for _ in range(5):                                # 여러 연주자가 조금씩 다르게 켠다.
        rate, depth = RNG.uniform(4.2, 5.4), RNG.uniform(.0015, .003)
        drift = f * 2 ** (RNG.normal(0, 5) / 1200)
        phase = 2 * np.pi * drift * (t - depth / (2 * np.pi * rate) * np.cos(2 * np.pi * rate * t + RNG.uniform(0, 6)))
        for k in range(1, 13):
            if drift * k > 5000: break
            y += np.sin(k * phase + RNG.uniform(0, 6)) / k ** 1.5
    y = sosfilt(butter(2, min(1600, f * 5), fs=SR, output="sos"), y)
    env = np.clip(t / 1.6, 0, 1) * np.clip((seconds + 2.4 - t) / 2.4, 0, 1)
    return y * np.sin(env * np.pi / 2) ** 2 * vel * .2


def tick(high):
    t = np.arange(int(.12 * SR)) / SR
    f = 2350 if high else 1750
    y = np.sin(2 * np.pi * f * t) * np.exp(-t * 95) + .5 * np.sin(2 * np.pi * f * 2.6 * t) * np.exp(-t * 170)
    return y + RNG.standard_normal(len(t)) * np.exp(-t * 420) * .5


# 가단조. 불안하게 시작해 다장조에서 잠깐 따뜻해지고 다시 물음으로 돌아온다.
CHORDS = [("A2", "E3 C4 E4"), ("A2", "E3 B3 E4"), ("F2", "F3 A3 E4"), ("F2", "F3 C4 D4"),
          ("D2", "F3 A3 D4"), ("D2", "F3 C4 E4"), ("E2", "E3 B3 D4"), ("E2", "E3 G#3 D4"),
          ("A2", "E3 C4 G4"), ("G2", "D3 B3 G4"), ("F2", "F3 A3 G4"), ("C2", "E3 G3 E4"),
          ("D2", "F3 A3 F4"), ("A2", "E3 A3 E4"), ("B1", "F3 A3 D4"), ("E2", "E3 G#3 B3"),
          ("C2", "E3 G3 C4"), ("C2", "E3 B3 D4"), ("F2", "F3 A3 C4"), ("G2", "D3 G3 B3"),
          ("C2", "E3 G3 G4"), ("A2", "E3 C4 E4"), ("D2", "F3 A3 C4"), ("G2", "F3 B3 D4"),
          ("F2", "F3 A3 E4"), ("D2", "F3 A3 D4"), ("E2", "E3 A3 B3"), ("E2", "E3 G#3 B3")]

# (마디, 박, 음, 길이는 자연 감쇠) 첫 네 음과 돌아오는 솔이 태엽 새의 노래다.
CALL = [(0, 0, "G5"), (0, 1, "E5"), (0, 2, "C5"), (1, 0, "D5"), (1, 2, "G5")]
MELODY = [(b + s, q, n) for s in (0, 8, 16, 20) for b, q, n in CALL] + [
    (2, 1, "A5"), (3, 0, "E5"), (3, 2, "D5"), (4, 1, "F5"), (5, 0, "E5"), (5, 1.5, "C5"), (6, 0, "B4"), (7, 0, "G#4"), (7, 2, "B4"),
    (10, 1, "A5"), (11, 0, "G5"), (11, 1.5, "E5"), (12, 0, "F5"), (12, 1.5, "A5"), (13, 0, "E5"), (14, 0, "D5"), (14, 1, "F5"), (15, 0, "E5"), (15, 1.5, "B4"),
    (18, 0, "A5"), (18, 1, "C6"), (19, 0, "B5"), (19, 1.5, "G5"), (22, 0, "F5"), (22, 1, "A5"), (22, 2, "C6"), (23, 0, "B5"), (23, 2, "D5"),
    (24, 0, "E5"), (24, 1.5, "C5"), (25, 0, "D5"), (25, 2, "A4"), (26, 0, "B4"), (27, 1, "E5")]


def bed():
    s = Track()
    for b, (low, high) in enumerate(CHORDS):
        swell = .8 + .35 * np.sin(np.pi * b / BARS) ** 2
        s.add(b * BAR, strings(hz(low), BAR, 1.15 * swell), pan=.1)
        for i, n in enumerate(high.split()):
            s.add(b * BAR + .05 * i, strings(hz(n), BAR, .55 * swell), pan=(-.55, .5, -.1)[i])
    p = Track()
    for b in range(0, BARS, 2):                       # 피아노는 두 마디에 한 번만 울려 빈 공간을 남긴다.
        low, high = CHORDS[b]
        p.add(b * BAR, piano(hz(low), .55), pan=-.15)
        for i, n in enumerate(high.split()):
            p.add(b * BAR + (1 + i * .5) * BEAT + RNG.normal(0, .012), piano(hz(n), .26 + .05 * (i == 2)), pan=.15 * i)
    return reverb(s.x * .5, 3.4, .55, 3200) + reverb(p.x * .55, 3.0, .45, 4200)


def theme():
    m = Track()
    for b, q, n in MELODY:
        human = RNG.normal(0, .014)
        m.add(b * BAR + q * BEAT + human, musicbox(hz(n), .5 + .12 * (q == 0)), pan=.18)
        if q == 0: m.add(b * BAR + human + .006, musicbox(hz(n[:-1] + str(int(n[-1]) - 1)), .2), pan=-.2)
    for b, (_, high) in enumerate(CHORDS):            # 옅은 분산화음
        for i, n in enumerate(high.split()):
            m.add(b * BAR + (i + .5) * BEAT + RNG.normal(0, .01), musicbox(hz(n), .13), pan=(-.4, 0, .4)[i])
    return reverb(m.x * .5, 2.6, .5, 6500)


def ticking():
    """시계 초침. 마지막 1분이 흐른 뒤에만 들린다."""
    k = Track()
    for i in range(BARS * 3): k.add(i * BEAT, tick(i % 2 == 0), .055 + .02 * (i % 3 == 0), pan=-.35)
    return reverb(k.x, 1.2, .3, 5000)


def rain():
    """유리창 너머로 들리는 비. 넓은 물소리, 가까운 빗방울, 느린 바람을 섞는다."""
    n = 40 * SR
    def noise(lo, hi):
        spectrum = np.fft.rfft(RNG.standard_normal((n, 2)), axis=0)
        f = np.fft.rfftfreq(n, 1 / SR)[:, None]
        return np.fft.irfft(spectrum / (1 + (lo / np.maximum(f, 1)) ** 4) / (1 + (f / hi) ** 3), n, axis=0)   # 주기 신호라 이음매가 없다.
    unit = lambda x: x / x.std()
    t = np.arange(n)[:, None] / n * 2 * np.pi
    wash = unit(noise(250, 2600)) * (.8 + .12 * np.sin(3 * t) + .08 * np.sin(7 * t + 1))
    wind = unit(noise(70, 260)) * (.45 + .35 * np.sin(2 * t + 2) + .2 * np.sin(5 * t))
    drops = np.zeros((n, 2))
    for _ in range(1500):
        d = np.arange(int(.05 * SR)) / SR
        f = RNG.uniform(900, 3800)
        y = np.sin(2 * np.pi * f * d * (1 + 1.5 * d)) * np.exp(-d * RNG.uniform(90, 260)) * RNG.pareto(3) * .5
        a = RNG.uniform(.1, 1.45)
        drops[(RNG.integers(n) + np.arange(len(d))) % n] += y[:, None] * [np.cos(a), np.sin(a)]
    return wash * .10 + wind * .07 + drops * .22


def save(path, x, peak_db, rms_db=None):
    x = x - x.mean(0)
    if rms_db is not None: x *= 10 ** (rms_db / 20) / np.sqrt((x ** 2).mean())
    limit = 10 ** (peak_db / 20)
    if np.abs(x).max() > limit: x = np.tanh(x / limit) * limit
    with sf.SoundFile(path, "w", SR, 2, format="OGG", subtype="VORBIS", compression_level=.45) as f:
        for i in range(0, len(x), SR): f.write(x[i:i + SR])      # 한 번에 쓰면 libsndfile Vorbis가 죽는다.
    print(f"{path.name}: {len(x) / SR:.1f}초, RMS {20 * np.log10(np.sqrt((x ** 2).mean())):.1f}dB, 최대 {np.abs(x).max():.2f}, {path.stat().st_size // 1024}KB")


if __name__ == "__main__":
    out = Path(sys.argv[1] if len(sys.argv) > 1 else Path(__file__).parents[2] / "unity/Assets/_Project/Maps/Mansion/Audio")
    out.mkdir(parents=True, exist_ok=True)
    only = sys.argv[2:]                               # 이름을 적으면 그것만 다시 만든다.
    def want(n): return not only or n in only
    if want("bed"): save(out / "mansion_bed.ogg", bed(), -2, -21)
    if want("theme"): save(out / "mansion_theme.ogg", theme(), -2, -23)
    if want("tick"): save(out / "mansion_tick.ogg", ticking(), -3, -34)
    if want("rain"): save(out / "rain.ogg", rain(), -3, -27)
