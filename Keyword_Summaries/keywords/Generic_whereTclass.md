# [제네릭 제약 조건 - where T : class](../keywordsList.md)

<img src="../Images/image218.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **의미** | T는 참조 형식이어야 함 |
| **포함** | 클래스, 인터페이스, 배열, 델리게이트, string, record |
| **제외** | 구조체, enum, 기본 숫자 타입, `T?`(Nullable) |
| **가능해지는 것** | null 대입, `as T`, `==` 참조 비교 |
| **위치** | 제약 목록의 맨 앞 |
| **함께 못 쓰는 것** | `struct`, 부모 클래스 제약 |
| **위반 에러** | CS0452 |
| **주의** | `==`가 항상 참조 비교 |

## 정의

- where T : class는 T에 참조 형식만 올 수 있도록 제한하는 제약
- 이름은 class지만 클래스만 뜻하지 않고 인터페이스, 배열, 델리게이트, string도 모두 포함

```csharp
class Cache<T> where T : class { }

new Cache<Player>();   // ✓
new Cache<string>();   // ✓
new Cache<int>();      // ❌ CS0452: 참조 형식이어야 함
```

## 특징

| 들어올 수 있음 | 들어올 수 없음 |
| --- | --- |
| 클래스 (`Player`), `string` | `int`, `float`, `bool` |
| 인터페이스 (`IDamageable`) | 구조체 (`Vector3`) |
| 배열 (`int[]`, 요소가 값 형식이어도 됨) | 열거형 |
| 델리게이트 (`Action`), `record` | `int?` (Nullable도 값 형식) |
- `default(T)`가 항상 null. 그래서 "없음"을 null로 표현할 수 있음.
- T의 멤버가 늘어나지는 않음. `TakeDamage()` 같은 메서드를 쓰려면 인터페이스나 부모 클래스 제약이 더 필요.

## 기능

```csharp
class Cache<T> where T : class
{
    T _item;

    public T Convert(object o) => o as T;        // ① as로 변환 (실패하면 null)
    public void Clear() => _item = null;         // ② null 대입
    public bool IsSame(T other) => _item == other;   // ③ 참조 비교
}
```

| 코드 | 제약 없음 | `class` | `struct` |
| --- | --- | --- | --- |
| `T x = null;` | ✗ CS0403 | ✓ | ✗ |
| `obj as T` | ✗ CS0413 | ✓ | ✗ |
| `a == b` | ✗ CS0019 | ✓ 참조 비교 | ✗ |
| `default(T)` | 타입에 따라 다름 | 항상 null | 0으로 채운 값 |

## 대표적인 사용처

- `ObjectPool<T>` (Unity) : 풀링은 같은 객체를 돌려쓰는 것이라 참조 형식이어야 의미가 있음.
- `WeakReference<T>`: 참조를 약하게 잡는 기능.
- 서비스 로케이터 : 등록되지 않았을 때 null을 돌려줄 수 있음.

```csharp
public static class Services
{
    static readonly Dictionary<Type, object> _map = new();

    public static void Register<T>(T service) where T : class => _map[typeof(T)] = service;
    public static T Get<T>() where T : class
        => _map.TryGetValue(typeof(T), out var s) ? (T)s : null;
}
```