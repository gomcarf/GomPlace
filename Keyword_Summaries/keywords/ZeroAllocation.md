# [Zero-Allocation 기법](../KeywordsList.md)

<img src="../Images/image186.png" width=600></img>

| 할당 원인 | Zero-Allocation 기법 |
| --- | --- |
| `Instantiate`/`Destroy` 반복 | 오브젝트 풀링 (`ObjectPool<T>`) |
| 매 프레임 `new List`/배열 | 필드로 두고 `Clear()` 재사용 |
| 배열 반환 Unity API | NonAlloc, List를 받는 오버로드 |
| 임시 버퍼 | `ArrayPool<T>`, `Span<T>`, `stackalloc` |
| 값 형식 → object | 제네릭, `IEquatable<T>`, `CompareTag` |
| 캡처 람다, 메서드 그룹 | for 루프, 델리게이트 필드 캐싱, `static` 람다 |
| LINQ, 인터페이스 foreach | for 루프, 구체 타입으로 foreach |
| 문자열 결합 | 변경 시에만 갱신, `StringBuilder` 재사용, TMP `SetText` |
| `new WaitForSeconds` | static readonly 캐싱 |
| `params object[]` | 고정 인자 오버로드 사용 |

## 정의

- Zero-Allocation(할당 0) 기법은 자주 실행되는 코드(핫 패스)에서 힙 메모리를 할당하지 않도록 작성하는 최적화 기법
    - 핫 패스는 매 프레임 실행되는 Update, 큰 루프, 물리 콜백, 서버 요청 처리 같은 곳
    - 힙에 아무것도 새로 만들지 않으면 가비지 컬렉터(GC)가 치울 쓰레기가 생기지 않음. 그래서 GC 때문에 생기는 멈춤(스파이크)이 사라짐.
- 왜 필요한가
    1. `new`, 박싱, 문자열 결합 등으로 힙 할당이 생김.
    2. 할당이 쌓여 힙이 일정량 차면 GC가 실행됨.
    3. GC는 살아 있는 객체를 찾고 정리하는 동안 메인 스레드를 멈추게 할 수 있음.
    4. 그 프레임만 16.6ms(60fps 기준)를 넘어 화면이 순간 끊김. 이것이 GC 스파이크.

## 특징

| 원칙 | 설명 |
| --- | --- |
| **미리 만들고 재사용** | 생성은 `Awake`/`Start`나 로딩 시점에, 실행 중에는 재사용 |
| **값 형식·스택 활용** | `struct`, `Span<T>`, `stackalloc`은 힙을 쓰지 않음 |
| **숨은 할당 제거** | 박싱, 클로저, LINQ, 문자열, `params` 배열 |
| **핫 패스에만 적용** | 한 번 실행되는 코드까지 최적화할 필요는 없음 |
| **측정 먼저** | 감으로 하지 말고 Profiler로 실제 할당 위치를 확인 |

## 기능

#### 1. 오브젝트 풀링

```csharp
using UnityEngine.Pool;

ObjectPool<Bullet> _pool;
void Awake() => _pool = new ObjectPool<Bullet>(
    createFunc:      () => Instantiate(prefab),
    actionOnGet:     b => b.gameObject.SetActive(true),
    actionOnRelease: b => b.gameObject.SetActive(false),
    defaultCapacity: 32);

var b = _pool.Get();       // Instantiate 대신
_pool.Release(b);          // Destroy 대신
```

- 총알, 이펙트, 데미지 텍스트처럼 자주 생기고 사라지는 객체에 필수. Unity 2021.1부터 `UnityEngine.Pool`이 기본 제공됨.

#### 2. 컬렉션 재사용

```csharp
// ✗ 매 프레임 새 리스트
void Update() { var targets = new List<Enemy>(); ... }

// ✓ 필드로 두고 Clear
readonly List<Enemy> _targets = new(64);
void Update() { _targets.Clear(); ... }   // Clear는 용량(내부 배열)을 유지
```

