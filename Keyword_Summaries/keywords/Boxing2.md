# [박싱](../KeywordsList.md)

<img src="../Images/image174.png" width=600></img>

| 항목 | 박싱 | 언박싱 |
| --- | --- | --- |
| **방향** | 값 형식 → object/인터페이스 | object → 값 형식 |
| **문법** | 암시적 (자동) | 명시적 캐스팅 `(int)o` |
| **내부 동작** | 힙 할당 + 값 복사 | 타입 검사 + 값 복사 |
| **비용** | 큼 (할당 + 이후 GC) | 비교적 작음 (할당 없음) |
| **실패 가능성** | 없음 | 타입이 다르면 `InvalidCastException` |
| **결과** | 원본과 별개의 복사본 | 상자와 별개의 복사본 |
| **null** | `Nullable<T>`가 null이면 null 참조가 됨 | null을 값 형식으로 언박싱하면 `NullReferenceException` |

## 정의

- 값 형식(int, float, struct, enum 등)을 object나 인터페이스 같은 참조 형식으로 변환하는 것
- 힙에 새 객체(상자)를 만들고 값을 복사해 넣음.

```csharp
int n = 42;
object o = n;      // 박싱 (암시적)
```

## 특징

- 박싱 = 힙 할당 + 복사
    1. 힙에 새 객체를 할당. 객체 헤더와 타입 정보가 붙어서, 4바이트 int가 64비트 환경에서 약 24바이트가 됨.
    2. 값을 그 안에 복사.
    3. 변수에는 그 객체의 참조(주소)가 저장됨.
    4. 나중에 GC가 수거.
- 원본과 상자는 별개의 복사본
    
    ```csharp
    int n = 10;
    object o = n;
    n = 99;
    Console.WriteLine(o);   // 10 — 상자 안의 값은 그대로
    ```
    
- 언박싱은 정확히 같은 타입으로만 가능
    
    ```csharp
    object o = 42;          // int로 박싱됨
    long  a = (long)o;      // 💥 InvalidCastException (int ≠ long)
    long  b = (int)o;       // ✓ 먼저 int로 언박싱한 뒤 long으로 변환
    int?  c = (int?)o;      // ✓ Nullable<int>는 허용
    ```
    
    - 언박싱할 때는 타입 검사가 일어나고, 맞지 않으면 예외가 발생.
- 박싱은 자동, 그래서 잘 안 보임
    - 암시적으로 일어나서 코드에 드러나지 않음.
    - 그래서 성능 문제의 숨은 원인이 되기 쉬움.

## 박싱이 발생하는 곳

| 상황 | 예 |
| --- | --- |
| `object` 변수·매개변수에 대입 | `object o = 5;`, `void Log(object v)` |
| 비제네릭 컬렉션 | `ArrayList.Add(3)`, `Hashtable` |
| 인터페이스로 변환 | `IComparable c = 5;`, struct를 `IDisposable` 변수에 |
| `params object[]` | `Console.WriteLine("{0}", n)`, `string.Format(...)` |
| 문자열 보간 (C# 9 이하, 구형 Unity) | `$"HP: {hp}"` → `string.Format`으로 변환됨 |
| struct의 기본 `Equals`/`GetHashCode` | `IEquatable<T>` 없는 struct를 Dictionary 키로 사용 |
| 오버라이드하지 않은 struct의 `ToString()` | `ValueType.ToString()` 호출 시 |
| `GetType()` | 값 형식에서 호출하면 항상 박싱 |
| enum 관련 (구형 런타임) | `Enum.HasFlag`, enum 키 Dictionary (Unity Mono) |

## 기능

| 용도 | 설명 |
| --- | --- |
| 통합 타입 시스템 | int도 `object`로 다룰 수 있음 → `object[]`에 모든 타입 저장 |
| 범용 API | `Console.WriteLine(object)`, 리플렉션, 직렬화 |
| 제네릭 이전의 컬렉션 | .NET 1.x의 `ArrayList`는 모든 것을 object로 저장 |
| 다형성 | struct가 구현한 인터페이스를 인터페이스 타입으로 사용 |