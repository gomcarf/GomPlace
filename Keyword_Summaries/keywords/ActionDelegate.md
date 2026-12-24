# [Action Delegate](../KeywordsList.md)

<img src="../Images/image210.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | `System` 네임스페이스의 내장 델리게이트, 반환값 없음(`void`) |
| 형태 | `Action`, `Action<T>`, ..., `Action<T1, ..., T16>` (매개변수 0~16개) |
| 장점 | 델리게이트를 직접 선언하지 않고 바로 사용 |
| 호출 | `a()`, `a.Invoke()`, null 대비 `a?.Invoke()` |
| 멀티캐스트 | `+=`로 연결, 등록 순서대로 실행 |
| 반공변성 | `in T` → `Action<object>`를 `Action<string>`에 대입 가능 |
| 형식 호환 | 시그니처가 같아도 다른 델리게이트 형식과 직접 대입 불가 |
| Func와 차이 | 반환값 있음 → `Func`, 없음 → `Action`, bool 판별 → `Predicate` |
| 주 용도 | 콜백, `event Action<T>`, `List.ForEach`, 명령 대기열, 키 매핑 |
| 제약 | `ref`, `out`, `params`, 기본값 불가 → 직접 `delegate` 선언 |
| 주의 ① | async 람다를 담으면 async void → `Func<Task>` 사용 |
| 주의 ② | 람다로 구독하면 해제 불가 → 메서드나 필드에 담아 사용 |
| 주의 ③ | 캡처 람다는 힙 할당 → 캐싱, `static` 람다 |
| Unity | `UnityAction`과 다른 형식 → `AddListener`에는 메서드 이름이나 람다로 감싸 전달 |

## 정의

- `Action`은 .NET이 `System` 네임스페이스에 미리 만들어 둔 내장 델리게이트 형식
- 반환값이 없는(void) 메서드를 담을 수 있고, 매개변수는 0개부터 16개까지 받을 수 있음.

```csharp
public delegate void Action();
public delegate void Action<in T>(T obj);
public delegate void Action<in T1, in T2>(T1 arg1, T2 arg2);
// ... Action<T1, ..., T16>까지
```

- 그래서 반환값이 없는 메서드를 담을 델리게이트가 필요할 때 직접 delegate를 선언하지 않고 바로 쓸 수 있음.

```csharp
// 직접 선언하던 방식
public delegate void HpChangedHandler(int hp);
public HpChangedHandler onHpChanged;

// Action 사용
public Action<int> onHpChanged;
```

## 형태별 사용법

```csharp
// 매개변수 없음
Action sayHello = () => Console.WriteLine("안녕");
sayHello();

// 매개변수 1개
Action<int> heal = amount => hp += amount;
heal(20);

// 매개변수 2개
Action<string, int> logDamage = (name, dmg) => Console.WriteLine($"{name}: {dmg}");
logDamage("슬라임", 15);

// 기존 메서드 연결
void Print(string msg) => Console.WriteLine(msg);
Action<string> printer = Print;
```

- 형식 매개변수 T1, T2, ...는 메서드 매개변수의 형식을 순서대로 나타냄.
- 반환 형식 자리는 없음.

## 특징

#### 반환값이 없음

- 반환값이 필요하면 `Func`를 써야 함.
- 다만 값을 반환하는 식을 `Action` 람다에 넣는 것은 허용되며, 이때 반환값은 버려짐.

```csharp
Action a = () => list.Remove(item);   // Remove는 bool을 반환하지만 버려짐
```

#### 델리게이트의 모든 기능을 가짐

- 참조 형식이며, 아무것도 담지 않으면 `null`. 호출할 때 `?.Invoke()`를 쓰면 안전.
- 멀티캐스트: `+=`로 여러 메서드를 연결하면 등록 순서대로 모두 실행됨.
- `+=`, `-=`를 할 때마다 새 델리게이트 객체가 만들어짐(불변).

#### 반공변성 (`in`)

- 형식 매개변수에 `in`이 붙어 있어서, 더 일반적인 형식을 받는 Action을 더 구체적인 형식의 Action에 대입할 수 있음.

```csharp
Action<object> printAny = o => Console.WriteLine(o);
Action<string> printStr = printAny;   // OK: string은 object이므로 처리 가능
```

#### 시그니처가 같아도 다른 델리게이트 형식과는 호환되지 않음

- 델리게이트는 모양이 아니라 형식 이름으로 구분됨.

```csharp
public delegate void MyHandler(int value);

Action<int> a = v => { };
// MyHandler h = a;            // ❌ 컴파일 오류
MyHandler h = new MyHandler(a);  // ✅ 감싸서 변환
MyHandler h2 = v => a(v);        // ✅ 람다로 감싸기
```

## Func, Predicate와 비교

| 형식 | 반환 | 예시 |
| --- | --- | --- |
| `Action<T>` | 없음 (`void`) | `Action<int> heal = n => hp += n;` |
| `Func<T, TResult>` | 있음 (마지막 형식 매개변수가 반환형) | `Func<int, int, int> add = (a, b) => a + b;` |
| `Predicate<T>` | `bool` | `Predicate<int> isEven = n => n % 2 == 0;` |
- 반환값이 있으면 Func, 없으면 Action

## 주요 활용

1. 콜백 (작업이 끝난 뒤 실행할 코드 전달)

```csharp
void LoadScene(string name, Action onLoaded)
{
    // ... 로딩
    onLoaded?.Invoke();
}
LoadScene("Stage1", () => Debug.Log("로딩 완료"));
```

1. 이벤트
- Unity에서 가장 많이 쓰는 형태.

```csharp
public class Player
{
    public event Action<int> OnHpChanged;
    public event Action OnDied;

    public void TakeDamage(int d)
    {
        hp -= d;
        OnHpChanged?.Invoke(hp);
        if (hp <= 0) OnDied?.Invoke();
    }
    int hp = 100;
}
```

1. 컬렉션 순회

```csharp
List<Enemy> enemies = ...;
enemies.ForEach(e => e.Stun(2f));
Array.ForEach(numbers, n => Console.WriteLine(n));
```

1. 동작을 값처럼 저장 (명령 대기열, 전략 교체)

```csharp
Queue<Action> commands = new();
commands.Enqueue(() => MoveTo(target));
commands.Enqueue(Attack);
while (commands.Count > 0) commands.Dequeue()();

Dictionary<KeyCode, Action> keyMap = new()
{
    { KeyCode.Space, Jump },
    { KeyCode.E, Interact },
};
```

1. 비동기·병렬 작업 실행

`Task.Run(Action)`, `Parallel.For(0, n, Action<int>)`처럼 .NET API의 매개변수로도 쓰임.