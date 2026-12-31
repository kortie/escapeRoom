# 방탈출

Unity와 Blender로 만드는 1인칭 Android 방탈출 게임.

- 설계: [docs/app-design.md](docs/app-design.md)
- 시나리오: [11시 59분의 저택](docs/scenarios/01-mansion-1159.md), [콩알만 한 대소동](docs/scenarios/02-tiny-kitchen.md), [새해를 깨워라!](docs/scenarios/03-new-year.md)
- 단계별 검증: [docs/verification.md](docs/verification.md)
- 외부 에셋: [docs/asset-licenses.md](docs/asset-licenses.md)

## 현재 상태

버전 1.1(6단계, 맵 3 추가): 11시 59분의 저택, 콩알만 한 대소동, 새해를 깨워라!를 처음부터 두 엔딩까지 플레이할 수 있다. 난이도 3종, 순한 모드, 힌트, 음성과 효과음, 맵 선택 화면을 포함한다. 스토어용 빌드에서는 맵 2와 맵 3을 처음 열 때 내려받는다.

아직 없는 것: 번역 테이블. 스토어에 올리는 방법과 직접 해야 할 일은 [출시 절차](docs/release.md)에 있다.

## 실행

Unity **6000.6.11f1**로 `unity/`를 열고 `Assets/_Project/Maps/Mansion/Mansion.unity`를 실행한다. 에디터에서는 마우스가 터치로 동작한다.

씬과 맵 데이터는 코드에서 만든다. `Code/Editor/`의 `MansionScene.cs`(충돌체와 퍼즐), `MansionArt.cs`(재질, 가구, 조명), `MansionContent.cs`(이야기)를 고친 뒤(맵 2는 `Kitchen…`, 맵 3은 `NewYear…`) 메뉴 **Escape Room > 맵 1 다시 만들기 (조명 굽기 포함)** 를 실행한다. 씬을 직접 고친 내용은 덮어써진다.

자막 글을 바꾸면 맵을 다시 만들고(글 목록 갱신) `python tools/audio/make_voice.py`를 실행한 뒤 맵을 한 번 더 만든다. 음악, 재질 그림, 모델도 `tools/` 아래 스크립트로 다시 만들 수 있다. 사용법은 각 파일 첫머리에 있다.

## 검증

`tools/verify.py <단계>`는 0단계부터 그 단계까지 모두 검증한다. `--device <adb 시리얼>`을 붙이면 폰 설치와 실행까지 확인한다.

## 명령줄

`UNITY`는 에디터 실행 파일, 작업 위치는 저장소 루트다.

```bash
# 규칙 테스트 / 플레이 테스트 (플레이 테스트는 화면이 필요하므로 -nographics를 쓰지 않는다)
$UNITY -batchmode -nographics -projectPath unity -buildTarget Android -runTests -testPlatform EditMode -testResults edit.xml
$UNITY -batchmode -projectPath unity -buildTarget Android -runTests -testPlatform PlayMode -testResults play.xml

# 개발용 APK (기본 출력: unity/Builds/escaperoom-dev.apk)
$UNITY -batchmode -nographics -quit -projectPath unity -buildTarget Android -executeMethod EscapeRoom.Editor.ProjectBuild.BuildAndroid
```

`ESCAPEROOM_SHOTS=<폴더>`를 지정하면 플레이 테스트가 장면별 화면을 저장한다.
