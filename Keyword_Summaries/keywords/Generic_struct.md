# [제네릭 제약 조건 - struct](../keywordsList.md)

<img src="../Images/image220.png" width=600></img>

| 항목 | `struct` 제약 | `class` 제약 |
| --- | --- | --- |
| **받는 타입** | null이 아닌 값 형식 | 참조 형식 |
| **`T x = null;`** | ✗ | ✓ |
| **`T?`의 의미** | `Nullable<T>` (다른 타입) | 같은 타입 (컴파일러 경고용) |
| **`new T()`** | 항상 가능 | `new()` 제약 필요 |
| **`a == b`** | ✗ (`Equals` 사용) | 참조 비교 |
| **매개변수 전달** | 값 전체 복사 | 주소만 복사 |
| **위반 에러** | CS0453 | CS0452 |

## 정의

- `where T : struct`는 `T`에 null이 될 수 없는 값 형식만 올 수 있도록 제한하는 제약
- 직접 만든 구조체뿐 아니라 int, float, bool, enum도 모두 포함됨.

```csharp
class Grid<T> where T : struct { }

new Grid<int>();      // ✓
new Grid<Vector3>();  // ✓
new Grid<string>();   // ❌ CS0453: null이 될 수 없는 값 형식이어야 함
new Grid<int?>();     // ❌ CS0453
```

## 특징

| 들어올 수 있음 | 들어올 수 없음 |
| --- | --- |
| `int`, `float`, `bool`, `char` | 클래스, `string` |
| 구조체 (`Vector3`, `DateTime`) | 배열, 델리게이트 |
| 열거형 | 인터페이스 |
| 튜플 (`(int, string)`) | `int?` (null이 될 수 있어서 제외) |
- T는 절대 null이 아님. null 검사가 필요 없음.
- `new T()`를 항상 쓸 수 있음. `new()` 제약이 이미 포함되어 있음.
- 넘길 때 값 전체가 복사됨. 큰 구조체라면 `ref`나 `in`으로 받는 것을 고려.

## 기능(제약 덕분에 가능해지는 것)

#### 1. `T?`로 "없음"을 표현

```csharp
T? FindFirst<T>(List<T> list, Func<T, bool> ok) where T : struct
{
    foreach (T item in list)
        if (ok(item)) return item;
    return null;
}

int? r = FindFirst(scores, s => s < 10);
```

`default`를 돌려주면 0점을 찾은 것인지, 못 찾은 것인지 구분할 수 없음. `struct` 제약이 있으면 `T?`가 `Nullable<T>`가 되어 null로 구분할 수 있음.

#### 2. 인터페이스를 박싱 없이 호출

```csharp
void Hit(IDamageable target) => target.TakeDamage(10);   // ✗ 구조체를 넘기면 박싱

void Hit<T>(ref T target) where T : struct, IDamageable  // ✓ 박싱 없음, 원본 수정
    => target.TakeDamage(10);

Hit(ref units[i]);   // units는 배열이어야 함
```

박싱되면 힙에 만든 복사본의 HP만 깎이고 원본은 그대로. 성능뿐 아니라 동작도 달라짐.

#### 3. 사용자가 값 형식을 쓰도록 강제

```csharp
public static class EventBus<T> where T : struct
{
    static event Action<T> _handlers;
    public static void Subscribe(Action<T> h) => _handlers += h;
    public static void Publish(T e) => _handlers?.Invoke(e);
}
```

이벤트를 구조체로만 만들게 하면, 이벤트를 발행할 때마다 생기는 힙 할당을 막을 수 있음.

## 함께 쓰는 규칙

| 조합 | 결과 |
| --- | --- |
| `struct, IDamageable` | ✓ `struct`가 맨 앞 |
| `struct, Enum` | ✓ 열거형만 받기 |
| `struct, new()` | ✗ CS0451 (이미 포함) |
| `struct, class` | ✗ 서로 모순 |

## 알아두면 좋은 내용

#### ① 두 값을 비교하는 방법

```csharp
bool Same<T>(T a, T b) where T : struct
    => EqualityComparer<T>.Default.Equals(a, b);
```

`==`는 모든 구조체에 정의되어 있지 않아 쓸 수 없음. 이 방법은 T가 `IEquatable<T>`를 구현했다면 박싱도 생기지 않음. 구현하지 않은 구조체는 박싱되므로 직접 구현해 두는 것이 좋음.

#### 2. 열거형 전용 메서드

```csharp
T RandomEnum<T>() where T : struct, Enum
{
    var values = (T[])Enum.GetValues(typeof(T));
    return values[UnityEngine.Random.Range(0, values.Length)];
}
var weather = RandomEnum<Weather>();
```

`Enum.GetValues`는 호출할 때마다 배열을 만듦. 자주 부른다면 결과를 저장해 두는 게 좋음.

#### 3. `struct`와 `unmanaged`의 차이

```csharp
struct Stat { public int Hp; }                      // struct ✓  unmanaged ✓
struct Named { public string Name; public int Hp; } // struct ✓  unmanaged ✗
```

`unmanaged`는 필드에 참조 형식이 하나도 없는 값 형식만 받음. `stackalloc T[]`나 포인터, 네이티브 메모리로 데이터를 복사할 때 필요. Unity의 `NativeArray<T>`는 선언상 `struct` 제약이지만, 참조가 든 구조체를 넣으면 에러가 남.

#### 4. 구조체를 수정할 때는 복사에 주의

```csharp
void Heal<T>(T unit) where T : struct, IHealable => unit.Heal(10);      // ✗ 복사본만 회복
void Heal<T>(ref T unit) where T : struct, IHealable => unit.Heal(10);  // ✓
```

#### 5. 언제 쓰면 좋을까

| 상황 | 추천 |
| --- | --- |
| `T?`로 "값 없음"을 돌려주고 싶다 | `struct` |
| 구조체의 박싱을 확실히 막고 싶다 | `struct, 인터페이스` |
| 할당 없는 이벤트·메시지를 강제하고 싶다 | `struct` |
| 단순히 값을 담거나 옮기기만 한다 | 제약 없이 `T` |