# [델리게이트](../KeywordsList.md)

<img src="../Images/image206.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 메서드를 가리키는 형식 안전한 참조 형식 (`System.MulticastDelegate` 상속) |
| 선언 | `delegate int Calc(int a, int b);` |
| 대입 방법 | 메서드 이름, 무명 메서드, 람다식 |
| 호출 | `op(1, 2)` / `op.Invoke(1, 2)` / null 대비 `op?.Invoke()` |
| 멀티캐스트 | `+=` 추가, `-=` 제거, 등록 순서대로 실행, 반환값은 마지막 것만 |
| 불변성 | `+=`, `-=`는 새 델리게이트 객체를 만듦 |
| 내장 형식 | `Action`(반환 없음), `Func`(마지막이 반환형), `Predicate<T>`(bool) |
| 주 용도 | 콜백, 전략 교체, LINQ 조건, 이벤트 |
| `event` | 외부에서는 `+=`, `-=`만 허용, 호출·덮어쓰기는 소유 클래스만 |
| 주의 ① | 구독 해제 누락 → 메모리 누수, Unity는 `OnEnable`/`OnDisable`에서 짝 맞추기 |
| 주의 ② | 람다는 `-=`로 해제 불가 → 변수에 담아 사용 |
| 주의 ③ | 클로저는 변수 자체를 캡처 (`for` 루프 변수 주의) |
| 주의 ④ | 캡처 람다·`+=`는 힙 할당 → 매 프레임 생성 금지, 캐싱 |
| Unity | 코드 통신은 C# `event`, 인스펙터 연결은 `UnityEvent` |

## 정의

- 메서드를 가리키는 형식 안전한 참조
- 메서드를 변수에 담고, 매개변수로 넘기고, 나중에 호출할 수 있게 해줌
- C/C++의 함수 포인터와 비슷하지만, 반환형과 매개변수가 맞는 메서드만 담을 수 있도록 컴파일러가 검사한다는 점이 다름.

```csharp
// 1. 선언: "int 두 개를 받아 int를 반환하는 메서드"를 담는 형식
public delegate int Calc(int a, int b);

// 2. 대입
int Add(int a, int b) => a + b;
Calc op = Add;

// 3. 호출
int result = op(3, 4);       // 7
int result2 = op.Invoke(3, 4); // 같은 뜻
```

- 델리게이트는 참조 형식(클래스)
- 선언하면 컴파일러가 System.MulticastDelegate를 상속한 클래스를 만들어줌.

## 메서드를 담는 방법

```csharp
Calc op;
op = Add;                                   // ① 메서드 이름 (메서드 그룹 변환)
op = new Calc(Add);                         // ② 명시적 생성 (옛날 방식)
op = delegate (int a, int b) { return a - b; }; // ③ 무명 메서드 (C# 2.0)
op = (a, b) => a * b;                       // ④ 람다식 (C# 3.0, 가장 많이 씀)
```

- 인스턴스 메서드를 담으면 델리게이트는 메서드와 함께 그 객체도 기억함.
- static 메서드도 담을 수 있음.

## 특징

#### 형식 안전

- 시그니처가 다른 메서드는 컴파일 오류로 막힘.

```csharp
string Hello(string s) => s;
// Calc op = Hello;   // 오류: 시그니처 불일치
```

#### 멀티캐스트 (여러 메서드 연결)

- `+=`로 메서드를 추가하고 `-=`로 뺄 수 있음. 호출하면 추가한 순서대로 모두 실행됨.

```csharp
Action onDie = null;
onDie += PlaySound;
onDie += AddScore;
onDie?.Invoke();       // PlaySound → AddScore 순서로 실행
onDie -= PlaySound;
```

- 반환값이 있는 델리게이트를 멀티캐스트하면 마지막 메서드의 반환값만 받음.
- 중간 메서드에서 예외가 발생하면 뒤의 메서드는 실행되지 않음.
- 연결된 메서드 목록은 `GetInvocationList()`로 확인할 수 있음.

#### 불변(Immutable)

- `+=`나 `-=`를 하면 기존 델리게이트를 수정하는 것이 아니라 새 델리게이트 객체를 만들어 대입. 그래서 호출 중에 목록이 바뀌어도 이미 시작된 호출에는 영향이 없음.

#### null일 수 있음

- 아무 메서드도 연결되지 않으면 `null`이므로, 호출할 때 `?.Invoke()`를 쓰는 것이 안전.
- `onDie()`처럼 바로 호출하면 `NullReferenceException`이 발생할 수 있음.

## 내장 델리게이트

.NET에는 자주 쓰는 모양의 제네릭 델리게이트가 이미 있습니다.

| 형식 | 의미 | 예시 |
| --- | --- | --- |
| `Action` | 매개변수 0~16개, 반환 없음 | `Action<string> log = s => Debug.Log(s);` |
| `Func<..., TResult>` | 매개변수 0~16개, 마지막 형식이 반환형 | `Func<int, int, int> add = (a, b) => a + b;` |
| `Predicate<T>` | T를 받아 `bool` 반환 | `Predicate<int> isEven = n => n % 2 == 0;` |

```csharp
List<int> nums = new() { 1, 2, 3, 4 };
int found = nums.Find(isEven);       // Predicate<int> 사용
var big = nums.Where(n => n > 2);    // Func<int, bool> 사용
```

- 직접 선언은 매개변수 이름이 의미를 전달해야 하거나 `ref`/`out` 매개변수가 필요할 때 정도만 함.

## 주요 활용

#### **콜백**

- 작업이 끝났을 때 실행할 코드를 넘김.

```csharp
void LoadData(Action<string> onComplete)
{
    string data = "...";
    onComplete?.Invoke(data);
}
LoadData(data => Debug.Log($"완료: {data}"));
```

#### **전략 교체**

- 동작을 실행 중에 바꿈.

```csharp
Func<float, float> damageFormula = d => d;
if (isCritical) damageFormula = d => d * 2f;
float dmg = damageFormula(10f);
```

#### **이벤트 (가장 중요한 용도)**

- `event` 키워드를 붙이면 델리게이트를 안전하게 외부에 공개할 수 있음.

```csharp
public class Player
{
    public event Action<int> OnHpChanged;
    int hp = 100;
    public void TakeDamage(int d)
    {
        hp -= d;
        OnHpChanged?.Invoke(hp);   // 호출은 소유 클래스만 가능
    }
}

// 외부(UI)
player.OnHpChanged += hp => hpText.text = hp.ToString();
// player.OnHpChanged = null;     // 오류: 외부에서 덮어쓰기 불가
// player.OnHpChanged(0);         // 오류: 외부에서 호출 불가
```

| 구분 | 일반 델리게이트 필드 | `event` |
| --- | --- | --- |
| 외부에서 `+=`, `-=` | 가능 | 가능 |
| 외부에서 `=` 대입 | 가능 (다른 구독자가 모두 사라짐) | 불가 |
| 외부에서 호출 | 가능 | 불가 |
- 외부 코드가 실수로 구독 목록을 지우거나 이벤트를 마음대로 발생시키는 것을 막아 주므로, 공개할 때는 `event`를 붙이는 것이 원칙.