# [이벤트](../KeywordsList.md)

<img src="../Images/image208.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 어떤 일이 일어났을 때 구독자들에게 알리는 멤버, 델리게이트 기반 |
| 선언 | `public event Action<int> OnHpChanged;` |
| 발생 | 소유 클래스 안에서 `OnHpChanged?.Invoke(hp);` |
| 구독·해제 | `+=` / `-=` (외부에서 가능한 것은 이것뿐) |
| 델리게이트와 차이 | 외부에서 `=` 대입, 직접 호출 불가 → 캡슐화 |
| 패턴 | 옵저버 패턴, 발행자와 구독자의 느슨한 결합 |
| 실행 방식 | 동기, 구독 순서대로, 예외 발생 시 뒤 구독자 실행 안 됨 |
| .NET 표준 | `EventHandler<TEventArgs>`, `(sender, e)`, `protected virtual OnXxx()` |
| Unity 관례 | `event Action<T>` + `On` 접두사 |
| 접근자 | `add` / `remove`로 구독 동작 직접 정의 가능 |
| 선언 위치 | 클래스, 구조체, 인터페이스, static 가능 |
| 주의 ① | 해제 누락 → 메모리 누수, `OnEnable`/`OnDisable`에서 짝 맞추기 |
| 주의 ② | 람다로 구독하면 해제 불가, 중복 구독 시 중복 호출 |
| 주의 ③ | 구독자가 없으면 null → `?.Invoke()` |
| Unity 선택지 | C# event, UnityEvent, ScriptableObject 이벤트 채널 |

## 정의

- 어떤 일이 일어났을 때 관심 있는 다른 객체들에게 알려주는 클래스 멤버
- 내부적으로는 델리게이트를 사용하고, 여기에 `event`키워드를 붙여 외부에서는 구독(+=)과 해제(-=)만 할 수 있도록 제한한 것
    - 발행자(Publisher) : 이벤트를 가지고 있고 발생시키는 쪽(예: Player)
    - 구독자(Subscriber) : 이벤트에 메서드를 등록해 알림을 받는 쪽(예: HP바 UI, 사운드, 업적 시스템)
- 이 구조를 디자인 패턴에서는 옵저버(Observer) 패턴

```csharp
public class Player
{
    public event Action<int> OnHpChanged;   // 이벤트 선언

    private int hp = 100;
    public void TakeDamage(int damage)
    {
        hp -= damage;
        OnHpChanged?.Invoke(hp);            // 이벤트 발생
    }
}

public class HpBar
{
    public HpBar(Player player)
    {
        player.OnHpChanged += UpdateBar;    // 구독
    }
    void UpdateBar(int hp) => Console.WriteLine($"HP: {hp}");
}
```

## 델리게이트와의 차이

- `event` 없이 델리게이트 필드를 `public`으로 공개하면 외부에서 위험한 일이 가능.

```csharp
public Action<int> OnHpChanged;   // event 없음

// 외부 코드
player.OnHpChanged = MyHandler;   // ❌ 다른 구독자가 전부 사라짐
player.OnHpChanged(0);            // ❌ 아무나 "HP가 0이 됐다"고 거짓 알림
```

- `event`를 붙이면 컴파일러가 막아줌..

| 외부 클래스에서 | 델리게이트 필드 | `event` |
| --- | --- | --- |
| `+=` / `-=` (구독·해제) | 가능 | 가능 |
| `=` (덮어쓰기) | 가능 → 기존 구독자 전부 삭제 | 컴파일 오류 |
| 직접 호출 | 가능 → 아무나 발생시킴 | 컴파일 오류 (소유 클래스만 가능) |
| `= null`로 초기화 | 가능 | 컴파일 오류 (소유 클래스 안에서는 가능) |
- 즉, 이벤트는 "구독은 누구나, 발생은 소유자만"이라는 규칙을 보장하는 캡슐화 장치

## 특징

#### 느슨한 결합 (Loose Coupling)

