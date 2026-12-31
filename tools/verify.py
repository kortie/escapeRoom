#!/usr/bin/env python3
"""N단계를 검증한다. 항상 0단계부터 N단계까지의 항목을 모두 실행한다.

  tools/verify.py 1                    자동 검증 (테스트와 APK 빌드를 동시에 실행)
  tools/verify.py 1 --device <시리얼>   위 검증 후 지정한 폰에 설치하고 실행까지 확인
  tools/verify.py 1 --device <시리얼> --device-only   방금 만든 APK로 폰 확인만

원본 프로젝트 대신 .verify/ 아래 복사본에서 실행하므로 Unity 에디터를 열어 두어도 된다.
"""
import argparse, json, os, re, shutil, subprocess, sys, time
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT, WORK, DOC = ROOT / "unity", ROOT / ".verify", ROOT / "docs/verification.md"
APK, SHOTS = WORK / "escaperoom-dev.apk", WORK / "shots"
AAB, APKS = WORK / "escaperoom.aab", WORK / "escaperoom.apks"
SDK = Path(os.environ.get("ANDROID_HOME", Path.home() / "Android/Sdk"))
VERSION = re.search(r"m_EditorVersion: (\S+)", (PROJECT / "ProjectSettings/ProjectVersion.txt").read_text()).group(1)
UNITY = os.environ.get("UNITY", str(Path.home() / f"Unity/Hub/Editor/{VERSION}/Editor/Unity"))
PACKAGE = "com.juanstudio.escapeRoom"
FORBIDDEN = ("analytics", "purchasing", "advertisement", "ads.")
# Unity가 시작할 때 에셋 팩 라이브러리가 있는지 찾아보며 남기는 로그. 개발용 APK에는 에셋 팩이 없어 늘 남는다. 출시본 검사에는 쓰지 않는다.
KNOWN_LOG = ('ClassNotFoundException: Didn\'t find class "com.google.android.play.core.assetpacks.AssetPackManager"',)
PACKS = {"맵 2": "KitchenPack", "맵 3": "NewYearPack"}
# 에셋 팩을 내려받는 Google Play 라이브러리가 요구하는 권한. 설치할 때 묻지 않고 개인정보에 닿지 않는다.
DELIVERY_PERMISSIONS = {"android.permission.FOREGROUND_SERVICE", "android.permission.FOREGROUND_SERVICE_DATA_SYNC", "android.permission.ACCESS_NETWORK_STATE", "android.permission.INTERNET",
                        "android.permission.WAKE_LOCK", "android.permission.RECEIVE_BOOT_COMPLETED"}
results = []


def report(stage, name, ok, detail=""):
    results.append((stage, name, ok, detail))
    print(f"[{'통과' if ok else '실패'}] {stage}단계 {name}" + (f": {detail}" if detail else ""), flush=True)


def run(cmd, timeout, **kw):
    return subprocess.run([str(c) for c in cmd], capture_output=True, text=True, errors="replace", timeout=timeout, stdin=subprocess.DEVNULL, **kw)


def unity(name, *args, graphics=False, timeout=900, **env):
    mirror, log = WORK / name, WORK / f"{name}.log"
    mirror.mkdir(parents=True, exist_ok=True)
    if not (mirror / "Library").exists() and (PROJECT / "Library").exists():
        shutil.copytree(PROJECT / "Library", mirror / "Library", symlinks=True)
    run(["rsync", "-a", "--delete", PROJECT / "Assets", PROJECT / "Packages", PROJECT / "ProjectSettings", mirror], 300, check=True)
    cmd = [UNITY, "-batchmode", *([] if graphics else ["-nographics"]), "-projectPath", mirror, "-buildTarget", "Android", "-logFile", log, *args]
    code = run(cmd, timeout, env={**os.environ, **env}).returncode
    errors = sorted(set(re.findall(r"^.*error CS\d+.*$|^BuildFailedException.*$", log.read_text(errors="replace"), re.M)))
    return code, errors