#### 3. NonAlloc · 버퍼를 받는 API

```csharp
readonly Collider[] _hits = new Collider[32];
int count = Physics.OverlapSphereNonAlloc(pos, radius, _hits);
for (int i = 0; i < count; i++) { ... }

readonly List<Renderer> _renderers = new();
GetComponentsInChildren(_renderers);        // 배열 반환 버전 대신 List 채우기 버전
```

- Unity API 중 배열을 반환하는 것(`OverlapSphere`, `RaycastAll`, `GetComponents`)은 호출할 때마다 새 배열을 만듦. NonAlloc 버전이나 List를 받는 오버로드를 씀.

#### 4. ArrayPool · Span · stackalloc

```csharp
byte[] buf = ArrayPool<byte>.Shared.Rent(4096);   // 빌려 쓰기
try   { Read(buf); }
finally { ArrayPool<byte>.Shared.Return(buf); }   // 반드시 반납

Span<int> tmp = stackalloc int[16];               // 작은 임시 버퍼는 스택에
```

#### 5. 박싱 피하기

| ✗ 할당 | ✓ 대안 |
| --- | --- |
| `object o = hp;`, `ArrayList` | 제네릭 컬렉션, 제네릭 메서드 |
| `IEquatable<T>` 없는 struct를 Dictionary 키로 | `IEquatable<T>` 구현 |
| enum 키 Dictionary (구형 Mono) | 커스텀 `IEqualityComparer<TEnum>` |
| `gameObject.tag == "Enemy"` | `CompareTag("Enemy")` |
| `string.Format("{0}", n)` | `n.ToString()`, TMP `SetText` |

#### 6. 클로저 · 델리게이트

```csharp
// ✗ 외부 변수(id)를 캡처 → 클로저 객체 + 델리게이트 할당
var e = enemies.Find(x => x.Id == id);

// ✓ 핫 패스에서는 for 루프
Enemy found = null;
for (int i = 0; i < enemies.Count; i++)
    if (enemies[i].Id == id) { found = enemies[i]; break; }

// ✓ 메서드 그룹 → 델리게이트 변환도 매번 할당 (C# 9 기준) → 캐싱
Action _onHit;
void Awake() => _onHit = OnHit;
void Register() => button.Subscribe(_onHit);
```

- 캡처가 없는 람다는 컴파일러가 캐싱하지만, 캡처가 있으면 호출할 때마다 할당됨. C# 9의 `static` 람다를 쓰면 실수로 캡처하는 것을 컴파일러가 막아줌.

#### 7. LINQ · foreach

```csharp
// ✗ 핫 패스의 LINQ: 열거자, 델리게이트, 결과 리스트 할당
var alive = enemies.Where(e => e.Alive).ToList();

// ✓ for 또는 List/배열에 직접 foreach (구조체 열거자 → 할당 없음)
foreach (var e in enemies) { ... }            // List<T> 직접: OK

// ✗ 인터페이스로 받아서 foreach → 열거자 박싱
IEnumerable<Enemy> seq = enemies;
foreach (var e in seq) { ... }
```

- LINQ는 초기화나 에디터 툴처럼 드물게 실행되는 곳에서는 괜찮음.

#### 8. 문자열 · 코루틴

```csharp
// 문자열: 바뀔 때만 갱신 + 할당 없는 API
if (hp != _lastHp) { label.SetText("HP {0}", hp); _lastHp = hp; }

// 코루틴: yield 객체 캐싱
static readonly WaitForSeconds Wait1s = new(1f);
IEnumerator Tick() { while (true) { yield return Wait1s; ... } }   // new WaitForSeconds 반복 ✗
```

- `yield return null`은 할당이 없음. `StartCoroutine` 호출 자체는 할당이 생기므로 자주 시작하고 멈추지 않는 것이 좋음.