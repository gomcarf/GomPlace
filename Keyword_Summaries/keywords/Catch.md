# [catch](../KeywordsList.md)

<img src="../Images/image173.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | try에서 던져진 예외를 받아 처리하는 블록 |
| **매칭 방식** | 예외 타입 (부모 타입이면 자식 예외도 잡음) |
| **실행 규칙** | 위에서부터 검사, 처음 맞는 catch 하나만 실행 |
| **순서** | 구체적인(자식) → 일반적인(부모) → `Exception` |
| **순서 위반** | CS0160 컴파일 에러 |
| **필터** | `when (조건)`: false면 다음 catch로 (C# 6+) |
| **다시 던지기** | `throw;` (스택 유지), `throw ex;`는 ✗ |
| **감싸기** | `new XxxException(msg, ex)`로 InnerException 보존 |
| **await** | catch 안에서 `await` 사용 가능 (C# 6+) |
| **금지** | 빈 catch로 삼키기, 모든 곳에서 `Exception` 잡기 |

## 정의

- try 블록에서 발생한 예외를 받아서 처리하는 블록
- 괄호 안에 처리할 예외 타입을 적습니다. 여러 개를 나열하면 위에서부터 차례로 검사해, 처음 맞는 catch 하나만 실행됨

```csharp
try { ... }
catch (예외타입 변수명) { /* 처리 */ }
```

## 특징

- 타입으로 매칭하고, 부모 타입은 자식 예외까지 잡음
    - `catch (IOException)`은 `FileNotFoundException`도 잡음.
    - `catch (Exception)`은 모든 예외를 잡음.
- 순서가 중요함: 구체적인 것이 먼저

```csharp
catch (Exception) { }
catch (IOException) { }   // ❌ CS0160: 앞의 catch가 이미 모든 예외를 잡음
```

- 첫 번째로 맞는 catch 하나만 실행
    - 맞는 catch를 찾으면 나머지 catch는 건너뜀.
    - catch가 끝나면 finally가 있으면 finally로 가고, 그다음 try 문 아래 코드가 이어서 실행됨.
- 여러 가지 작성 형태

| 형태 | 예 | 용도 |
| --- | --- | --- |
| 타입 + 변수 | `catch (IOException ex)` | 예외 정보를 사용할 때 |
| 타입만 | `catch (FormatException)` | 정보가 필요 없을 때 |
| 예외 필터 | `catch (E ex) when (조건)` | 조건부로 잡기 (C# 6+) |
| 여러 타입 묶기 | `catch (Exception ex) when (ex is A or B)` | 같은 처리를 공유 (C# 9 패턴) |
| 타입 생략 | `catch { }` | 모든 예외 (거의 쓰지 않음) |
- 예외 필터 `when`
    
    ```csharp
    catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.NotFound)
    {
        ShowNotFound();
    }
    ```
    
    - 조건이 `false`면 이 catch는 없었던 것처럼 다음 catch를 검사.
    - 필터는 스택을 풀기 전에 평가됨. 그래서 처리하지 않은 예외의 원래 발생 위치가 디버거와 크래시 덤프에 그대로 남음.
    - 필터 안에서 로그만 남기고 `false`를 반환하는 트릭도 있음 : `when (Log(ex) && false)`. 잡지 않고 기록만 하는 방법.

## 기능

| 동작 | 코드 | 언제 |
| --- | --- | --- |
| **복구** | `return defaultValue;` | 대체값이나 재시도로 계속 진행할 수 있을 때 |
| **사용자 안내** | `ShowError("저장 실패");` | UI에서 오류를 알릴 때 |
| **로그 후 다시 던지기** | `Log(ex); throw;` | 기록만 하고 상위에서 처리하게 할 때 |
| **감싸서 던지기** | `throw new SaveException("...", ex);` | 저수준 예외를 의미 있는 예외로 바꿀 때 |
| **무시** | `catch (X) { /* 이유 주석 */ }` | 정말 무시해도 되는 경우만, 이유를 꼭 남김 |