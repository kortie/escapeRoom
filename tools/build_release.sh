#!/bin/bash
# 스토어용 AAB를 만든다. 원본 대신 .verify/Release 복사본에서 실행한다. 서명 방법은 docs/release.md를 본다.
set -eu
cd "$(dirname "$0")/.."
python3 -c 'import sys; sys.path.insert(0, "tools"); import verify; verify.WORK.mkdir(exist_ok=True); code, errors = verify.build_release(); print(*errors, sep="\n"); print(verify.AAB if not code else "실패: .verify/Release.log를 보세요"); sys.exit(code)'
