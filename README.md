# 방탈출

Unity와 Blender로 만드는 1인칭 Android 방탈출 게임.

- 설계: [docs/app-design.md](docs/app-design.md)
- 시나리오: [11시 59분의 저택](docs/scenarios/01-mansion-1159.md), [콩알만 한 대소동](docs/scenarios/02-tiny-kitchen.md)
- 단계별 검증: [docs/verification.md](docs/verification.md)
- 외부 에셋: [docs/asset-licenses.md](docs/asset-licenses.md)

## 현재 상태

1단계(회색 상자): 맵 1의 현관홀과 서재, 퍼즐 P1~P2.

아직 없는 것: 소리, 순한 모드, 난이도, 번역 테이블, 맵 선택 화면, 에셋 팩 다운로드.

## 실행

Unity **6000.6.11f1**로 `unity/`를 열고 `Assets/_Project/Maps/Mansion/Mansion_Graybox.unity`를 실행한다. 에디터에서는 마우스가 터치로 동작한다.

회색 상자 씬과 맵 데이터는 코드에서 만든다. `Code/Editor/MansionGraybox.cs`와 `MansionContent.cs`를 고친 뒤 메뉴 **Escape Room > 맵 1 회색 상자 다시 만들기**를 실행한다. 씬을 직접 고친 내용은 이때 덮어써진다.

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
