# [Boehm GC](../KeywordsList.md)

<img src="../Images/image205.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 보수적 Mark & Sweep 방식의 GC 라이브러리 (Boehm–Demers–Weiser) |
| 사용처 | Unity의 Mono·IL2CPP 백엔드 (C# 언어가 아닌 런타임의 특성) |
| 비세대 | 세대 구분 없음 → 매번 힙 전체 검사, 살아 있는 객체가 많을수록 느림 |
| 비압축 | 객체를 옮기지 않음 → 단편화가 쌓이고 힙이 커진 뒤 잘 줄지 않음 |
| 보수적 스캔 | 포인터처럼 보이는 값은 포인터로 간주 → 드물게 잘못된 보존 |
| 멈춤 | Stop-the-world → GC 스파이크(프레임 끊김) |
| Incremental GC | 마킹을 여러 프레임에 분산 (Unity 2019.1+), 압축·세대는 여전히 없음 |
| 제어 API | `GarbageCollector.GCMode`(Enabled/Disabled/Manual), `CollectIncremental()` |
| .NET GC와 차이 | .NET은 세대형·압축형·정확한 GC |
| 핵심 대책 | 할당 줄이기: 풀링, 캐싱, NonAlloc API, 용량 지정, 프레임마다 new·LINQ·문자열 연결 금지 |
| GC 호출 시점 | 로딩 화면·씬 전환 등 멈춰도 되는 순간에만 `GC.Collect()` |
| 확인 도구 | Profiler(GC Alloc, GC Reserved Memory), Memory Profiler |
| 주의 | 에셋의 네이티브 메모리는 별개, `GC.Collect()` 남발 금지 |

## 정의

- Boehm–Demers–Weiser GC
- 보수적(conservative) Mark & Sweep 방식의 가비지 컬렉터 라이브러리
- 원래 C/C++ 프로그램에 자동 메모리 관리를 붙이려고 만들어짐
- C# 코드를 실행하는 런타임의 특성
    - .NET(CoreCLR): Microsoft의 GC → 세대형 + 압축형
    - Unity(Mono / IL2CPP 스크립팅 백엔드): Boehm GC → 비세대 + 비압축
    - ⇒같은 C# 코드라도 Unity에서는 메모리가 다르게 동작하고, "Unity에서는 할당을 줄여라"라는 말이 유독 강조되는 이유

## 동작 방식

1. Mark(표시) : 루트(스택의 지역 변수, static 필드, CPU 레지스터 등)에서 시작해 참조를 따라가며 살아 있는 객체를 표시.
2. Sweep(정리) : 표시되지 않은 객체의 메모리를 빈 공간 목록에 반환.
3. 압축 단계 없음 : 살아 있는 객체는 원래 자리에 그대로 둠.

기본적으로 GC가 도는 동안 모든 스레드가 멈춤(Stop-the-world). 게임에서는 이것이 프레임 끊김(GC 스파이크)으로 나타남.

## 특징

#### 비세대(Non-generational)

- .NET GC는 객체를 0·1·2세대로 나누고, "대부분의 객체는 금방 죽는다"는 가정에 따라 새 객체(0세대)만 자주, 빠르게 검사.
- Boehm GC는 세대 구분이 없어서 GC가 돌 때마다 힙 전체를 검사.
    - 살아 있는 객체(로드된 데이터, 캐시, 큰 리스트 등)가 많을수록 GC 한 번에 걸리는 시간이 길어짐.
    - 금방 버려지는 임시 객체만 정리하고 싶어도 오래 사는 객체까지 매번 다시 훑음.

#### 비압축(Non-compacting, Non-moving)

- GC가 객체를 옮기지 않으므로 해제된 자리에 생긴 빈틈이 그대로 흩어져 남음. 이것이 메모리 단편화.
    - 큰 배열을 할당하려는데 연속된 빈 공간이 없으면 GC를 돌리고, 그래도 없으면 힙을 확장.
    - 늘어난 힙은 잘 줄어들지 않음. 그래서 잠깐 메모리를 많이 쓴 뒤에도 앱의 메모리 사용량이 높게 유지될 수 있음.
    - 장점 : 객체 주소가 바뀌지 않으므로 네이티브 코드에 포인터를 넘겨도 안전하고, 이동 비용이 없음.

#### 보수적(Conservative) 스캔

- 스택이나 레지스터에 있는 값이 포인터인지 그냥 숫자인지 정확히 구분하지 않고, 힙 주소처럼 보이면 일단 포인터로 간주해 그 객체를 살려둠.
    - 그 결과 실제로는 필요 없는 객체가 우연히 회수되지 않는 경우(잘못된 보존, false retention)가 드물게 생김.
    - 대신 정확한 형식 정보가 없어도 동작하므로 구현이 단순하고, IL2CPP처럼 C++로 변환된 코드와도 잘 맞음.

## Unity의 Incremental GC

Unity 2019.1부터 Incremental GC 옵션이 추가됨(Project Settings > Player > Use incremental GC, 최근 버전은 기본 켜짐).

- GC의 마킹 작업을 여러 프레임에 조금씩 나눠 수행해서 한 프레임에 몰리는 긴 멈춤을 줄임.
- 객체 참조가 바뀔 때 이를 추적하는 쓰기 장벽(write barrier) 비용이 약간 추가됨.
- 참조가 너무 자주 바뀌면 작업을 끝내지 못하고 결국 전체 수집을 하기도 함.
- 중요: 여전히 비세대·비압축입니다. 끊김을 분산할 뿐, 단편화나 전체 GC 비용 자체를 줄이지는 않음.

## 제어 기능 (`UnityEngine.Scripting.GarbageCollector`)

```csharp
using UnityEngine.Scripting;

// GC 모드
GarbageCollector.GCMode = GarbageCollector.Mode.Disabled; // 자동 GC 중지
GarbageCollector.GCMode = GarbageCollector.Mode.Manual;   // 직접 호출할 때만
GarbageCollector.GCMode = GarbageCollector.Mode.Enabled;  // 기본값

// Incremental 모드에서 주어진 시간(나노초)만큼만 GC 작업 수행
GarbageCollector.CollectIncremental(1_000_000);  // 약 1ms

bool inc = GarbageCollector.isIncremental;
```

- Disabled는 GC가 돌지 않으므로 힙이 계속 커짐. 짧은 전투 구간처럼 할당량을 확실히 통제할 수 있을 때만 쓰고, 끝나면 다시 켜야 함.
- 로딩 화면이나 씬 전환처럼 멈춰도 티가 나지 않는 시점에 `System.GC.Collect()`를 직접 호출하는 방법도 많이 씀.

## 대응 전략 (할당 자체를 줄이기)

- Boehm GC에서는 "GC가 알아서 정리해 주겠지"가 통하지 않습니다. 쓰레기를 만들지 않는 것이 가장 효과적.

| 피해야 할 코드 | 대안 |
| --- | --- |
| `Instantiate` / `Destroy` 반복 | 오브젝트 풀링 (`UnityEngine.Pool.ObjectPool<T>`) |
| `Update`에서 `new List<T>()` | 필드에 미리 만들어 두고 `Clear()` 후 재사용 |
| `Physics.RaycastAll` | `Physics.RaycastNonAlloc` + 미리 만든 배열 |
| `"점수: " + score` 매 프레임 | 값이 바뀔 때만 갱신, `StringBuilder` |
| `yield return new WaitForSeconds(1f)` | `WaitForSeconds`를 필드에 캐싱 |
| LINQ, 람다 캡처 | 일반 `for` 루프, 캡처 없는 코드 |
| `GetComponent<T>()` 반복 호출 | `Awake`/`Start`에서 캐싱 |
| 값 형식 → `object` 박싱 | 제네릭 사용 |
| 커지는 `List<T>` | 생성 시 용량 지정 `new List<T>(100)` |
- 추가로, 오래 사는 큰 데이터는 게임 시작 시 한 번에 할당해 두는 것이 좋음. 비세대 GC는 살아 있는 객체가 많을수록 느려지지만, 시작할 때 크게 잡아 두면 이후 단편화와 힙 확장을 줄일 수 있음.

## 확인 방법

- Profiler > CPU Usage: Hierarchy의 GC Alloc 열로 프레임마다 할당하는 함수를 찾음. `GC.Collect` 항목이 보이면 그 프레임에 GC가 돈 것.
- Profiler > Memory: GC Used Memory / GC Reserved Memory(확보된 힙 크기)를 비교해 단편화나 힙 증가를 확인함.
- Memory Profiler 패키지 : 관리 힙의 구성, 빈 공간, 어떤 객체가 메모리를 차지하는지 스냅샷으로 분석.
- 코드에서 : `System.GC.GetTotalMemory(false)`, `UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()`, `GetMonoHeapSizeLong()`