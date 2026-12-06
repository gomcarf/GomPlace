# [null 연산자(int?)](../KeywordsList.md)

<img src="../Images/image183.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **`int?`** | `Nullable<int>`의 축약, null을 가질 수 있는 값 형식 |
| **내부 구조** | `HasValue` + `Value` (값 형식, 힙 할당 없음) |
| **기본값** | `null` |
| **값 꺼내기** | `.Value`(null이면 예외), `GetValueOrDefault()`, `??`, `is int v` |
| **변환** | `T → T?` 암시적, `T? → T` 명시적 |
| **연산** | 산술은 null 전파, 비교는 false |
| **`?.`** | null이면 멈추고 null 반환 (단락 평가) |
| **`??`** | null이면 오른쪽 값 사용 |
| **`??=`** | null일 때만 대입 (지연 초기화) |
| **`!`** | 컴파일러 경고만 끔, 런타임 검사 없음 |
| **Unity 주의** | `UnityEngine.Object`에는 `?.`, `??`, `??=`를 쓰지 말 것 |

## 정의

- `int`, `float`, `bool`, `struct` 같은 값 형식은 원래 `null`을 가질 수 없음.
- 타입 뒤에 ?를 붙이면 "값 없음(null)"까지 표현할 수 있는 타입이 됨.

```csharp
int  a = null;   // ❌ CS0037: int에는 null을 넣을 수 없음
int? b = null;   // ✓ Nullable<int>
```

- `int?`는 `System.Nullable<int>` 구조체의 축약형
- 내부는 `bool HasValue`와 `int Value` 두 필드로 이루어져 있고, 여전히 값 형식이라 힙 할당이 없음.

## null 관련 연산자

| 연산자 | 이름 | 도입 |
| --- | --- | --- |
| `?.` / `?[]` | null 조건 연산자 | C# 6 |
| `??` | null 병합 연산자 | C# 2 |
| `??=` | null 병합 할당 연산자 | C# 8 |
| `!` (후위) | null 허용 무시 연산자 | C# 8 |

## 특징

#### **1. Nullable의 주요 멤버**

```csharp
int? best = null;

best.HasValue;               // false — 값이 있는가?
best.Value;                  // 💥 InvalidOperationException (null일 때)
best.GetValueOrDefault();    // 0 — null이면 타입 기본값
best.GetValueOrDefault(-1);  // -1 — null이면 지정값
best ?? -1;                  // -1 — 위와 같음 (더 짧게)

if (best is int v) Use(v);   // ✓ 패턴 매칭: 검사 + 꺼내기
```

#### **2. 변환 규칙**

```csharp
int  x = 5;
int? n = x;        // ✓ int → int? 암시적
int  y = n;        // ❌ CS0266: int? → int는 명시적 변환 필요
int  z = (int)n;   // ✓ 컴파일은 되지만 null이면 InvalidOperationException
```

#### **3. 연산 시 null 전파 (lifted operators)**

| **연산** | **결과** |
| --- | --- |
| 산술 `n + 1` (n이 null) | null (전파) |
| 비교 `n > 0`, `n <= 0` | false (둘 다 false가 됨) |
| 동등 `n == null` | true |
| `n == 0` | false |
- 주의: `n > 0`도 false이고 `n <= 0`도 false. “0보다 크지 않으면 0 이하”라는 상식이 성립하지 않음.

#### **4. `bool?`는 3값 논리**

```csharp
bool? t = null;
if (t) { }               // ❌ CS0266
if (t == true) { }       // ✓ null이면 false
bool? a = false & t;     // false — 하나라도 false면 확정
bool? b = true  & t;     // null  — 알 수 없음
bool? c = true  | t;     // true  — 하나라도 true면 확정
```

#### **5. 박싱 동작이 특별함**

```csharp
int? n = null; int? x = 5;
object o1 = n;    // null 참조 (빈 상자를 만들지 않음)
object o2 = x;    // 박싱된 int 5 (Nullable<int>가 아니라 int)
int? back = (int?)o2;   // ✓ 언박싱 가능
```

## 기능

#### `?.` null 조건 연산자

```csharp
int? len = name?.Length;      // name이 null이면 null, 아니면 길이
player?.Heal(10);             // player가 null이면 호출 안 함
var first = items?[0];        // 인덱서 버전
string city = user?.Address?.City;   // 체인: 중간에 null이면 즉시 null
OnDied?.Invoke();             // 이벤트 호출의 표준 패턴
```

- 왼쪽이 null이면 나머지를 평가하지 않고(단락) null을 반환.
- 결과가 값 형식이면 자동으로 `T?`가 됩니다. `name?.Length`는 `int?`.

#### `??` null 병합 연산자

```csharp
string display = nickname ?? "익명";
int hp = savedHp ?? 100;
_name = name ?? throw new ArgumentNullException(nameof(name));
int len = name?.Length ?? 0;   // ?.와 조합 → int로 받기
```

- 왼쪽이 null이 아니면 왼쪽을, null이면 오른쪽을 사용. 오른쪽은 필요할 때만 평가됨.

#### `??=` null 병합 할당

```csharp
_cache ??= LoadData();
// 아래와 같은 의미
if (_cache == null) _cache = LoadData();
```

- 지연 초기화(처음 쓸 때 만들기)에 자주 됨.

#### `!` null 허용 무시 연산자

```csharp
#nullable enable
string? FindName() => ...;
string s = FindName()!;    // "나는 이게 null이 아님을 안다" → 경고만 끔
```

- nullable 참조 형식 기능(C# 8)에서 컴파일러 경고를 끄는 용도.
- 런타임 검사는 전혀 하지 않음. 실제로 null이면 나중에 `NullReferenceException`이 발생.