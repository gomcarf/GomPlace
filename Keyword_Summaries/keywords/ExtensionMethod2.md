# [확장 메서드](../KeywordsList.md)

<img src="../Images/image202.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 기존 타입에 인스턴스 메서드처럼 호출되는 static 메서드를 추가 |
| **작성 규칙** | static 클래스(중첩·제네릭 ✗) + static 메서드 + 첫 매개변수에 `this` |
| **실체** | 컴파일러가 static 메서드 호출로 변환 |
| **가시성** | 확장 클래스의 네임스페이스를 `using`해야 보임 |
| **우선순위** | 인스턴스 메서드 > 확장 메서드 (기존 동작 덮어쓰기 불가) |
| **탐색 순서** | 가까운 범위(현재 namespace)부터, 모호하면 CS0121 |
| **null** | null에도 호출됨 → 메서드 안에서 처리 |
| **다형성** | 없음, 컴파일 타입 기준 |
| **접근 범위** | 대상 타입의 public(같은 어셈블리면 internal) 멤버만 |
| **struct** | 기본은 복사, `ref this`로 원본 수정, `in this`로 복사 없이 읽기 |
| **제네릭** | `where` 제약으로 대상 범위 제한, 박싱 회피 |
| **C# 14** | `extension` 블록으로 확장 속성과 static 멤버 가능 (Unity C# 9 ✗) |

## 정의

- 기존 타입의 코드를 고치거나 상속하지 않고, 그 타입에 원래 있던 인스턴스 메서드처럼 호출되는 메서드를 추가하는 C# 3.0 문법

```csharp
public static class StringExtensions                 // ① static 클래스
{
    public static bool IsBlank(this string s)        // ② static 메서드 + ③ 첫 매개변수에 this
        => string.IsNullOrWhiteSpace(s);
}

if (name.IsBlank()) { }      // string에 원래 있던 메서드처럼 호출
```

- 실제로는 컴파일러가 StringExtensions.IsBlank(name)이라는 평범한 static 호출로 바꿔 주는 것 ⇒ 문법 설탕(syntactic sugar)

## 특징

#### **1. 호출 해석 순서 : 인스턴스 메서드가 항상 우선**

컴파일러는 `obj.Foo()`를 다음 순서로 찾음.

1. 인스턴스 메서드가 있으면 무조건 그것을 사용. 확장 메서드는 후보에도 오르지 않음.
2. 없으면 확장 메서드를 찾음. 순서는 가까운 범위부터 : 현재 namespace → 바깥 namespace → 파일 맨 위 `using`
3. 같은 단계에서 여러 개가 맞으면 더 구체적인 타입이 선택됨. 예 : `this string`이 `this object`보다 우선.
4. 그래도 하나로 정할 수 없으면 CS0121(모호한 호출) 에러 발생. 이때는 `MyExt.Foo(obj)`처럼 static으로 직접 호출.

```csharp
class Player { public void Heal() { } }
static class PlayerExt { public static void Heal(this Player p) { } }

player.Heal();   // 항상 Player.Heal — 확장 메서드로 기존 동작을 덮어쓸 수 없음
```

→ 확장 메서드는 기능을 추가할 뿐, 기존 동작을 바꾸지는 못함. 안전장치이기도 함.

#### **2. null 객체에도 호출됨**

```csharp
public static bool IsNullOrEmpty<T>(this IList<T> list)
    => list == null || list.Count == 0;

List<int> items = null;
if (items.IsNullOrEmpty()) { }   // ✓ NullReferenceException 없음
```

- 실제 호출이 `Ext.IsNullOrEmpty(null)`이라서 호출 자체는 문제 없이 됨. 대신 메서드 안에서 null을 어떻게 처리할지 직접 정해야 함. 그대로 쓰면 메서드 안에서 예외 발생.

#### **3. 다형성이 없음 : 컴파일 타입으로 결정**

```csharp
static string Kind(this Enemy e) => "Enemy";
static string Kind(this Boss b)  => "Boss";

Enemy e = new Boss();
e.Kind();   // "Enemy" — 실제 객체가 Boss여도 변수 타입(Enemy) 기준으로 선택
```

- `virtual`/`override`와 달리 실행 시점의 실제 타입을 보지 않음. 다형성이 필요하면 확장 메서드가 아니라 가상 메서드나 인터페이스를 씀.

#### **4. 구조체 수신자 : 복사가 기본, `ref this`로 원본 수정**

```csharp
static void ClampY(this Vector3 v)     => v.y = 0;   // ✗ 복사본만 바뀜 → 원본 그대로
static void ClampY(ref this Vector3 v) => v.y = 0;   // ✓ 원본 직접 수정 (C# 7.2, struct만)
static float Area(in this Bounds b)    => b.size.x * b.size.z;   // ✓ 큰 struct를 복사 없이 읽기

pos.ClampY();                          // ref this는 변수에만 호출 가능
// transform.position.ClampY();        // ✗ 속성은 복사본을 돌려주므로 불가

// 가장 안전한 방식: "새 값을 반환"
static Vector3 WithY(this Vector3 v, float y) => new(v.x, y, v.z);
transform.position = transform.position.WithY(0);
```

#### **5. 제네릭 확장과 제약**

```csharp
public static T GetOrAdd<T>(this GameObject go) where T : Component
    => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();

var rb = gameObject.GetOrAdd<Rigidbody>();
```

- `where` 제약은 "어떤 타입에 이 확장 메서드가 붙을지"를 정하는 필터. 박싱을 피하는 도구로도 쓰임.

```csharp
static int Score(this IScorable s) => s.Points;                        // ✗ struct를 넘기면 매번 박싱
static int Score<T>(this T s) where T : IScorable => s.Points;         // ✓ 박싱 없음
```

## 기능

| 용도 | 예 |
| --- | --- |
| **수정할 수 없는 타입 확장** | `string`, `DateTime`, sealed 클래스, 외부 라이브러리 |
| **인터페이스에 공통 기능** | `IEnumerable<T>`에 붙은 LINQ (`Where`, `Select`, `Max`) |
| **반복 코드 줄이기** | `transform.ResetLocal()`, `color.WithAlpha(0.5f)` |
| **가독성 높은 체이닝** | `builder.AddLogging().AddDatabase().Build()` |
| **설정·등록 API** | ASP.NET Core의 `services.AddMyServices()` |
| **enum에 기능 추가** | `state.ToKorean()`, `direction.ToVector()` |