# [숨은 할당](../KeywordsList.md)

<img src="../Images/image207.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | `new` 없이 컴파일러·런타임·API가 몰래 힙에 객체를 만드는 것 |
| 문제점 | 자주 반복되면 GC 빈도 증가 → 프레임 끊김, Unity(Boehm GC)에서 특히 치명적 |
| 박싱 | 값 형식 → `object`/인터페이스 변환 → 제네릭, `IEquatable<T>` |
| 문자열 | `+`, `$""`, `ToString()`, `Split` 등 → 바뀔 때만 갱신, `StringBuilder` |
| 클로저·델리게이트 | 캡처 람다, 메서드 그룹 변환, `+=` → 캐싱, `for` 루프 |
| LINQ | 반복자·델리게이트·`ToList()` → 뜨거운 경로에서는 `for` 루프 |
| `params` | 호출마다 배열 생성 → 고정 인수 오버로드 |
| 인터페이스 `foreach` | `IEnumerable<T>`로 순회 시 열거자 박싱 → 구체 형식으로 순회 |
| 코루틴·async | 상태 머신 객체, `new WaitForSeconds` → 캐싱 |
| Unity API | `RaycastAll`, `mesh.vertices`, `tag`, `name` → NonAlloc, `CompareTag`, 캐싱 |
| 컬렉션 증가 | 용량 초과 시 배열 재생성 → 생성 시 용량 지정 |
| 찾는 방법 | Unity Profiler GC Alloc·콜스택(개발 빌드), BenchmarkDotNet, Rider, SharpLab |
| 원칙 | 뜨거운 경로 0 할당, 재사용, 측정 후 최적화 |

## 정의

- 코드에 new를 직접 쓰지 않았는데도 컴파일러, 런타임, 라이브러리 API가 힙에 객체를 만드는 것
- 눈에 보이는 new List<int>()와 달리 코드만 봐서는 할당이 있는지 알기 어려워서 "숨은" 할당이라고 부름

```csharp
void Update()
{
    scoreText.text = "점수: " + score;       // 문자열 객체 새로 생성
    var target = enemies.Find(e => e.id == targetId); // 클로저 + 델리게이트 생성
    object boxed = score;                     // 박싱
}
```

- 위 코드에는 new가 하나도 없지만, 매 프레임 여러 개의 객체가 힙에 만들어짐

## 문제가 되는 이유

- 힙에 만든 객체는 나중에 GC가 회수해야 함. 한 번은 작아도 매 프레임 쌓이면 GC가 자주 돌고, 그때마다 프레임 끊김(스파이크)이 생김.
- 특히 Unity는 Boehm GC(비세대·비압축)를 쓰기 때문에 GC 한 번의 비용이 크고, 할당이 많을수록 단편화와 힙 증가도 심해짐.
- 모바일처럼 메모리와 CPU가 넉넉하지 않은 환경에서 체감이 큼.

반대로, 초기화 때 한 번 일어나는 할당은 대부분 문제되지 않음. 중요한 것은 자주 실행되는 코드(뜨거운 경로, hot path)의 할당.

## 숨은 할당의 주요 원인

1. 박싱 (Boxing)
- 값 형식(`int`, `float`, `struct`, `enum`)이 `object`나 인터페이스 형식으로 바뀌면 힙에 상자 객체가 생김.
    
    ```csharp
    object o = 10;                        // 박싱
    ArrayList list = new(); list.Add(5);  // 박싱
    IComparable c = 3.14f;                // 인터페이스로 변환 → 박싱
    string s = string.Format("{0}", hp);  // hp가 object로 박싱
    ```
    
- struct를 Dictionary 키로 쓸 때도 주의. `IEquatable<T>`를 구현하지 않으면 `Equals(object)`가 호출되며 박싱이 생기고, 기본 `ValueType.Equals`는 리플렉션까지 써서 느림.

```csharp
public struct GridPos : IEquatable<GridPos>
{
    public int x, y;
    public bool Equals(GridPos o) => x == o.x && y == o.y;
    public override int GetHashCode() => x * 31 + y;
}
```

1. 문자열 작업
- `string`은 불변이라 바꿀 때마다 새 객체가 생김.
    - `+` 연결, `$"{a}"` 보간, `ToString()`
    - `Substring`, `Split`, `ToLower`, `Replace`, `Trim`
    - `Enum.ToString()`
    - `Debug.Log`도 문자열과 로그 객체를 만듦. 빌드에서도 실행되므로 많은 로그는 제거하거나 조건부로 막아야 함.
1. 클로저와 람다
- 바깥 변수를 캡처한 람다는 캡처용 클래스 객체 + 델리게이트 객체를 만듦.

```csharp
int id = targetId;
var e = enemies.Find(x => x.id == id);   // 호출할 때마다 할당
```

- 메서드 이름으로 델리게이트를 만들 때(`Action a = DoWork;`)도 객체가 생김. 이벤트에 `+=`할 때도 새 델리게이트가 만들어짐.
1. LINQ
- `Where`, `Select`, `OrderBy` 등은 반복자 객체, 델리게이트, 중간 버퍼를 만듦. `ToList()`, `ToArray()`는 새 컬렉션까지 만듦. 편하지만 `Update` 안에서는 피하는 것이 좋음.
1. `params` 배열
- `params` 매개변수에 인수를 넘기면 매번 배열을 새로 만듦.

