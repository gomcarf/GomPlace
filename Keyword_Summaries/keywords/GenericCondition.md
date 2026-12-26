# [제네릭 제약조건](../KeywordsList.md)

<img src="../Images/image217.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | T에 올 수 있는 타입을 제한하는 조건 |
| **문법** | `where T : 조건1, 조건2` |
| **검사 시점** | 컴파일할 때 |
| **얻는 것** | T의 멤버 사용, `new T()`, 잘못된 사용 차단 |
| **순서** | 클래스 종류 → 인터페이스 → `new()` |
| **매개변수가 여러 개** | `where`를 각각 작성 |
| **선택 기준** | 실제로 쓰는 기능만큼만 최소로 |

## 정의

- T에 올 수 있는 타입을 제한하는 조건
- where T : 조건 형태로 씀
- 조건을 거는 대신, 컴파일러가 "T는 이 조건을 만족한다"고 믿게 되어 T의 기능을 쓸 수 있음.

```csharp
void Hit<T>(T target) where T : IDamageable
{
    target.TakeDamage(10);   // T가 IDamageable이라고 보장되므로 호출 가능
}

Hit(enemy);     // ✓
Hit("문자열");  // ❌ CS0311: string은 IDamageable이 아님
```

## 특징

- 컴파일할 때 검사. 맞지 않는 타입은 실행 전에 걸러짐.
- 제약이 없으면 거의 아무것도 못 함. `ToString()`, `Equals()`처럼 모든 타입이 가진 멤버만 쓸 수 있음.
- 여러 개를 함께 걸 수 있고, 모두 만족해야 함.
- 타입 매개변수마다 따로 검.
- 박싱을 피할 수 있음. 구조체를 `IDamageable` 매개변수로 받으면 박싱되지만, `T : IDamageable`로 받으면 박싱되지 않음.

## 기능(제약 종류)

| 제약 | T의 조건 | 할 수 있게 되는 것 |
| --- | --- | --- |
| `struct` | null이 아닌 값 형식 | `T?`를 Nullable로 사용 |
| `class` | 참조 형식 | `null` 대입 |
| `new()` | public 기본 생성자 보유 | `new T()` |
| 부모 클래스 | 그 클래스 또는 자식 | 부모의 멤버 사용 |
| 인터페이스 | 해당 인터페이스 구현 | 인터페이스 멤버 사용 |
| `Enum` | 열거형 (C# 7.3) | enum 전용 메서드 작성 |
| `unmanaged` | 참조가 없는 값 형식 (C# 7.3) | 포인터, `stackalloc T[]` |
| `notnull` | null이 될 수 없는 타입 (C# 8) | Dictionary 키 등에 사용 |

## 조합 순서

```csharp
class Factory<T> where T : Item, IUsable, new() { }
//                         ①      ②        ③

class Table<K, V>
    where K : struct, Enum
    where V : class { }
```

1. `class`, `struct`, 부모 클래스 중 하나가 맨 앞
2. 인터페이스 (여러 개 가능)
3. `new()`는 맨 뒤

`struct`에는 기본 생성자가 이미 포함되므로 `new()`와 함께 쓸 수 없음.

## 알아두면 좋은 내용

#### 1. Unity에서 자주 쓰는 형태

```csharp
// 컴포넌트가 없으면 추가
static T GetOrAdd<T>(GameObject go) where T : Component
    => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

// 싱글톤: T가 자기 자신을 상속한 타입이도록 제한
public abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
{
    public static T Instance { get; private set; }
    protected virtual void Awake() => Instance = (T)this;
}
public class GameManager : Singleton<GameManager> { }
```

#### 2. Unity 오브젝트에는 `class` 대신 `Component`나 `UnityEngine.Object`

```csharp
bool IsDead<T>(T obj) where T : class  => obj == null;               // ✗ 파괴된 객체를 못 알아봄
bool IsDead2<T>(T obj) where T : UnityEngine.Object => obj == null;  // ✓
```

`class` 제약에서는 `==`가 단순 참조 비교라서 `Destroy`된 오브젝트를 null로 판단하지 못함. `UnityEngine.Object` 제약을 걸면 Unity의 `==`가 쓰임.

#### 3. `new()`로 MonoBehaviour는 만들 수 없음

컴파일은 되지만 정상적인 컴포넌트가 만들어지지 않음. MonoBehaviour는 `AddComponent<T>()`나 `Instantiate(prefab)`로 만드는 거 추천.

#### 4. 생성자에 인수가 필요하면 `Func`

`new()`는 매개변수 없는 생성자만 보장. 인수가 필요하면 만드는 방법을 받으면 됨.

```csharp
T Create<T>(Func<T> factory) => factory();
var sword = Create(() => new Weapon("검", 10));
```

#### 5. 제약만 다른 오버로드는 만들 수 없음

```csharp
void Save<T>(T v) where T : struct { }
void Save<T>(T v) where T : class { }    // ❌ CS0111: 같은 메서드로 취급
```

제약은 메서드 시그니처에 포함되지 않음. 이름을 다르게 지어야 됨.

#### 6. 제약이 필요 없는 경우도 많음

```csharp
void Hit<T>(T target) where T : IDamageable { target.TakeDamage(10); }
void Hit(IDamageable target) { target.TakeDamage(10); }   // 이걸로 충분할 때가 많음
```

T를 그대로 반환하거나, 구조체의 박싱을 피하거나, `List<T>`처럼 타입을 이어서 써야 할 때 제네릭이 필요. 그렇지 않으면 인터페이스 매개변수가 더 단순함.