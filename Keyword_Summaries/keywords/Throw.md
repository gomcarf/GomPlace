# [throw](../KeywordsList.md)

<img src="../Images/image175.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 예외 객체를 발생시켜 실행을 중단하고 호출자에게 알리는 키워드 |
| **던질 수 있는 것** | `Exception`과 그 자식 타입 객체 |
| **효과** | 즉시 중단 → 호출 스택을 따라 catch를 찾아 전파 |
| **throw 문** | `throw new XxxException("메시지");` |
| **throw 식** | `??`, `?:`, `=>`에서 사용 (C# 7+) |
| **다시 던지기** | `throw;` (catch 안에서만, 스택 유지) |
| **피할 것** | `throw ex;`, `throw new Exception()`, 흐름 제어용 사용 |
| **가드 헬퍼** | `ArgumentNullException.ThrowIfNull(x)` (.NET 6+) |
| **비용** | 스택 트레이스 수집으로 무거움 → 예외적인 상황에만 |

## 정의

- throw는 예외를 발생시키는 키워드 : 여기서는 더 이상 정상적으로 진행할 수 없다는 신호
    - 실행 중인 코드를 즉시 중단함.
    - 예외 객체를 만들어 호출한 쪽으로 올려 보냄.
    - 올려 보낸 예외는 어딘가의 `catch`가 잡을 때까지 호출 스택을 거슬러 올라감.
    
    ```csharp
    throw new ArgumentException("잘못된 값입니다");
    ```
    
- 던질 수 있는 것은 System.Exception이나 그 자식 타입의 객체

## 특징

- throw 이후 코드는 실행되지 않음
    
    ```csharp
    if (hp < 0)
        throw new ArgumentOutOfRangeException(nameof(hp));
    _hp = hp;   // 예외가 나면 여기까지 오지 않음
    ```
    
    - return처럼 메서드를 빠져나가지만, 값 대신 예외를 들고 나감.
- 호출 스택을 거슬러 전파됨
    - `Main → Save → WriteFile → Validate` 순으로 호출했고, `Validate`에서 throw했다고 가정
        1. `Validate` 안의 catch를 찾음.
        2. 없으면 `WriteFile`, 그다음 `Save`, 그다음 `Main` 순으로 올라가며 맞는 catch를 찾음.
        3. 올라가는 동안 각 메서드의 finally는 실행됨.
        4. 끝까지 아무도 잡지 않으면 프로그램이 종료됨. Unity에서는 해당 프레임의 호출만 중단되고 에러 로그가 남음.
- 세 가지 쓰임
    
    
    | 형태 | 문법 | 설명 |
    | --- | --- | --- |
    | **throw 문** | `throw new XxxException(...);` | 새 예외를 던짐 |
    | **throw 식** (C# 7+) | `x ?? throw ...`, `cond ? a : throw ...`, `=> throw ...` | 식이 들어갈 자리에 바로 사용 |
    | **다시 던지기** | `throw;` | catch 안에서 잡은 예외를 그대로 다시 던짐 |
- throw 식
    
    ```csharp
    // null 병합과 함께 — 생성자에서 자주 사용
    _name = name ?? throw new ArgumentNullException(nameof(name));
    
    // 조건 연산자
    int Div(int a, int b) => b != 0 ? a / b : throw new DivideByZeroException();
    
    // 식 본문 멤버
    public void Fly() => throw new NotImplementedException();
    ```
    
    - 예전에는 if 문이 필요했던 검사를 한 줄로 쓸 수 있음.
- `throw;` vs `throw ex;` vs 감싸기
    
    ```csharp
    catch (IOException ex)
    {
        throw;                                   // ✓ 원래 발생 위치(스택 트레이스) 유지
        throw ex;                                // ✗ 스택 트레이스가 이 줄에서 다시 시작
        throw new SaveException("저장 실패", ex); // ✓ 새 의미 + InnerException으로 원인 보존
    }
    ```
    
    - `throw;`는 catch 블록 안에서만 쓸 수 있음.
    - `throw ex;`를 쓰면 진짜 원인 위치를 잃어 디버깅이 어려워짐.

## 기능

| 용도 | 예 |
| --- | --- |
| **인수 검증 (가드 절)** | null, 음수, 범위 초과 입력 거부 |
| **상태 검증** | 초기화 전 호출, 이미 Dispose된 객체 사용 |
| **계약 위반 알림** | 인터페이스 미구현 메서드, 지원하지 않는 기능 |
| **실패 전달** | 하위 계층의 실패를 상위로 알림 |
| **예외 변환** | 저수준 예외를 도메인 예외로 감싸 다시 던짐 |
| **로그 후 재전파** | `Log(ex); throw;` |

## 어떤 예외를 던질까

| 상황 | 예외 타입 |
| --- | --- |
| 인수가 null | `ArgumentNullException` |
| 인수가 허용 범위 밖 | `ArgumentOutOfRangeException` |
| 인수의 형식·내용이 잘못됨 | `ArgumentException` |
| 객체의 현재 상태에서 호출 불가 | `InvalidOperationException` |
| Dispose된 객체 사용 | `ObjectDisposedException` |
| 아직 구현하지 않음 | `NotImplementedException` (임시용) |
| 의도적으로 지원하지 않음 | `NotSupportedException` |
| 시간 초과 | `TimeoutException` |
| 도메인 고유의 실패 | 사용자 정의 `XxxException` |