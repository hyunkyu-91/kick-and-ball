# 킥앤볼 KB21.2 공동 검토 안내

[프로젝트 소개](../README.md) · [플레이 흐름](PLAY.md) · [적용 전 결정](reports/KB21_적용안.md) · [현재 검수 기록](../QA/KB21/Results.md)

이번 검토의 기준은 **내 타석 직전에 누가 기회를 만들었는지, 공을 보낼 때 어디를 봐야 하는지, 결과가 다음 타석으로 어떻게 이어지는지**다. 판정·저장과 화면·동작에 관한 의견을 구분해 기록한다.

## 제미나이에서 볼 코드

| 장면 | 관련 코드 | 확인할 점 |
| --- | --- | --- |
| 신인 등록과 공개 테스트 | [선수 등록](../Assets/Scripts/RookieRegistration.cs) · [5구 평가](../Assets/Scripts/Drill18.cs) · [계약](../Assets/Scripts/RookieDraft.cs) | 평가와 정규 경기 기록이 분리되는가. 키커와 투수에게 맞는 조건이 적용되는가. |
| 방향과 타이밍 | [입력](../Assets/Scripts/Flick.cs) · [타석](../Assets/Scripts/AtBat.cs) · [공의 궤적](../Assets/Scripts/Kick.cs) | 드래그를 준비하는 정지 시간과 실제로 공을 미는 순간이 구분되는가. |
| 선행 주자와 판정 | [경기 기록](../Assets/Scripts/Match.cs) · [주자 표시](../Assets/Scripts/Runners21.cs) · [점수 확정](../Assets/Scripts/LiveScore21.cs) | 2사 만루 2루타, 세 번째 아웃, 끝내기에서 기록과 장면이 같은 플레이를 가리키는가. |
| 투수와 자동 중계 | [투수](../Assets/Scripts/Mound.cs) · [자동 중계](../Assets/Scripts/Broadcast.cs) · [홈인](../Assets/Scripts/HomeCrossing21.cs) | 공수 교대 뒤 큰 점수의 팀 순서가 유지되는가. 홈인 중 넘기거나 재개해도 점수가 한 번만 기록되는가. |
| 저장·육성 | [등록](../Assets/Scripts/RookieRecord.cs) · [이어하기](../Assets/Scripts/MatchResume.cs) · [기록](../Assets/Scripts/RecordBook.cs) · [칭호](../Assets/Scripts/TitleGrowth.cs) | 잠금이 풀렸을 때 재시도가 가능한가. 이미 확정한 경기·훈련 보상이 중복되는 경로가 있는가. |

재현할 수 있는 문제마다 파일·함수, 필요한 경기 상태, 재현 절차, 예상 결과, 실제 결과를 적는다. 코드만 보고 제기하는 가설은 별도로 표시한다.

## 뮤즈에서 볼 장면

- [비교 영상](../QA/KB21/Review-Scene05/KB21-Comparison.mp4)에서 10.54초에 멈춰 본다. 화면 위 다이아몬드 없이도 세 주자의 위치가 읽히는지 본다. 공을 던지는 동작에서 투수 팔이 2루 주자를 일부 가릴 수 있다.
- 같은 영상의 20.40초부터 2루 판정을 본다. 발이 베이스에 닿는 장면, 심판의 팔, 점수, 결과 문구 중 먼저 눈에 들어오는 요소를 적는다.
- [키커 경기](../QA/KB21/Review-Scene05/KB21-Play.mp4) 첫 홈런과 [선발 경기](../QA/KB21/Review-Scene05/KB21-Pitch.mp4) 30.35초부터의 공수 전환을 본다. 다음 차례를 예측하려고 멈춰야 했던 지점을 짚는다.
- [신인 등록부터 첫 경기까지](../QA/KB21/Scene05/KickAndBall-Editor.mp4)에서는 입단 때 선택한 선수의 특징이 초상화, 3D 전신과 SD 주루 장면에서 어떻게 이어지는지 확인한다.

영상이 열리지 않을 경우 [타석](../QA/KB21/Review-Scene05/loaded.jpg), [공을 놓친 뒤](../QA/KB21/Review-Scene05/roll.jpg), [세이프](../QA/KB21/Review-Scene05/decision.jpg), [홈런](../QA/KB21/Review-Scene05/home.jpg), [다음 타자](../QA/KB21/Review-Scene05/next.jpg) 순으로 볼 수 있다.

가장 중요한 개선 후보 세 개를 장면 시각, 관찰한 현상, 플레이에 미치는 영향, 바꿀 요소 한 가지로 정리한다. 영상만으로 키커의 손맛이나 실제 사용자 난도를 확정하지 않는다.

## Windows에서 격리 검사 재현

[빌드 방법](../README.md)을 따라 실행본을 만든 뒤 프로젝트 루트에서 PowerShell로 실행한다. 다른 Unity 작업과 동시에 진행하지 않는다. 아래 명령은 매번 새 검사 폴더를 사용한다.

```powershell
$run = 'Review' + (Get-Date -Format 'yyyyMMddHHmmss')
& ./Tools/VerifyKB21.ps1 -Run $run -Version '21.2' -Cases 'cross board debutStore21 debut debutArm call21 crossKick21 callArmOut21'
Get-Content -LiteralPath "./QA/KB21/$run/audit.txt"
```

기존 검수 결과의 전체 재현에는 별도 파일이 필요한 도구도 있다. 이전판과의 소스 대조는 KB20.1 원본 묶음에 의존한다. 영상 재제작 스크립트는 원시 녹화와 FFmpeg를 사용한다. 저장소에서 영상을 재생하는 데는 이 파일들이 필요하지 않다.
