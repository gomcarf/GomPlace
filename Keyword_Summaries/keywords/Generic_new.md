# [제네릭 제약 조건 - new()](../KeywordsList.md)

<img src="../Images/image222.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **의미** | T는 매개변수 없는 public 생성자를 가져야 함 |
| **가능해지는 것** | `new T()`, `new T { 속성 = 값 }` |
| **할 수 없는 것** | `new T(인수)` |
| **위치** | 제약 목록의 맨 뒤 |
| **함께 못 쓰는 것** | `struct`, `unmanaged` (이미 포함) |
| **관련 에러** | CS0304(제약 없음), CS0310(조건 불만족), CS0417(인수 전달), CS0401(순서) |
| **인수가 필요하면** | `Func<T>`로 만드는 방법을 받기 |

## 정의

- where T : new()는 T가 매개변수 없는 public 생성자를 가져야 한다는 제약
- 이 제약이 있어야 제네릭 안에서 new T()로 객체를 만들 수 있음

```csharp
T Create<T>() where T : new() => new T();

var list = Create<List<int>>();   // ✓
```

## 특징

| 들어올 수 있음 | 들어올 수 없음 (CS0310) |
| --- | --- |
| 생성자를 하나도 쓰지 않은 클래스 (자동 생성됨) | 매개변수 있는 생성자만 가진 클래스 |
| `public Item() { }`가 있는 클래스 | 생성자가 `private`인 클래스 |
| 모든 구조체 (`int`, `Vector3`) | `abstract` 클래스, 인터페이스 |
| `List<int>` 등 | `string`, 배열 |
- 인수는 넘길 수 없음. `new T("검")`은 CS0417 에러.
- 생성만 보장. T의 멤버를 쓰려면 부모 클래스나 인터페이스 제약이 더 필요.
- 제약 목록의 맨 뒤에 씀.

## 기능

#### 1. 타입만 지정해 객체 만들기

```csharp
class StateMachine
{
    State _current;

    public void Change<T>() where T : State, new()
    {
        _current?.Exit();
        _current = new T();
        _current.Enter();
    }
}

fsm.Change<AttackState>();
```

상태를 새로 추가해도 `StateMachine`은 고칠 필요가 없음. 팩토리의 긴 switch 문을 없앨 때도 같은 방법을 씀.

#### 2. 없으면 만들어서 돌려주기

```csharp
class StateCache
{
    readonly Dictionary<Type, State> _cache = new();

    public T Get<T>() where T : State, new()
    {
        if (!_cache.TryGetValue(typeof(T), out var s))
            _cache[typeof(T)] = s = new T();
        return (T)s;
    }
}
```

상태를 바꿀 때마다 새 객체를 만들지 않아 할당도 줄어듦. 대신 재사용하므로 `Enter()`에서 값을 초기화해야 함.

#### 3. 만든 뒤 값 채우기

```csharp
T Make<T>(string name) where T : Item, new() => new T { Name = name };
```