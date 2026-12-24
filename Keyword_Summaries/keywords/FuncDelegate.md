# [Func Delegate](../KeywordsList.md)

<img src="../Images/image212.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 반환값이 있는 메서드를 담는 내장 제네릭 델리게이트 |
| **형태** | `Func<T1, T2, ..., TResult>` |
| **반환 타입** | 마지막 타입 매개변수 (필수) |
| **매개변수 수** | 0~16개 |
| **담을 수 있는 것** | 람다, static 메서드, 인스턴스 메서드 |
| **호출** | `f(x)` 또는 `f.Invoke(x)`, null 대비는 `f?.Invoke(x)` |
| **반환값이 없으면** | `Action` 사용 |
| **주의** | 캡처 람다의 할당, 멀티캐스트 반환값, null 호출 |

## 정의

- 델리게이트는 메서드를 담을 수 있는 타입
- Func는 그중에서 반환값이 있는 메서드를 담도록 .NET이 미리 만들어 둔 제네릭 델리게이트

```csharp
Func<int, int, string> f = (a, b) => $"{a + b}점";
string s = f(2, 3);   // "5점"
```

- 꺾쇠 안의 마지막 타입이 항상 반환 타입이고, 그 앞은 모두 매개변수 타입

## 특징

- 매개변수는 0~16개이고, 반환 타입은 반드시 있어야 함. `Func<int>`는 입력 없이 int만 반환.
- `Func<void>`는 쓸 수 없음. 반환값이 없으면 `Action`을 씀.
- 람다와 기존 메서드를 모두 담음. 메서드를 담을 때는 `()` 없이 이름만 씀.
- 타입이 안전. 매개변수나 반환 타입이 맞지 않으면 컴파일 에러가 남.
- 참조 형식. 아무것도 담지 않으면 null이고, 그대로 호출하면 `NullReferenceException` 발생

```csharp
static int Double(int x) => x * 2;

Func<int, int> op = Double;    // 메서드 담기
int a = op(5);                 // 10
int b = op.Invoke(5);          // 10 (같은 호출)
int? c = op?.Invoke(5);        // op가 null이면 null
```

## 기능

| 용도 | 예 |
| --- | --- |
| **로직을 매개변수로 전달** | `CalcDamage(10, a => a * 2)` |
| **LINQ 조건·변환** | `Where(e => e.Hp > 0)`, `Select(e => e.Name)` |
| **객체 생성 위임** | `new ObjectPool<Bullet>(() => Instantiate(prefab))` |
| **상태 전이 조건** | `Func<bool> canAttack = () => dist < 2f;` |
| **코루틴 대기 조건** | `yield return new WaitUntil(() => isReady);` |
| **간단한 전략 교체** | `Dictionary<string, Func<int, int>>`에 계산식 저장 |

```csharp
int CalcDamage(int atk, Func<int, int> formula) => formula(atk);

CalcDamage(10, a => a);        // 기본: 10
CalcDamage(10, a => a * 2);    // 치명타: 20
```

- CalcDamage는 그대로 두고 계산법만 바꿀 수 있음. 전략 패턴을 클래스 없이 가볍게 쓰는 방법.