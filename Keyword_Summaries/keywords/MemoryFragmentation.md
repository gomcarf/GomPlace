# [메모리 단편화(Memory Fragmentation)](../KeywordsList.md)

<img src="../Images/image201.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 빈 공간의 합은 충분하지만 연속된 큰 공간이 없어 할당하지 못하는 상태 |
| 종류 | 외부 단편화(객체 사이 빈틈), 내부 단편화(할당 블록 안의 남는 공간) |
| 주요 원인 | 크기가 다른 객체의 잦은 생성·해제, 커지는 배열, 문자열 연결, 고정된 객체 |
| .NET 일반 힙(SOH) | GC가 압축해서 단편화가 거의 자동 해결 |
| LOH | 85,000바이트 이상 객체, 기본적으로 압축 안 함 → 단편화의 주원인 |
| LOH 압축 | `GCSettings.LargeObjectHeapCompactionMode = CompactOnce` + `GC.Collect()` |
| 고정 객체 | `fixed`, `GCHandle`은 압축을 방해 → 짧게 사용, .NET 5+ POH 활용 |
| Unity | Boehm GC, 비압축·비세대 → 단편화가 남고 힙이 커짐 |
| 예방 | 오브젝트 풀링, `ArrayPool<T>`, 용량 미리 지정, `StringBuilder`, struct·`Span<T>`, NonAlloc API |
| 확인 도구 | `GC.GetGCMemoryInfo().FragmentedBytes`, dotnet-counters, Unity Profiler·Memory Profiler |
| 주의 | `GC.Collect()` 남발 금지, 메모리 누수와 구분할 것 |

## 정의

- 빈 메모리가 작은 조각으로 흩어져 있어서, 빈 공간의 합은 충분한데도 큰 객체를 넣을 연속된 공간이 없는 상태

```csharp
[객체A][빈칸][객체B][빈칸][객체C][빈칸][객체D][빈칸]
 → 빈칸 4개를 합치면 4칸이지만, 3칸짜리 배열은 넣을 곳이 없음 
```

- 이렇게 되면 런타임은 운영체제에서 메모리를 새로 더 받아 힙을 키우게 되고, 심하면 `OutOfMemoryException`이 발생

## 종류

- 외부 단편화 : 객체 사이사이에 빈 공간이 흩어진 상태. 보통 "단편화"라고 하면 이것을 의미함.
- 내부 단편화 : 할당 받은 블록 안에서 실제로 쓰지 않고 남는 공간. 예를 들어 `List<T>`의 내부 배열에서 `Count`보다 `Capacity`가 훨씬 큰 경우

## 발생하는 이유

1. 크기가 다른 객체를 자주 만들고 버리면 버려진 자리마다 크기가 제각각인 빈칸이 남음.
2. 오래 사는 객체와 금방 사라지는 객체가 섞여 있으면, 사라진 객체 자리만 구멍으로 남음.
3. 크기가 점점 커지는 배열 : `List<T>`는 용량이 부족하면 2배 크기의 새 배열을 만들고 기존 배열은 버림. 버려진 배열 자리가 구멍이 됨.
4. 문자열 이어 붙이기 : `string`은 불변이라 `+=`할 때마다 새 문자열을 만듦.
5. 고정(pinning)된 객체 : GC가 옮길 수 없어서 그 주변 공간을 정리하지 못함.

## .NET에서의 특징

### **GC가 압축(Compaction)을 함**

- .NET의 GC는 표시(Mark) → 정리(Sweep) → 압축(Compact) 순서로 동작.
- 압축 단계에서 살아 있는 객체를 한쪽으로 모으고 참조 주소를 고쳐 줌. 그래서 일반 힙(SOH, Small Object Heap)에서는 단편화가 자동으로 거의 해결됨.
- C/C++처럼 `malloc`/`free`를 직접 쓰는 언어에 비해 큰 장점.

### **세대(Generation) 구조**

- 0세대 : 새로 만든 객체. 가장 자주 수집되고 압축됨.
- 1세대 : 0세대에서 살아남은 객체.
- 2세대 : 오래 살아남은 객체. 가끔 수집됨.

대부분의 객체는 0세대에서 금방 사라지므로 압축 비용이 작음.

### **LOH(대형 객체 힙)는 기본적으로 압축하지 않음**