def test(platform, name=None, category=None):
    """category를 주면 그 단계의 테스트만(앞에 !를 붙이면 그 단계만 빼고) name 복사본에서 돌린다."""
    name = name or platform
    out = WORK / f"{name}.xml"
    if not (WORK / name / "Library").exists() and (WORK / platform / "Library").exists():
        (WORK / name).mkdir(parents=True, exist_ok=True)
        run(["rsync", "-a", WORK / platform / "Library", WORK / name], 600, check=True)
    out.unlink(missing_ok=True)
    code, errors = unity(name, "-runTests", "-testPlatform", platform, "-testResults", out, *(["-testCategory", category] if category else []),
                         graphics=platform == "PlayMode", timeout=1800, ESCAPEROOM_SHOTS=str(SHOTS))
    cases = []
    if out.exists():
        def walk(node, stages):
            own = {int(m.group(1)) for p in node.findall("properties/property")
                   if p.get("name") == "Category" and (m := re.fullmatch(r"Stage(\d+)", p.get("value", "")))}
            stages = stages | own
            if node.tag == "test-case":
                cases.append((stages, node.get("name"), node.get("result"), (node.findtext("failure/message") or "").strip()))
            for child in node:
                if child.tag in ("test-suite", "test-case"): walk(child, stages)
        for suite in ET.parse(out).getroot().findall("test-suite"): walk(suite, frozenset())
    return code, errors, cases


def build():
    APK.unlink(missing_ok=True)
    return unity("Build", "-quit", "-executeMethod", "EscapeRoom.Editor.ProjectBuild.BuildAndroid", timeout=1800, ESCAPEROOM_APK=str(APK))


def build_release():
    AAB.unlink(missing_ok=True)
    # 처음에는 개발용 빌드의 가져오기 결과를 빌려 와 시간을 줄인다.
    if not (WORK / "Release/Library").exists() and (WORK / "Build/Library").exists():
        (WORK / "Release").mkdir(parents=True, exist_ok=True)
        run(["rsync", "-a", "--exclude", "Bee", WORK / "Build/Library", WORK / "Release"], 600, check=True)
    return unity("Release", "-quit", "-executeMethod", "EscapeRoom.Editor.ProjectBuild.BuildRelease", timeout=1800, ESCAPEROOM_AAB=str(AAB))


def bundletool(*args, timeout=300):
    player = Path(UNITY).parent / "Data/PlaybackEngines/AndroidPlayer"
    java = player / "OpenJDK/bin/java"
    return run([java if java.exists() else "java", "-jar", next((player / "Tools").glob("bundletool-all-*.jar")), *args], timeout)


def check_release(code, errors):
    report(5, "출시용 AAB 빌드", code == 0 and AAB.exists(), " / ".join(errors[:3]) or (f"{AAB.stat().st_size / 1e6:.1f}MB" if AAB.exists() else f"종료 코드 {code}"))
    if not AAB.exists(): return
    base = bundletool("dump", "manifest", "--bundle", AAB).stdout
    permissions = set(re.findall(r'<uses-permission[^>]*android:name="([^"]+)"', base))
    extra = {p for p in permissions if not p.startswith(PACKAGE)} - DELIVERY_PERMISSIONS
    report(5, "출시본 권한", bool(base) and not extra, ", ".join(sorted(extra)) or f"다운로드용 {len(permissions & DELIVERY_PERMISSIONS)}개뿐")
    report(5, "출시본은 디버그 불가", bool(base) and 'android:debuggable="true"' not in base)
    for stage, (name, module) in zip((5, 6), PACKS.items()):
        pack = bundletool("dump", "manifest", "--bundle", AAB, "--module", module).stdout
        report(stage, f"{name}는 필요할 때 받기".replace("3는", "3은"), "on-demand" in pack and 'type="asset-pack"' in pack.replace("dist:", ""))
    APKS.unlink(missing_ok=True)
    made = bundletool("build-apks", "--bundle", AAB, "--output", APKS, "--local-testing", "--overwrite")
    size = bundletool("get-size", "total", "--apks", APKS).stdout.strip().splitlines() if APKS.exists() else []
    most = int(size[-1].split(",")[-1]) if size and size[-1].split(",")[-1].isdigit() else 0
    report(5, "처음 받는 크기 200MB 이하", 0 < most < 200e6, f"{most / 1e6:.1f}MB" if most else (made.stdout + made.stderr)[-300:])


