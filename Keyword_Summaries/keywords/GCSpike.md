# [GC 스파이크 방지 대책](..KeywordsList.md)

<img src="../Imsges/image180.png" width=600></img>

| 구분 | 핵심 내용 |
| --- | --- |
| 정의 | GC가 메모리를 회수하는 동안 실행이 멈춰 프레임·응답 시간이 순간적으로 튀는 현상 |
| 근본 원인 | GC 자체가 아니라 반복적인 힙 할당(문자열, 박싱, LINQ, 람다, new, Instantiate) |
| 특징 | .NET은 세대별 GC(Gen0~2, 85KB 이상은 LOH) / Unity는 Boehm GC(비세대·비압축) |
| 대책 ① 할당 줄이기 | 캐싱, `Clear()` 재사용, `StringBuilder`, `CompareTag`, NonAlloc API |
| 대책 ② 풀링 | `ObjectPool<T>`, `ArrayPool<T>`: 생성·파괴 대신 재사용 |
| 대책 ③ 값 타입·스택 | `struct`, `Span<T>`, `stackalloc`, `ValueTask` |
| 대책 ④ GC 제어 | Incremental GC, 로딩 때 `GC.Collect()`, `GCMode`, `LatencyMode` |
| 측정 도구 | Unity Profiler(GC Alloc), Memory Profiler, dotnet-counters, BenchmarkDotNet |
| 목표 | 게임플레이 중 프레임당 할당 0바이트 |

## 정의

- GC가 실행되는 동안 프로그램 실행이 잠시 멈추거나 크게 느려져서 프레임 시간이나 응답 시간이 순간적으로 튀는 현상
- 원인은 불필요한 힙 할당이 반복되는 것

## 발생 원리

- Stop-the-world : 수집하는 동안 관리 스레드가 일시 정지할 수 있어서 그 시간이 그대로 프레임 지연이 됨.
- .NET(CoreCLR)은 세대별 GC. Gen0 → Gen1 → Gen2 순서로 승격되는데, Gen0 수집은 빠르지만 Gen2(Full GC)는 느림. 85,000바이트 이상인 객체는 LOH(Large Object Heap)에 할당되고, LOH는 Gen2와 함께 수집되기 때문에 큰 배열을 반복해서 만들면 특히 위험함.
- Unity(Mono/IL2CPP)는 Boehm GC를 씀. 세대 구분도 메모리 압축도 없어서 수집할 때 힙 전체를 훑고, 단편화도 생기기 쉬움. 그래서 Unity에서는 할당을 줄이는 것이 가장 확실한 대책.
- 할당이 몰래 생기는 대표 패턴
    - 문자열 결합(`"Score: " + score`), `ToString()`, `Debug.Log`
    - 박싱: 값 타입을 `object`나 인터페이스로 넘길 때
    - LINQ, 변수를 캡처하는 람다·클로저
    - `params` 배열
    - 배열을 반환하는 API(`GetComponents`, `Physics.RaycastAll`, `mesh.vertices`)
    - 코루틴 안의 `yield return new WaitForSeconds(...)`
    - `Instantiate` / `Destroy` 반복

## 주요 대책

#### 1. 할당 줄이기 (가장 중요)

```csharp
// ❌ 매 프레임 할당
void Update() { var enemies = GetComponentsInChildren<Enemy>(); }

// ✅ 캐싱 + 재사용
readonly List<Enemy> _buf = new();
void Update() { _buf.Clear(); GetComponentsInChildren(_buf); }
```

- 컴포넌트, 배열, 리스트는 미리 만들어 두고 `Clear()`해서 재사용.
- 문자열은 `StringBuilder`를 쓰고, UI 텍스트는 값이 바뀔 때만 갱신.
- `tag == "Player"` 대신 `CompareTag("Player")`를 씀.
- `Physics.RaycastNonAlloc`처럼 이름에 NonAlloc이 붙은 API를 씀.
- `WaitForSeconds`는 필드에 캐싱해서 재사용.

#### 2. 오브젝트 풀링

총알, 이펙트, 적처럼 자주 생겼다 사라지는 객체는 미리 만들어 두고 꺼내 쓰고 반납.

- Unity 2021 이상: `UnityEngine.Pool.ObjectPool<T>`
- .NET: `ArrayPool<T>.Shared.Rent()` / `Return()`
- 반납할 때 상태를 반드시 초기화해야 하고, 로딩 단계에서 미리 채워 두면(워밍업) 게임 중 첫 생성 스파이크도 막을 수 있음.

#### 3. 값 타입·스택 활용

- 작고 수명이 짧은 데이터는 `struct`로 만듦.
- `Span<T>`나 `stackalloc`을 쓰면 힙을 쓰지 않고 임시 버퍼를 만들 수 있음.
- 동기적으로 끝나는 경우가 많은 비동기 메서드는 `ValueTask`로 할당을 줄임.
- 큰 struct는 `in`/`ref`로 넘겨서 복사 비용을 피함.

#### 4. GC 설정과 타이밍 제어

- Unity Incremental GC(Player Settings에서 켬)는 GC 작업을 여러 프레임에 나눠서 한 번에 크게 튀는 것을 완화함.
- 안전한 시점에 수동 수집: 로딩 화면이나 씬 전환 때 `GC.Collect()`를 호출합니다. 게임플레이 중에는 호출하지 않음.
- Unity `GarbageCollector.GCMode = Disabled`로 전투 구간 같은 곳에서 GC를 잠시 끌 수 있음. 대신 그동안 메모리가 계속 늘어나므로 할당이 거의 없을 때만 써야 함.
- .NET에서는 `GCSettings.LatencyMode = SustainedLowLatency`, `GC.TryStartNoGCRegion()` 등으로 지연에 민감한 구간을 보호할 수 있음.