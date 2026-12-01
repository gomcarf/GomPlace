# [언박싱](../KeywordsList.md)

<img src="../Images/image176.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 박싱된 object에서 값을 꺼내 값 형식으로 복사 |
| **문법** | 명시적 캐스팅 `(int)o`, 또는 패턴 매칭 `o is int x` |
| **런타임 과정** | null 검사 → 타입 검사 → 값 복사 |
| **타입 규칙** | 박싱 때와 정확히 같은 타입만 (`T?`, enum↔기반 타입 예외) |
| **실패 1** | 타입 불일치 → `InvalidCastException` |
| **실패 2** | null을 non-nullable로 → `NullReferenceException` |
| **비용** | 힙 할당 없음 (박싱보다 가벼움) |
| **결과** | 상자와 별개의 복사본 (수정해도 상자는 그대로) |
| **`as` 연산자** | `as int?`만 가능, `as int`는 CS0077 |

## 정의

- 박싱된 객체(object나 인터페이스 타입, 힙의 상자)에서 값을 꺼내 원래의 값 형식으로 되돌리는 것
- 박싱과 달리 명시적 캐스팅을 써야 하고, 박싱했던 것과 정확히 같은 타입으로만 꺼낼 수 있음

```csharp
object o = 42;      // 박싱 (int → object)
int m = (int)o;     // 언박싱 (object → int)
```

## 특징

- 런타임이 하는 3단계 : `int m = (int)o;`를 실행하면 다음 순서로 진행
    1. null 검사 : `o`가 null이면 → `NullReferenceException`
    2. 타입 검사 : 상자 안의 타입이 정확히 `int`인지 확인. 아니면 → `InvalidCastException`
    3. 값 복사 : 상자 안의 값을 변수 `m`으로 복사. 힙 할당은 없음.
- "정확히 같은 타입" 규칙
    
    ```csharp
    object o = 42;                 // int로 박싱됨
    
    int  a = (int)o;               // ✓
    long b = (long)o;              // ✗ InvalidCastException
    long c = (long)(int)o;         // ✓ 먼저 int로 언박싱 → 그다음 long으로 숫자 변환
    ```
    
    - 일반 변수에서는 int → long 변환이 자동으로 됩니다. 하지만 언박싱은 숫자 변환을 해 주지 않음.
    - `(long)o`라고 쓰면 컴파일러는 "object를 long으로 언박싱"하는 코드를 만듦. 그런데 상자 안은 int라서 실패
    
    ### 예외적으로 허용되는 경우
    
    | 박싱된 타입 | 꺼낼 수 있는 타입 |
    | --- | --- |
    | `T` (값 형식) | `T`, `Nullable<T>` (`T?`) |
    | enum (`MyEnum : int`) | 그 enum, 기반 정수 타입 `int` |
    | 기반 정수 `int` | 해당 기반 타입을 가진 enum |
- 결과는 복사본, 상자 안의 값은 수정 불가
    
    ```csharp
    object p = new Point(1, 2);
    ((Point)p).X = 5;   // ❌ CS0445: 언박싱 결과(임시 복사본)는 수정할 수 없음
    ```
    
    - 언박싱으로 얻은 값은 상자와 별개의 복사본
    - 꺼낸 값을 바꿔도 상자 안의 값은 그대로
- 언박싱 자체는 싸다
    - 힙 할당이 없고 타입 검사와 복사만 함. 그래서 박싱보다 훨씬 가벼움.
    - 문제는 "언박싱이 있다 = 그 전에 박싱이 있었다"는 점
    - 성능을 개선하려면 박싱 쪽을 없애야 함.

## 기능

| 상황 | 예 |
| --- | --- |
| object로 저장된 값을 다시 사용 | `ArrayList`, `Hashtable`, `object[]`에서 꺼낼 때 |
| 이벤트·콜백 매개변수 | `object sender`, `EventArgs`, `Tag` 속성 |
| 리플렉션 결과 | `PropertyInfo.GetValue()`가 `object` 반환 |
| 직렬화·설정 값 | `Dictionary<string, object>`에서 꺼낼 때 |
| Unity | `PlayerPrefs` 래퍼, `object`로 넘기는 메시지 시스템 |