#!/usr/bin/env python3
"""자막 음성을 만든다. 폰에서 합성하지 않고 미리 만들어 넣으므로 오프라인에서도 같은 목소리가 난다.

  python tools/audio/make_voice.py [맵 이름, 기본 Mansion] [--voice M5] [--pitch 1.0] [--redo] [--check]     (pip: supertonic soundfile scipy, --check에는 faster-whisper)

글 목록 lines/<맵>.json은 Unity가 맵을 만들 때 저장한다. 이미 있는 파일은 건너뛰고, 목록에 없는 파일은 지운다.
목소리는 맵마다 다르다(VOICES). 바꾼 뒤에는 --redo로 전부 다시 만든다.
--check는 만든 음성을 받아써 원문과 비교한다.
"""
import argparse, json, re, sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

HERE = Path(__file__).resolve().parent
MAPS = HERE.parents[1] / "unity/Assets/_Project/Maps"
RATE, STEPS, SPEED = 44100, 12, 1.0
# 맵마다 목소리와 높이. 어린이 목소리는 제공되지 않아, 높은 목소리를 느리게 읽힌 뒤 빠르게 재생해 만든다.
# 목소리의 높이와 울림이 함께 올라가 작은 체구에서 나는 소리가 된다. 길이는 그대로다.
VOICES = {"Mansion": ("M5", 1.0), "Kitchen": ("F2", 1.22), "NewYear": ("F2", 1.22)}
HOURS = "영 한 두 세 네 다섯 여섯 일곱 여덟 아홉 열 열한 열두".split()
DIGIT = " 일 이 삼 사 오 육 칠 팔 구".split(" ")


def number(n): return (("" if n < 20 else DIGIT[n // 10]) + "십" if n >= 10 else "") + (DIGIT[n % 10] if n % 10 else "") or "영"


def spoken(text):
    """숫자를 읽는 대로 바꾸고 소리 나지 않는 기호를 뺀다."""
    text = re.sub(r"(\d+)시", lambda m: HOURS[int(m[1])] + " 시", text)
    text = re.sub(r"(\d+)분", lambda m: number(int(m[1])) + " 분", text)
    text = re.sub(r"(\d+)(?= ?(년|개|단계))", lambda m: number(int(m[1])) + " ", text)
    text = re.sub(r"\d+", lambda m: number(int(m[0])) if int(m[0]) < 100 else m[0], text)
    text = re.sub(r"^[…\s]+", "", text)
    return re.sub(r"\s+", " ", re.sub(r"[()'‘’\"“”]", "", text).replace("…", ", ")).strip()


def make(job):
    import numpy as np, soundfile as sf
    from supertonic import TTS
    from fractions import Fraction
    from scipy.signal import resample_poly
    lines, voice, pitch, out = job; ratio = Fraction(pitch).limit_denominator(100)
    tts = TTS(intra_op_num_threads=5, inter_op_num_threads=1); style = tts.get_voice_style(voice_name=voice)
    for line in lines:
        x, _ = tts.synthesize(spoken(line["text"]), voice_style=style, lang="ko", total_steps=STEPS, speed=SPEED / pitch, silence_duration=.25)
        x = resample_poly(np.asarray(x, float).squeeze(), ratio.denominator, ratio.numerator)
        loud = np.flatnonzero(np.abs(x) > .012); x = x[max(0, loud[0] - int(.04 * RATE)):loud[-1] + int(.16 * RATE)]    # 앞뒤 빈 소리를 줄인다.
        active = x[np.abs(x) > .02]; x = np.tanh(x * 10 ** (-19 / 20) / np.sqrt((active ** 2).mean()) / .9) * .9           # 줄마다 크기를 맞춘다.
        n = int(.02 * RATE); x[:n] *= np.linspace(0, 1, n); x[-n:] *= np.linspace(1, 0, n)
        sf.write(out / f"{line['file']}.ogg", x, RATE, format="OGG", subtype="VORBIS", compression_level=.4)
    return len(lines)


def check(lines, out):
    from difflib import SequenceMatcher
    import soundfile as sf
    from faster_whisper import WhisperModel
    from scipy.signal import resample_poly
    model = WhisperModel("small", device="cpu", compute_type="int8", cpu_threads=6); bare = lambda t: re.sub(r"[^가-힣0-9]", "", t); worst = []
    for line in lines:
        x = resample_poly(sf.read(out / f"{line['file']}.ogg")[0], 160, 441).astype("float32")    # 44.1kHz → 16kHz
        heard = "".join(s.text for s in model.transcribe(x, language="ko", beam_size=3)[0])
        a, b = bare(spoken(line["text"])), bare(spoken(heard)); worst.append((SequenceMatcher(None, a, b, False).ratio(), line["text"], heard.strip()))
    worst.sort(); print(f"받아쓰기 일치 평균 {sum(w[0] for w in worst) / len(worst):.3f}")
    for ratio, text, heard in worst: print(f"  {ratio:.2f}  {text}\n        → {heard}") if ratio < .9 else None


if __name__ == "__main__":
    p = argparse.ArgumentParser(); p.add_argument("map", nargs="?", default="Mansion"); p.add_argument("--voice"); p.add_argument("--pitch", type=float); p.add_argument("--redo", action="store_true", help="있는 파일도 다시 만든다"); p.add_argument("--check", action="store_true"); p.add_argument("--out", type=Path); p.add_argument("--limit", type=int); p.add_argument("--jobs", type=int, default=4, help="동시 프로세스 수. 하나가 스레드 5개를 쓴다")
    a = p.parse_args(); voice, pitch = VOICES[a.map]; a.voice, a.pitch = a.voice or voice, a.pitch or pitch; a.out = a.out or MAPS / a.map / "Audio/Voice"; a.out.mkdir(parents=True, exist_ok=True)
    lines = json.loads((HERE / f"lines/{a.map}.json").read_text())["lines"][:a.limit]; names = {l["file"] for l in lines}
    if not a.limit:
        for old in a.out.glob("*.ogg"):
            if old.stem not in names: old.unlink(); Path(f"{old}.meta").unlink(missing_ok=True)
    todo = [l for l in lines if a.redo or not (a.out / f"{l['file']}.ogg").exists()]
    if todo:
        with ProcessPoolExecutor(a.jobs) as pool: print("만든 음성", sum(pool.map(make, [(todo[i::a.jobs], a.voice, a.pitch, a.out) for i in range(a.jobs) if todo[i::a.jobs]])), "개")
    if a.check: check(lines, a.out)
