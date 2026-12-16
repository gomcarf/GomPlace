# [Incremental GC로 스파이크 분산](../KeywordsList.md)

<img src="../Images/image203.png" width=600></img>

### 핵심 정리 표

| 항목 | 내용 |
| --- | --- |
| **정의** | GC 작업을 여러 프레임에 시간 단위로 나눠 처리하는 방식 |
| **목적** | 한 번의 긴 멈춤(스파이크)을 여러 개의 짧은 멈춤으로 분산 |
| **총 작업량** | 줄지 않음 (쓰기 장벽 비용이 약간 추가) |
| **기본 슬라이스** | 약 3ms (`incrementalTimeSliceNanoseconds`) |
| **설정 위치** | Player Settings → Use incremental GC (최신 버전 기본 켜짐) |
| **추가 기법** | 목표 프레임레이트가 있으면 남는 프레임 시간 활용 |
| **폴백** | 할당이 너무 많거나 참조 변경이 많으면 전체 수집으로 전환 |
| **해결 못 하는 것** | 할당량 자체, 힙 단편화 (압축 안 함) |
| **제어 API** | `GarbageCollector.GCMode`, `CollectIncremental()` |
| **지원** | 대부분 플랫폼 (일부 플랫폼, 예: WebGL은 미지원) |
| **핵심 원칙** | 할당 줄이기(치료) + Incremental GC(진통제)를 함께 |

## 정의

- Incremental GC(점진적 가비지 컬렉션)는 Unity의 GC 방식
- 한 프레임에 몰아서 하던 GC 작업을 여러 프레임에 걸쳐 짧은 조각(타임 슬라이스)으로 나눠 처리
- GC가 하는 총 작업량은 줄지 않음.
- 대신 한 번에 멈추는 시간(최대 정지 시간)이 작아짐. 그래서 눈에 띄는 프레임 끊김(GC 스파이크)이 사라지거나 줄어듦.
- 왜 필요한가?
    - Unity는 세대 구분이 없는 Boehm GC를 사용
        - GC가 돌 때마다 힙 전체를 검사
        - 기존 방식(Stop-the-world)에서는 이 작업이 끝날 때까지 게임이 통째로 멈춤.
        - 힙이 크면 한 번에 수십 ms가 걸릴 수 있음. 60fps의 프레임 예산은 16.6ms이므로, 그 프레임은 확실하게 끊겨 보임(hitch).
    - Incremental GC는 이 작업을 프레임당 약 3ms(기본값)씩 나눠서 모든 프레임이 예산 안에 들어오게 만듦.

## 특징

#### 1. 동작 원리

1. GC가 필요해지면 Mark 작업(살아 있는 객체 표시)을 시작.
2. 한 프레임에서 정해진 시간(타임 슬라이스)만큼만 표시하고 멈춤. 게임은 그대로 진행됨.
3. 그 사이 게임 코드가 참조를 바꾸면 쓰기 장벽(write barrier)이 이를 기록. 다음 슬라이스에서 바뀐 부분을 다시 확인.
4. 여러 프레임에 걸쳐 표시가 끝나면 표시되지 않은 객체를 회수.

#### 2. 남는 프레임 시간을 활용

- VSync나 `Application.targetFrameRate`로 목표 프레임레이트가 있으면, 프레임 끝에 렌더링을 기다리며 남는 시간이 생김.
- Incremental GC는 이 남는 시간에 GC 조각을 끼워 넣음.
- 그래서 체감 비용이 더 작아짐.

#### 3. 쓰기 장벽 비용

- GC가 진행 중일 때 참조가 바뀌는 것을 추적해야 하므로, 참조를 대입하는 코드에 아주 작은 추가 비용이 붙음.
- 대부분의 게임에서는 무시할 수 있는 수준.

#### 4. 따라가지 못하면 전체 수집으로 폴백

- 다음 경우에는 GC가 조각 단위로 끝내지 못하고, 결국 한 번에 전체 수집.
- 원래의 스파이크로 돌아가는 것.
    - 할당 속도가 GC 진행 속도보다 빠를 때 (매 프레임 많은 쓰레기 생성)
    - 참조 변경이 너무 많아 표시 작업이 계속 무효화될 때
- Incremental GC는 할당을 줄인 코드에서 제대로 효과를 냄.

## 기능

#### 켜기

- Project Settings → Player → Other Settings → Use incremental GC에 체크.
- 최신 Unity에서는 기본으로 켜져 있음.

#### 코드에서 제어 (`UnityEngine.Scripting.GarbageCollector`)

```csharp
using UnityEngine.Scripting;

bool on = GarbageCollector.isIncremental;                    // 켜져 있는지 확인

// 슬라이스 크기 조절 (기본 약 3ms) — 줄이면 한 프레임 부담↓, 완료까지 걸리는 프레임↑
GarbageCollector.incrementalTimeSliceNanoseconds = 2_000_000; // 2ms

// Manual 모드: 자동 GC를 끄고 원하는 시점에 직접 조금씩 수집
GarbageCollector.GCMode = GarbageCollector.Mode.Manual;
GarbageCollector.CollectIncremental(1_000_000);              // 최대 1ms만 GC 작업
```

#### GC 모드

| 모드 | 동작 | 용도 |
| --- | --- | --- |
| `Enabled` | 자동 GC (기본) | 일반적인 경우 |
| `Manual` | 자동 GC 끔, 직접 `CollectIncremental`/`GC.Collect` 호출 | 정밀하게 GC 시점을 정하고 싶을 때 |
| `Disabled` | GC 완전히 끔 | 짧은 구간(보스전, 컷신)에서만, 고급·위험 |

```csharp
// 전투 중 GC 끄기 → 로딩 화면에서 정리 (할당을 충분히 줄인 프로젝트에서만)
GarbageCollector.GCMode = GarbageCollector.Mode.Disabled;
// ... 전투 ...
GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;    // 다시 켠 뒤
System.GC.Collect();                                          // 안전한 시점에 정리
```

- `Disabled` 상태에서 할당이 계속되면 메모리가 끝없이 늘어나 크래시가 날 수 있음. 메모리 사용량을 반드시 모니터링.