# [가변 파라미터 params](../KeywordsList.md)

<img src="../Images/image193.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 같은 타입 인수를 개수 제한 없이 받는 매개변수 |
| **선언** | `params T[] name` (맨 마지막, 하나만) |
| **호출** | 쉼표 나열, 배열 직접 전달, 인수 없음 모두 가능 |
| **내부 동작** | 컴파일러가 배열로 묶어서 전달 (0개면 `Array.Empty<T>()`) |
| **메서드 안에서** | 평범한 배열 (`Length`, 인덱서, `foreach`) |
| **오버로드** | params 없이 맞는 메서드가 우선 |
| **비용** | 인수가 1개 이상이면 호출마다 배열 할당 |
| **`params object[]`** | 모든 타입을 받지만 값 형식은 박싱 |
| **C# 13** | `params ReadOnlySpan<T>`, `params List<T>` 등 컬렉션 지원 |

## 정의

- params는 메서드가 같은 타입의 인수를 개수 제한 없이(0개 이상) 받을 수 있게 해 주는 키워드
- 호출하는 쪽은 인수를 쉼표로 나열하기만 하면 됨
- 컴파일러가 그 인수들을 배열로 묶어서 메서드에 넘겨줌

```csharp
int Sum(params int[] nums)
{
    int total = 0;
    foreach (int n in nums) total += n;
    return total;
}

Sum(1, 2, 3);        // 6
Sum(5);              // 5
Sum();               // 0
Sum(new[] { 4, 5 }); // 9 — 배열을 직접 넘겨도 됨
```

## 특징

#### **컴파일러가 배열을 만들어 줌**

| **호출** | **실제로 컴파일되는 코드** |
| --- | --- |
| `Sum(1, 2, 3)` | `Sum(new int[] { 1, 2, 3 })` |
| `Sum(5)` | `Sum(new int[] { 5 })` |
| `Sum()` | `Sum(Array.Empty<int>())` (캐시된 빈 배열, 할당 없음) |
| `Sum(arr)` | `Sum(arr)` (배열을 그대로 전달) |
- 메서드 안에서 `nums`는 평범한 `int[]` 배열. `nums.Length`, 인덱서, `foreach`를 그대로 쓸 수 있음.

#### **선언 규칙**

| **규칙** | **위반 시** |
| --- | --- |
| 매개변수 목록의 맨 마지막에 와야 함 | CS0231 |
| 메서드당 하나만 | 컴파일 에러 |
| 1차원 배열이어야 함 (C# 13부터 일부 컬렉션도 가능) | CS0225 |
| `ref`, `out`, `in`과 함께 쓸 수 없음 | 컴파일 에러 |
| 기본값을 지정할 수 없음 (생략하면 빈 배열) | 컴파일 에러 |

```csharp
void Log(string tag, params string[] lines) { }   // ✓ 일반 매개변수 뒤에
Log("UI", "열림", "닫힘");
```

#### **일반 오버로드가 우선**

```csharp
int Sum(int a, int b)       => a + b;      // ①
int Sum(params int[] nums)  { ... }        // ②

Sum(1, 2);      // ① 선택 (params 없이 맞는 것이 우선)
Sum(1, 2, 3);   // ② 선택
```

#### **`params object[]`는 무엇이든 받지만 박싱이 생김**

```csharp
void Print(params object[] items) { ... }
Print(1, "two", 3.0f);    // 1과 3.0f가 object로 박싱됨 + 배열 할당
```

## 기능

| 용도 | 예 |
| --- | --- |
| 개수가 정해지지 않은 계산 | `Sum(1, 2, 3)`, `Mathf.Max(a, b, c)` |
| 포맷·로그 | `Console.WriteLine("{0}, {1}", a, b)`, `string.Format` |
| 문자열 결합 | `string.Join(", ", "a", "b", "c")`, `Path.Combine("A", "B", "C")` |
| 컬렉션 생성 헬퍼 | `List<T> ListOf<T>(params T[] items)` |
| 여러 대상에 같은 작업 | `SetActive(false, panelA, panelB, panelC)` |
| 검증 헬퍼 | `ThrowIfAnyNull(params object[] args)` |