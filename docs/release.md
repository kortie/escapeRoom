# 출시 절차

앱 쪽 준비는 끝났고, 아래 "직접 할 일"은 계정과 서명 키가 필요해 사람이 해야 한다.

## 출시용 빌드

```
tools/build_release.sh            시험용 키로 서명한 AAB (.verify/escaperoom.aab)
```

스토어에 올릴 때는 업로드 키를 환경 변수로 준다. 키와 비밀번호는 저장소에 넣지 않는다.

```
export ESCAPEROOM_KEYSTORE=/안전한/곳/upload.keystore ESCAPEROOM_KEY=upload
read -rs ESCAPEROOM_KEYSTORE_PASS; read -rs ESCAPEROOM_KEY_PASS; export ESCAPEROOM_KEYSTORE_PASS ESCAPEROOM_KEY_PASS
ESCAPEROOM_VERSION_CODE=3 tools/build_release.sh     올릴 때마다 번호를 1씩 늘린다 (버전 1.1의 기본값은 2)
```

맵 1은 앱에 들어 있고, 맵 2는 `KitchenPack`, 맵 3은 `NewYearPack` 에셋 팩으로 따로 올라가 처음 누를 때 내려받는다.
맵을 더 넣을 때는 `HomeBuilder.Maps`에 팩 이름과 크기를 적으면 된다.

## 직접 할 일

1. **앱 ID 확인.** `com.juanstudio.escapeRoom`이다. 한 번 올리면 바꿀 수 없다.
2. **업로드 키 만들기.** `keytool -genkeypair -v -keystore upload.keystore -alias upload -keyalg RSA -keysize 4096 -validity 10000`. 잃어버리지 않게 따로 보관한다.
3. **Play Console 개발자 계정.** 2023년 11월 13일 이후 만든 개인 계정은 테스터 12명이 14일 연속 참여한 비공개 테스트를 거쳐야 정식 출시를 신청할 수 있다. ([Play Console 도움말](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en))
4. **개인정보처리방침 게시.** `docs/store/privacy-policy.md`에 문의 이메일을 채워 웹에 올리고 주소를 등록한다.
5. **대상 연령과 콘텐츠.** 어린이를 대상에 넣으면 [가족 정책](https://support.google.com/googleplay/android-developer/answer/9893335?hl=en)을 따라야 한다. 이 앱에는 광고, 채팅, 계정, 분석 도구가 없다. 연령대는 맵 1의 으스스한 분위기까지 생각해서 고른다.
6. **데이터 보안 양식.** 앱이 직접 수집하거나 공유하는 데이터는 없다. 진행 상황은 기기 안에만 저장된다.
7. **콘텐츠 등급 설문.** 폭력, 피, 도박, 사용자 간 대화가 없다. 어두운 저택과 유령 이야기가 나온다고 답한다.
8. `docs/store/`의 소개 글, 아이콘, 대표 그림, 화면 사진을 등록하고 비공개 테스트에 AAB를 올린다.

정책은 바뀔 수 있으니 올리기 전에 Play Console의 안내를 다시 확인한다.

## 폰에서 다운로드 시험하기

`tools/verify.py 6 --device <시리얼>`은 AAB를 Play와 같은 방식으로 나눠 설치하고 맵 2와 맵 3을 실제로 내려받아 연다.
다만 팩을 인터넷이 아니라 폰의 저장 공간에서 가져오므로 **네트워크가 끊기는 경우와 와이파이 대기는 확인할 수 없다**([Android 문서](https://developer.android.com/guide/playcore/asset-delivery/test)).
그 처리는 `DeliveryTests`가 가짜 다운로드로 확인하고, 실제 끊김은 비공개 테스트에서 확인한다(M5-1).