def delivery(serial):
    """AAB를 Play처럼 나눠 설치하고, 맵 2와 맵 3을 차례로 눌러 내려받아 여는 데까지 본다. 저장은 지우지 않는다."""
    adb = [SDK / "platform-tools/adb", "-s", serial]
    sh = lambda *a, t=30: run([*adb, "shell", *a], t).stdout.strip()
    if not APKS.exists(): return report(5, "출시본 폰 설치", False, "APKS가 없음")
    done = bundletool("install-apks", "--apks", APKS, "--adb", adb[0], "--device-id", serial)
    report(5, "출시본 폰 설치", done.returncode == 0, "" if done.returncode == 0 else (done.stdout + done.stderr)[-300:])
    if done.returncode: return
    for stage, name, scene, offset in ((5, "맵 2를", "Kitchen", 0), (6, "맵 3을", "NewYear", 513)): open_pack(adb, sh, stage, name, scene, offset)


def open_pack(adb, sh, stage, name, scene, offset):
    """앱을 새로 켜고 화면 가운데에서 offset만큼 떨어진 카드를 눌러 그 맵이 열리는지 본다."""
    sh("am", "force-stop", PACKAGE)
    since = sh("date", "+'%m-%d %H:%M:%S.000'")
    sh("am", "start", "-n", f"{PACKAGE}/com.unity3d.player.UnityPlayerActivity")
    log = lambda: run([*adb, "logcat", "-d", "-T", since], 60).stdout
    def wait(text, seconds):
        end = time.time() + seconds
        while time.time() < end:
            if text in log(): return True
            time.sleep(2)
        return False
    time.sleep(8)
    # 카드의 자리. 화면 크기에 맞춰 1600x900 기준에서 계산한다.
    # 폴더블은 화면이 둘이라 설정값 대신 지금 켜진 화면을 찍어 크기를 읽는다.
    shot = subprocess.run([*map(str, adb), "exec-out", "screencap", "-p"], capture_output=True, timeout=30).stdout
    head = shot.index(b"\x89PNG")
    w, h = int.from_bytes(shot[head + 16:head + 20], "big"), int.from_bytes(shot[head + 20:head + 24], "big")
    scale = min(w / 1600, h / 900)
    sh("input", "tap", str(round(w / 2 + offset * scale)), str(round(h / 2)))
    opened = wait(f"MAP opened {scene}", 90)
    time.sleep(3)
    text, pid = log(), sh("pidof", PACKAGE)
    (WORK / f"release-{scene}.log").write_text(text)
    report(stage, f"{name} 내려받아 열기", opened and "MAP pack ready" in text, "" if opened else f"맵이 열리지 않음 (.verify/release-{scene}.log)")
    mine = [l for l in text.splitlines() if pid and re.search(rf"\b{pid}\b", l)]
    bad = [l for l in mine if re.search(r" E Unity |FATAL EXCEPTION|Exception:|signal \d+ \(SIG", l)]
    report(stage, f"출시본 오류 로그 없음 ({scene})", bool(pid) and not bad, " / ".join(bad[:3])[:500])


def check_apk():
    tools = sorted((SDK / "build-tools").iterdir(), key=lambda p: [int(x) for x in re.findall(r"\d+", p.name)])[-1]
    info = run([tools / "aapt2", "dump", "badging", APK], 60).stdout
    tree = run([tools / "aapt2", "dump", "xmltree", "--file", "AndroidManifest.xml", APK], 60).stdout
    target = re.search(r"targetSdkVersion:'(\d+)'", info)
    report(0, "대상 SDK 36 이상", bool(target) and int(target.group(1)) >= 36, target.group(1) if target else "없음")
    report(0, "ARM64 전용", "native-code: 'arm64-v8a'\n" in info)
    report(0, "게임 분류", bool(re.search(r"appCategory\(\w+\)=0\b", tree)))
    report(0, "폴더블 화면 크기 변경 허용", bool(re.search(r"resizeableActivity\(\w+\)=true", tree)))
    permissions = set(re.findall(r"uses-permission: name='([^']+)'", info))
    extra = {p for p in permissions if not p.startswith(PACKAGE)} - {"android.permission.INTERNET"}  # 개발 빌드가 요구
    report(0, "불필요한 권한 없음", not extra, ", ".join(sorted(extra)))