- 85,000바이트 이상의 객체는 LOH(Large Object Heap)에 따로 할당됨. 예를 들어 `int[21250]`(약 85KB) 정도면 LOH로 감.
- 큰 객체를 옮기는 비용이 크기 때문에 LOH는 기본적으로 압축하지 않음. 그래서 .NET에서 단편화 문제는 대부분 LOH에서 생김.
- 또 LOH는 2세대와 함께 수집되므로 큰 배열을 자주 만들고 버리면 비싼 전체 GC가 자주 일어남.
- 필요하면 다음 GC 한 번에만 LOH 압축을 요청할 수 있습니다.

```csharp
usingSystem.Runtime;
GCSettings.LargeObjectHeapCompactionMode =
    GCLargeObjectHeapCompactionMode.CompactOnce;
GC.Collect();   // 이번 수집에서 LOH도 압축하고 설정은 기본값으로 돌아감
```

다만 비용이 크므로 로딩 화면처럼 멈춰도 되는 시점에만 사용 권장.

### **고정(Pinning)된 객체**

- `fixed` 문이나 `GCHandle.Alloc(obj, GCHandleType.Pinned)`로 고정한 객체는 GC가 옮길 수 없음.
- 오래 고정하면 압축이 막혀 단편화가 생김.
- .NET 5부터는 고정용 객체를 따로 모아 두는 POH(Pinned Object Heap)가 있음.

```csharp
byte[] buf = GC.AllocateArray<byte>(4096, pinned: true);  // POH에 할당
```

## Unity에서의 특징 (중요)

Unity(Mono/IL2CPP)는 .NET의 GC가 아니라 Boehm GC를 사용. 이 GC는 세대 구분이 없고, 객체를 옮기지 않음(비압축).

- 한번 생긴 빈틈이 정리되지 않고 그대로 남음.
- 큰 객체를 넣을 연속 공간이 없으면 힙을 늘리고, 늘어난 힙은 잘 줄어들지 않음.
- 그래서 Unity에서는 "할당 자체를 줄이는 것"이 일반 .NET보다 훨씬 중요.

Unity 2019부터 있는 Incremental GC 옵션은 GC 작업을 여러 프레임에 나눠 끊김(스파이크)을 줄여 줄 뿐, 압축은 하지 않으므로 단편화를 해결하지는 않음. (Unity는 장기적으로 .NET CoreCLR로 옮기는 작업을 진행 중이지만, 현재 버전에서는 이 특성을 전제로 코드를 짜는 것이 안전.)

## 예방 방법

### **오브젝트 풀링**

- 총알, 이펙트, 적처럼 자주 생기고 사라지는 객체는 미리 만들어 두고 재사용.

```csharp
// Unity 2021+var pool = newUnityEngine.Pool.ObjectPool<Bullet>(
    () => Instantiate(prefab),
    b => b.gameObject.SetActive(true),
    b => b.gameObject.SetActive(false));
```

### **`ArrayPool<T>`로 큰 버퍼 재사용**

- 특히 LOH에 갈 만한 큰 배열에 효과가 큼.

```csharp
byte[] buf = ArrayPool<byte>.Shared.Rent(100_000);
try { /* 사용 */ }
finally { ArrayPool<byte>.Shared.Return(buf); }
```

### **컬렉션 용량 미리 지정**

```csharp
var list = newList<Enemy>(200);   // 커질 때마다 배열을 다시 만드는 일 방지
```

### **문자열은 `StringBuilder`**

- 반복문에서 `+=` 대신 `StringBuilder`를 재사용.

### **작은 임시 데이터는 struct, `Span<T>`, `stackalloc`**

- 힙을 쓰지 않으므로 단편화와 무관.

### **프레임마다 할당하지 않기 (Unity)**

- `Update` 안에서 `new`, LINQ, 문자열 연결, 박싱을 피하고, `Physics.RaycastNonAlloc`처럼 NonAlloc API를 사용.
- `GetComponent` 결과는 `Awake`/`Start`에서 캐싱.

### **고정은 짧게**

- `fixed` 블록은 최대한 짧게 쓰고, 오래 고정해야 하면 POH를 사용.

## 확인 방법

### **.NET**

```csharp
var info = GC.GetGCMemoryInfo();
Console.WriteLine($"힙 크기:{info.HeapSizeBytes}");
Console.WriteLine($"단편화된 바이트:{info.FragmentedBytes}");
```

- `dotnet-counters`: GC 횟수, 힙 크기, LOH 크기를 실시간으로 확인
- `dotnet-gcdump`, PerfView, Visual Studio 진단 도구

### **Unity**

- Profiler의 Memory / CPU 모듈에서 GC Alloc 열을 확인해 프레임마다 할당이 생기는 코드를 찾음.
- Memory Profiler 패키지로 관리 힙의 크기와 빈 공간을 확인.