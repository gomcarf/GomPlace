# [try](../KeywordsList.md)

<img src="../Images/image169.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **try** | 예외가 날 수 있는 코드를 감싸는 블록 |
| **catch** | 타입이 맞는 예외를 처리, 위에서부터 검사 |
| **finally** | 성공·실패와 관계없이 항상 실행 (정리 작업) |
| **catch 순서** | 구체적인 예외 → `Exception` 순서 (반대면 CS0160) |
| **예외 필터** | `catch (E e) when (조건)` (C# 6+) |
| **다시 던지기** | `throw;` 사용, `throw ex;`는 스택 정보 손실 |
| **전파** | 맞는 catch가 없으면 호출한 쪽으로 올라감 |
| **최상위 타입** | `System.Exception` (모든 예외의 부모) |
| **비용** | 예외 발생은 비쌈, 정상 흐름 제어용으로 쓰지 않기 |
| **자원 정리** | `using`이 try-finally를 대신 써 줌 |

## 정의

- try 문은 실행 중 예외(Exception), 즉 런타임 오류가 날 수 있는 코드를 감싸는 문법.
- 예외가 생기면 프로그램을 바로 죽이지 않고 catch 블록에서 처리.
- 성공하든 실패하든 반드시 해야 하는 정리 작업은 finally 블록에 둠.

```csharp
try     { /* 예외가 날 수 있는 코드 */ }
catch (예외타입 e) { /* 처리 */ }
finally { /* 항상 실행되는 정리 코드 */ }
```

- try 다음에는 catch나 finally 중 하나 이상이 반드시 와야 함. `try-catch`, `try-finally`, `try-catch-finally` 모두 가능.

## 특징

- 예외가 나면 try의 나머지 코드는 건너뜀 : 예외가 발생한 줄에서 바로 타입이 맞는 catch로 이동. try 안에서 그 아래에 있던 코드는 실행되지 않음.
- catch는 위에서부터 차례로 검사함 → 구체적인 예외를 먼저 씀
    
    ```csharp
    catch (Exception) { }           // 모든 예외를 다 잡아버림
    catch (FormatException) { }     // ❌ CS0160: 위에서 이미 잡혀서 도달 불가
    ```
    
    - `Exception`은 모든 예외의 부모라서 가장 마지막에 둬야 함.
- 예외 필터 `when` (C# 6+)
    
    ```csharp
    catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.NotFound)
    {
        // 404일 때만 여기서 처리, 아니면 다음 catch 또는 상위로
    }
    ```
    
    - 조건이 false면 그 catch에 들어가지 않은 것으로 취급.
    - 일단 잡았다가 다시 던지는 방식보다 스택이 깔끔하게 보존됨.
- `throw;` vs `throw ex;`
    
    
    | 코드 | 결과 |
    | --- | --- |
    | `throw;` | 원래 예외를 스택 트레이스 그대로 다시 던짐 ✓ |
    | `throw ex;` | 스택 트레이스가 현재 줄에서 다시 시작 → 진짜 원인 위치를 잃음 ✗ |
    | `throw new MyException("...", ex);` | 새 예외로 감싸고 InnerException에 원인 보존 ✓ |
- finally는 (거의) 항상 실행됨 : 다음 경우에도 실행됨
    - 정상 완료
    - 예외를 catch했을 때
    - 맞는 catch가 없어 예외가 위로 전파될 때
    - try 안에서 `return`, `break`, `continue`를 했을 때
    
    예외적으로 실행되지 않는 경우:
    
    - `Environment.FailFast()`
    - `StackOverflowException`
    - 프로세스 강제 종료
- 맞는 catch가 없으면 호출 스택을 따라 위로 전파 : 메서드 A → B → C 순으로 호출했고 C에서 예외가 났다면, 처리할 catch를 찾을 때까지 B, A 순서로 올라감. 끝까지 아무도 잡지 않으면 프로그램이 종료됨. 단, Unity에서는 해당 프레임의 실행만 중단되고 에러 로그가 남음.

## 기능

| 용도 | 예 |
| --- | --- |
| 외부 요인으로 인한 실패 대응 | 파일 없음, 네트워크 끊김, 권한 없음 |
| 사용자에게 친절한 메시지 | 크래시 대신 "저장에 실패했습니다" 표시 |
| 자원 정리 보장 | 파일·DB 연결·락 해제를 finally에서 처리 |
| 로깅 후 재전파 | `Logger.Error(ex); throw;` |
| 예외 변환 | 저수준 예외를 의미 있는 도메인 예외로 감싸기 |
| 복구 · 재시도 | 실패 시 기본값 사용, n회 재시도 |