```csharp
Mathf.Max(a, b, c);          // params float[] → 배열 할당
Mathf.Max(Mathf.Max(a, b), c); // 고정 인수 오버로드 → 할당 없음
```

1. 인터페이스를 통한 `foreach` 
- `List<T>`를 직접 `foreach`하면 struct 열거자를 써서 할당이 없음.
- 하지만 `IEnumerable<T>`나 `IList<T>`처럼 인터페이스 형식으로 받아서 순회하면 열거자가 박싱됨.

```csharp
void A(List<Enemy> list)        { foreach (var e in list) { } } // 할당 없음
void B(IEnumerable<Enemy> list) { foreach (var e in list) { } } // 열거자 할당
```

(아주 오래된 Unity 버전의 Mono 컴파일러는 `List<T>`의 `foreach`에서도 할당이 있었지만 Unity 5.5에서 해결됨.)

1. 반복자, 코루틴, async
- `yield return`을 쓰는 메서드(코루틴 포함)는 호출할 때마다 상태 머신 객체를 만듦.
- `yield return new WaitForSeconds(1f);`는 매번 새 객체를 만듦.
- `async` 메서드는 상태 머신과 `Task` 객체를 만들 수 있음.
1. 배열·문자열을 반환하는 Unity API

| 할당이 생기는 API | 대안 |
| --- | --- |
| `Physics.RaycastAll`, `OverlapSphere` | `RaycastNonAlloc`, `OverlapSphereNonAlloc` |
| `GetComponents<T>()` | `GetComponents<T>(List<T>)` 재사용 리스트 |
| `mesh.vertices`, `mesh.uv` (접근할 때마다 복사) | 한 번 받아 캐싱, `GetVertices(List<Vector3>)` |
| `gameObject.tag == "Enemy"` | `CompareTag("Enemy")` |
| `gameObject.name` | 필요할 때만, 캐싱 |
| `Input.touches` | `Input.GetTouch(i)` + `touchCount` |
1. 컬렉션의 자동 확장
- `List<T>`, `Dictionary<K,V>`, `StringBuilder`는 용량이 차면 더 큰 내부 배열을 새로 만들고 복사.
- 대략적인 크기를 안다면 생성할 때 용량을 지정.
1. 그 밖에
- `Tuple<T1, T2>`(클래스)는 할당, `ValueTuple`(`(int, int)`)은 할당 없음
- 익명 형식(`new { a, b }`)은 클래스라 할당
- struct에서 `ToString()`, `GetHashCode()`를 재정의하지 않고 호출하면 박싱 가능

## 숨은 할당 찾는 방법

#### Unity

- Profiler > CPU Usage > Hierarchy에서 GC Alloc 열을 정렬해 할당하는 함수를 찾음.
- Call Stacks 옵션(GC.Alloc 콜스택 기록)을 켜면 어디서 할당했는지 추적할 수 있습니다. 더 자세히 보려면 Deep Profile을 씀(대신 느려짐).
- 에디터와 빌드 결과가 다를 수 있음. 예를 들어 `GetComponent<T>()`가 없는 컴포넌트를 찾으면 에디터에서만 경고용 객체를 할당함. 최종 판단은 개발 빌드(Development Build)에 프로파일러를 연결해서 하는 걸 추천.

#### .NET

- BenchmarkDotNet의 `[MemoryDiagnoser]`로 메서드별 할당량 측정
- `GC.GetAllocatedBytesForCurrentThread()`로 전후 비교
- Visual Studio 성능 프로파일러의 .NET Object Allocation Tracking
- Rider의 Heap Allocations Viewer는 코드 편집기에서 숨은 할당 위치를 바로 표시해 줌.
- SharpLab(sharplab.io)에 코드를 넣으면 컴파일러가 실제로 만든 코드(클로저 클래스, 박싱 명령 등)를 볼 수 있음.

## 줄이는 원칙

1. 뜨거운 경로에서는 0 할당을 목표. `Update`, `FixedUpdate`, 반복문, 자주 발생하는 이벤트 처리가 대상.
2. 만들고 버리지 말고 재사용 : 리스트는 필드로 두고 `Clear()`, 오브젝트는 풀링, `WaitForSeconds`와 델리게이트는 캐싱
3. 값이 바뀔 때만 갱신 : UI 텍스트는 점수가 변했을 때만 다시 만듦.
4. 제네릭 사용으로 박싱 방지, struct에는 `IEquatable<T>` 구현
5. NonAlloc API와 재사용 버퍼 사용
6. 최적화 전에는 반드시 프로파일러로 측정. 한 번만 실행되는 코드까지 무리하게 고치면 가독성만 나빠짐.

```csharp
// ❌ 매 프레임 할당
void Update()
{
    var near = enemies.Where(e => Vector3.Distance(e.pos, transform.position) < 5f).ToList();
    label.text = "적: " + near.Count;
}

// ✅ 할당 없음
readonly List<Enemy> near = new(32);
int lastCount = -1;
void Update()
{
    near.Clear();
    Vector3 p = transform.position;
    for (int i = 0; i < enemies.Count; i++)
        if ((enemies[i].pos - p).sqrMagnitude < 25f) near.Add(enemies[i]);

    if (near.Count != lastCount)          // 바뀔 때만 문자열 생성
    {
        lastCount = near.Count;
        label.text = "적: " + lastCount;
    }
}
```