def automatic(stage):
    lock = json.loads((PROJECT / "Packages/packages-lock.json").read_text())["dependencies"]
    bad = [p for p in lock if any(f in p for f in FORBIDDEN)]
    report(0, "광고·분석·결제 패키지 없음", not bad, ", ".join(bad))
    if SHOTS.exists(): shutil.rmtree(SHOTS)
    SHOTS.mkdir(parents=True)
    with ThreadPoolExecutor(4) as pool:
        # 플레이 테스트는 실제 시간으로 흐르므로 맵 3 것을 나눠 동시에 돌린다. 두 묶음을 합치면 전체다.
        tests = [pool.submit(test, *a) for a in (("EditMode",), ("PlayMode", "PlayMode", "!Stage6"), ("PlayMode", "PlayMode6", "Stage6"))]
        built = pool.submit(build)
        done, (code, errors) = [t.result() for t in tests], built.result()
    report(0, "Android 빌드", code == 0 and APK.exists(), " / ".join(errors[:3]) or (f"{APK.stat().st_size / 1e6:.1f}MB" if APK.exists() else f"종료 코드 {code}"))
    if APK.exists(): check_apk()

    cases = [c for _, _, group in done for c in group]
    for (code, errors, group), name in zip(done, ("규칙", "플레이", "맵 3 플레이")):
        report(0, f"{name} 테스트 실행", code == 0 and bool(group), " / ".join(errors[:3]) or f"종료 코드 {code}, {len(group)}개")
    untagged = [c[1] for c in cases if not c[0]]
    report(0, "모든 테스트에 단계 표시", not untagged, ", ".join(untagged))
    for n in range(1, stage + 1):
        own = [c for c in cases if n in c[0]]
        failed = [f"{c[1]} ({c[3][:200]})" for c in own if c[2] != "Passed"]
        # 테스트가 없는 단계를 통과로 처리하지 않는다.
        report(n, "자동 테스트", bool(own) and not failed, "; ".join(failed) or f"{len(own)}개" if own else "이 단계의 테스트가 없음")
    if stage >= 5: check_release(*build_release())
    if stage >= 4: map_added_without_app_change(4, "맵 2", "Kitchen")
    if stage >= 6: map_added_without_app_change(6, "맵 3", "NewYear")


def map_added_without_app_change(stage, name, scene):
    """맵을 넣은 변경이 App과 Core를 건드리지 않았는지 본다. 커밋 전이면 작업 중인 파일을 마지막 커밋과 비교한다."""
    git = lambda *a: run(["git", "-C", ROOT, *a], 60).stdout.strip()
    code, path = "unity/Assets/_Project/Code/", f"Assets/_Project/Maps/{scene}/{scene}.unity"
    added = git("log", "--diff-filter=A", "--format=%H", "--", "unity/" + path).split()
    where = [code + "App", code + "Core"]
    if added: changed = git("diff", "--name-only", added[-1] + "^", added[-1], "--", *where)
    else: changed = "\n".join(filter(None, (git("diff", "--name-only", "HEAD", "--", *where), git("ls-files", "--others", "--exclude-standard", "--", *where))))
    exists = bool(added) or (PROJECT / path).exists()
    report(stage, f"{name} 추가가 App과 Core를 바꾸지 않음", exists and not changed, changed.replace("\n", ", ") or ("" if exists else f"{name}이(가) 없음"))


def device(serial):
    adb = [SDK / "platform-tools/adb", "-s", serial]
    sh = lambda *a, t=30: run([*adb, "shell", *a], t).stdout.strip()
    model = sh("getprop", "ro.product.model")
    report(0, "폰 연결", bool(model), model or "연결되지 않음")
    if not model: return
    if not APK.exists(): return report(0, "폰 설치", False, "APK가 없음")
    installed = run([*adb, "install", "-r", APK], 300)
    report(0, "폰 설치", "Success" in installed.stdout, (installed.stdout + installed.stderr).strip().splitlines()[-1])
    if "Success" not in installed.stdout: return
    sh("am", "force-stop", PACKAGE)
    since = sh("date", "+'%m-%d %H:%M:%S.000'")
    sh("am", "start", "-n", f"{PACKAGE}/com.unity3d.player.UnityPlayerActivity")
    time.sleep(12)
    pid = sh("pidof", PACKAGE)
    log = run([*adb, "logcat", "-d", "-T", since], 60).stdout
    (WORK / "device.log").write_text(log)
    mine = [l for l in log.splitlines() if pid and re.search(rf"\b{pid}\b", l)]
    bad = [l for l in mine if re.search(r" E Unity |FATAL EXCEPTION|Exception:|signal \d+ \(SIG", l) and not any(k in l for k in KNOWN_LOG)]
    focus = PACKAGE in sh("dumpsys", "window", "|", "grep", "mCurrentFocus")
    report(0, "폰에서 실행 유지", bool(pid) and focus, "" if focus else "앱이 앞에 있지 않음 (화면 잠김 여부 확인)")
    report(0, "폰 오류 로그 없음", bool(pid) and not bad, " / ".join(bad[:3])[:500])


