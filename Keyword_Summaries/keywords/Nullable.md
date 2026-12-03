# [Nullable](..KeywordsList.md)

<img src="../Imsges/image181.png" width=600></img>

| 항목 | 핵심 내용 |
| --- | --- |
| 정의 | 값 형식에 null을 허용하는 `Nullable<T>` 구조체, 축약형은 `T?` |
| 대상 | 값 형식만 가능 (`where T : struct`), 중첩 불가 |
| 주요 멤버 | `HasValue`, `Value`(null이면 예외), `GetValueOrDefault()` |
| 연산자 | `??`, `??=`, `?.`, 리프트 연산(null이 섞이면 결과도 null) |
| 형변환 | `T → T?`는 암시적, `T? → T`는 명시적 캐스트 필요 |
| 안전한 사용 | `is int v` 패턴, `??`, `GetValueOrDefault()` 활용 |
| 주의 | 비교 연산에 null이 섞이면 항상 false, `bool?`은 3값 논리, 박싱 시 T 또는 null |
| Unity | Nullable 필드는 직렬화되지 않아 인스펙터에 표시되지 않음 |
| 참조 형식 `string?` | C# 8+ 컴파일러 경고 기능, 런타임 동작은 바뀌지 않음, `!`로 경고 억제 |

## 정의

- 값 형식(Value Type)은 원래 null을 가질 수 없음
- 값 형식에 "값 없음(null)" 상태를 하나 더 추가해 주는 기능
- 실제로는 `System.Nullable<T>`라는 구조체이고, 보통은 `T?`로 줄여서 씀.

```csharp
int a = null;        // ❌ 컴파일 에러
int? b = null;       // ✅ 가능
Nullable<int> c = 5; // int? c = 5; 와 똑같음
```

## 특징

- 값 형식에만 쓸 수 있음. 정의가 `struct Nullable<T> where T : struct`라서 `T` 자리에는 값 형식만 들어감.
- Nullable 자체도 구조체. 내부에는 `bool hasValue`와 `T value` 두 필드만 있음. 힙에 따로 할당되지 않고, 크기는 원래 타입보다 조금 커짐.
- 중첩할 수 없음. `int??`나 `Nullable<Nullable<int>>`는 허용되지 않음.
- 기본값은 `null`. `int?` 필드를 초기화하지 않으면 `0`이 아니라 `null`이 됨.

## 주요 멤버

| 멤버 | 설명 |
| --- | --- |
| `HasValue` | 값이 있으면 `true`, null이면 `false` |
| `Value` | 실제 값. null일 때 접근하면 `InvalidOperationException` |
| `GetValueOrDefault()` | null이면 `default(T)`(int라면 0)를 반환 |
| `GetValueOrDefault(x)` | null이면 지정한 `x`를 반환 |

```csharp
int? score = null;

if (score.HasValue)
    Console.WriteLine(score.Value);

int s1 = score.GetValueOrDefault();     // 0
int s2 = score.GetValueOrDefault(100);  // 100
```

## 함께 쓰는 연산자

**1. null 병합 연산자 `??`** : 왼쪽이 null이면 오른쪽 값을 씀.

```csharp
int total = score ?? 0;
```

**2. null 병합 할당 `??=`** (C# 8+) : 변수가 null일 때만 대입.

```csharp
score ??= 10;
```

**3. null 조건 연산자 `?.`** : 객체가 null이면 멤버에 접근하지 않고 null을 돌려줌. 결과 타입은 Nullable이 됨.

```csharp
int? len = name?.Length;   // name이 null이면 len도 null
```

**4. 리프트 연산자(Lifted Operators)** : `+`, `-`, `*` 같은 연산자를 Nullable에도 그대로 쓸 수 있음. 피연산자 중 하나라도 null이면 결과도 null.

```csharp
int? x = 5, y = null;int? z = x + y;   // null
```

## 형변환과 패턴 매칭

```csharp
int n = 10;
int? m = n;        // int → int? : 암시적 변환 OK
int k = (int)m;    // int? → int : 명시적 캐스트 필요 (null이면 예외)

// is 패턴: null 체크와 값 꺼내기를 한 번에 (권장)
if (m is int value)
    Console.WriteLine(value);

if (m is null) { ... }
if (m is not null) { ... }
```