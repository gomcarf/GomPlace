# [finally](../KeywordsList.md)

<img src="../Images/image171.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | try를 어떻게 빠져나가든 마지막에 실행되는 블록 |
| **목적** | 자원 해제, 상태 복구 (정리 작업) |
| **형태** | `try-finally` 또는 `try-catch-finally` |
| **실행 시점** | try(+catch) 직후, return/break 직전, 예외 전파 직전 |
| **실행 안 됨** | FailFast, StackOverflow, 프로세스 강제 종료 |
| **return 순서** | 반환값 먼저 저장 → finally → 반환 |
| **금지** | finally 안 `return` (CS0157), finally 밖으로 점프 |
| **주의** | finally 안 예외는 원래 예외를 덮어씀 |
| **await** | C# 6+부터 finally 안에서 사용 가능 |
| **자동 생성** | `using`, `lock`, `foreach`가 내부적으로 try-finally 사용 |

## 정의

- try 블록을 어떻게 빠져나가든 마지막에 반드시 실행되는 블록
- 정상 완료, 예외, `return`, `break`/`continue` 모두 해당
- 주로 자원 해제(파일, 연결, 락)와 상태 복구(로딩 플래그, 커서 등)에 사용.

```csharp
try     { /* 작업 */ }
catch   { /* (선택) 예외 처리 */ }
finally { /* 무조건 실행되는 정리 코드 */ }
```

- `catch` 없이 `try-finally`만 써도 됨.

## 특징

#### 1. 실행되는 경우와 안 되는 경우

| 상황 | finally |
| --- | --- |
| try가 정상 완료 | ✅ 실행 |
| 예외 발생 → catch에서 처리 | ✅ catch 다음에 실행 |
| 맞는 catch가 없어 예외가 위로 전파 | ✅ 전파되기 전에 실행 (상위 어딘가에서 잡히는 경우) |
| try/catch 안에서 `return`, `break`, `continue`, `goto` | ✅ 빠져나가기 직전에 실행 |
| `Environment.FailFast()`, `StackOverflowException` | ❌ 실행 안 됨 |
| 프로세스 강제 종료 (작업 관리자, 전원 차단 등) | ❌ 실행 안 됨 |
| 아무도 잡지 않아 앱이 종료되는 예외 | ⚠️ 보장 안 됨 (런타임과 환경에 따라 다름) |
- 공식 문서 기준으로 finally는 예외가 어딘가에서 처리될 때 실행이 보장됨. 완전히 처리되지 않은 예외로 프로세스가 끝나면 실행 여부는 환경에 따라 다름.

#### 2. return과의 실행 순서

```csharp
int Get()
{
    int x = 1;
    try     { return x; }   // ① 반환값 1을 먼저 계산해 저장
    finally { x = 99; }     // ② 실행됨
}                           // ③ 저장해 둔 1을 반환
```

- `return` 식은 finally보다 먼저 평가되어 저장됨.
- 그래서 finally에서 값 형식 변수를 바꿔도 반환값은 바뀌지 않음.
- 단, 참조 형식이라면 객체 내용을 바꾸는 것은 반영됨. 예: `list.Add()`.

#### 3. finally 안에서 금지된 것

```csharp
finally
{
    return 0;   // ❌ CS0157: finally에서 제어를 빠져나갈 수 없음
}
```

- `return`, finally 밖으로 나가는 `break`/`continue`/`goto`는 모두 불가. finally는 정리만 하고 원래 흐름을 이어가는 곳이기 때문.

#### 4. finally에서 예외가 나면 원래 예외가 사라짐

```csharp
try     { throw new IOException("원래 원인"); }
finally { throw new InvalidOperationException("정리 중 오류"); }
// → 호출자는 InvalidOperationException만 받음. IOException 정보 손실!
```

- 그래서 정리 코드는 짧고, 예외가 나지 않게 작성. `?.` null 체크를 쓰고, 필요하면 finally 안에서 다시 try-catch로 감쌈.

## 기능

| 용도 | 예 |
| --- | --- |
| 자원 해제 | 파일·스트림·DB 연결 닫기, 네이티브 메모리 해제 |
| 락 해제 | `Monitor.Exit`, `SemaphoreSlim.Release()` |
| 상태 복구 | `isLoading = false`, 버튼 다시 활성화, 커서 복원 |
| 측정·로그 마무리 | `stopwatch.Stop()` 후 소요 시간 기록 |
| 풀 반납 | `ArrayPool<T>.Shared.Return(buffer)` |
| Unity | `Time.timeScale` 복원, 입력 잠금 해제 |