def performance(serial):
    """개발 빌드를 -perf로 실행해 정해진 시점들의 프레임과 장면 크기를 잰다. 플레이어의 저장은 쓰지 않는다."""
    adb = [SDK / "platform-tools/adb", "-s", serial]
    sh = lambda *a, t=30: run([*adb, "shell", *a], t).stdout.strip()
    sh("am", "force-stop", PACKAGE)
    since = sh("date", "+'%m-%d %H:%M:%S.000'")
    sh("am", "start", "-n", f"{PACKAGE}/com.unity3d.player.UnityPlayerActivity", "-e", "unity", "-perf")
    lines, end = [], time.time() + 360
    while time.time() < end and not any("PERF done" in l for l in lines):
        time.sleep(3)
        lines = [l for l in run([*adb, "logcat", "-d", "-T", since, "-s", "Unity:I"], 60).stdout.splitlines() if "PERF " in l]
    memory = re.search(r"TOTAL PSS:\s+(\d+)", sh("dumpsys", "meminfo", PACKAGE))
    sh("am", "force-stop", PACKAGE)
    views = [dict(re.findall(r"(\w+)=(\S+)", l)) for l in lines if "view=" in l]
    if not views or not any("PERF done" in l for l in lines): return report(2, "폰 성능 측정", False, "측정이 끝나지 않음")
    top = lambda k: max(float(v[k]) for v in views)
    # 30fps는 한 프레임 33.3ms다. GPU는 발열 여유를 두고 20ms까지만 쓴다.
    report(2, "폰 30fps 유지", top("frame") <= 34.5 and top("frame95") <= 40, f"평균 {top('frame'):.1f}ms, 상위 5% {top('frame95'):.1f}ms")
    report(2, "폰 GPU 20ms 이하", 0 < top("gpu95") <= 20, f"상위 5% {top('gpu95'):.1f}ms" if top("gpu95") else "이 폰은 GPU 시간을 알려 주지 않음")
    report(2, "화면당 삼각형 30만, SetPass 100 이하", 0 < top("triangles") <= 300000 and 0 < top("setpass") <= 100, f"{top('triangles'):.0f}, {top('setpass'):.0f}")
    report(2, "앱 메모리 1.5GB 이하", bool(memory) and int(memory[1]) < 1.5 * 2 ** 20, f"{int(memory[1]) // 1024}MB (개발 빌드)" if memory else "측정 못함")


def manual(stage):
    text = DOC.read_text()
    items = [m for m in re.findall(r"^- \[ \] \*\*(M(\d+)-\d+)\*\* (.+)$", text, re.M) if int(m[1]) <= stage]
    print(f"\n사람이 폰에서 확인할 항목 (0~{stage}단계 전체):")
    for ident, _, what in items: print(f"  {ident}  {what}")


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("stage", type=int, choices=range(0, 7))
    parser.add_argument("--device")
    parser.add_argument("--device-only", action="store_true")
    args = parser.parse_args()
    if args.device_only and not args.device: parser.error("--device-only에는 --device가 필요합니다")
    WORK.mkdir(exist_ok=True)
    start = time.time()
    if not args.device_only: automatic(args.stage)
    if args.device:
        device(args.device)
        if args.stage >= 2 and all(r[2] for r in results if r[1].startswith("폰")): performance(args.device)
        if args.stage >= 5: delivery(args.device)
    failed = [r for r in results if not r[2]]
    lines = [f"{'통과' if ok else '실패'}\t{s}단계\t{n}\t{d}" for s, n, ok, d in results]
    (WORK / "report.txt").write_text(f"{datetime.now():%Y-%m-%d %H:%M} 0~{args.stage}단계\n" + "\n".join(lines) + "\n")
    print(f"\n자동 검증 0~{args.stage}단계: {len(results) - len(failed)}/{len(results)} 통과 ({time.time() - start:.0f}초)")
    manual(args.stage)
    sys.exit(bool(failed))


if __name__ == "__main__":
    main()