- 발행자는 누가 구독하는지 알 필요가 없음.
- 예를 들어 플레이어가 맞았을 때 진동 효과를 추가하고 싶다면, `Player` 코드는 건드리지 않고 진동 클래스에서 `OnHpChanged`를 구독하기만 하면 됨.

#### 여러 구독자 (멀티캐스트)

- 델리게이트를 기반으로 하므로 여러 메서드를 연결할 수 있고, 구독한 순서대로 호출됨.

#### 동기 실행

- 이벤트를 발생시키면 구독자 메서드들이 그 자리에서, 같은 스레드에서, 하나씩 실행됨. 모두 끝나야 `Invoke()` 다음 줄로 넘어감.
    - 구독자 하나가 예외를 던지면 뒤의 구독자는 실행되지 않음.
    - 구독자 중 하나가 오래 걸리면 발행자도 그만큼 기다림.

#### 구독자가 없으면 null

- 아무도 구독하지 않은 이벤트는 `null`.
- 그래서 발생시킬 때는 항상 `?.Invoke()`를 사용.

#### 선언할 수 있는 곳

- 클래스, 구조체의 멤버
- 인터페이스에도 선언 가능.

```csharp
public interface IDamageable
{
    event Action<int> OnDamaged;
    void TakeDamage(int amount);
}
```

- `static` 이벤트도 가능. 객체 없이 `GameEvents.OnGameOver += ...`처럼 쓸 수 있어 편리하지만 누수 위험이 큼(아래 참고).

## .NET 표준 이벤트 패턴

- .NET 라이브러리는 정해진 형태를 따름.

```csharp
// 1. 전달할 데이터 클래스 (EventArgs 상속)
public class HpChangedEventArgs : EventArgs
{
    public int OldHp { get; }
    public int NewHp { get; }
    public HpChangedEventArgs(int oldHp, int newHp) { OldHp = oldHp; NewHp = newHp; }
}

public class Player
{
    // 2. EventHandler<T> 형식의 이벤트
    public event EventHandler<HpChangedEventArgs> HpChanged;

    // 3. protected virtual On + 이벤트명 메서드로 발생
    protected virtual void OnHpChanged(HpChangedEventArgs e)
        => HpChanged?.Invoke(this, e);

    public void TakeDamage(int d)
    {
        int old = hp; hp -= d;
        OnHpChanged(new HpChangedEventArgs(old, hp));
    }
    int hp = 100;
}

// 구독: (보낸 객체, 데이터) 형태
player.HpChanged += (sender, e) => Console.WriteLine($"{e.OldHp} → {e.NewHp}");
```

- `sender`: 이벤트를 발생시킨 객체
- `e`: 추가 정보. 보낼 데이터가 없으면 `EventHandler`와 `EventArgs.Empty`를 사용.
- 이름 관례 : 이벤트는 `HpChanged`, `Clicked`처럼 일어난 일을, 발생 메서드는 `OnHpChanged`처럼 On + 이벤트명으로 지음.
- `protected virtual`로 만들면 자식 클래스가 발생 동작을 확장할 수 있음.

Unity에서는 간결함과 할당 감소(매번 `EventArgs` 객체를 만들지 않음) 때문에 `public event Action<int> OnHpChanged;`처럼 `Action` + `On` 접두사 형태를 더 많이 사용함. 어느 쪽이든 프로젝트 안에서 통일하는 것이 중요함.

## 이벤트 접근자(`add`/`remove`)

- 속성의 `get`/`set`처럼 이벤트도 구독·해제 동작을 직접 정의할 수 있음.
- 구독 로그를 남기거나, 구독 시 현재 값을 바로 알려 주거나, 내부 이벤트를 다른 객체로 넘길 때 사용.

```csharp
private Action<int> onHpChanged;
public event Action<int> OnHpChanged
{
    add
    {
        onHpChanged += value;
        value(hp);                 // 구독하자마자 현재 HP 전달
    }
    remove { onHpChanged -= value; }
}
```

- 접근자를 직접 쓰면 필드처럼 `OnHpChanged?.Invoke()`로 호출할 수 없고, 내부 델리게이트(`onHpChanged`)를 호출해야 함.