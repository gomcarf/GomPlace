# [IDisposable](../KeywordsList.md)

<img src="../Images/image192.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 자원을 명시적으로 해제하기 위한 인터페이스 (`void Dispose()`) |
| **목적** | GC가 모르거나 늦게 처리하는 자원을 즉시, 확실하게 반납 |
| **사용법** | `using (var x = ...) { }`, `using var x = ...;` (C# 8) |
| **내부 동작** | 컴파일러가 try-finally로 변환 → 예외가 나도 Dispose |
| **비동기 버전** | `IAsyncDisposable` + `await using` (C# 8) |
| **계약** | 여러 번 호출해도 안전, 이후 사용 시 `ObjectDisposedException` |
| **누가 호출?** | 그 객체를 소유한(만든) 쪽 |
| **종료자(`~`)** | 비관리 자원을 직접 가진 경우에만 (드묾) |
| **GC와 관계** | Dispose는 메모리 해제가 아님 → 메모리는 여전히 GC가 회수 |

## 정의

- 이 객체는 다 쓰고 나면 정리해야 하는 자원을 갖고 있다는 약속을 나타냄
- 메서드는 Dispose() 딱 하나이고, 이 메서드를 호출해서 자원을 즉시, 확실하게 반납

```csharp
public interface IDisposable
{
    void Dispose();
}
```

## 필요한 이유

| 구분 | 예 | 누가 정리하나 |
| --- | --- | --- |
| **관리 메모리** | `new`로 만든 객체의 메모리 | GC가 자동으로 (단, 언제 할지는 모름) |
| **비관리 자원** | 파일 핸들, DB 연결, 소켓, 네이티브 메모리, GPU 버퍼 | GC가 모르거나 늦음 → 직접 반납 필요 |
- GC는 메모리가 부족할 때 동작. 파일 핸들 같은 OS 자원이 부족해도 GC는 그걸 모름. 그래서 파일을 닫지 않으면 다음과 같은 일이 발생함
    - GC가 돌 때까지 파일이 잠긴 채 남아 다른 곳에서 열 수 없음.
    - DB 연결이나 소켓이 고갈됨.
    - 네이티브 메모리가 누수됨.
- 다 쓴 그 순간 Dispose()로 반납하는 것이 IDisposable의 목적

## 특징

#### (예외가 발생해도) `using`으로 자동 호출

```csharp
// using 문: 블록이 끝나면 Dispose
using (var reader = new StreamReader(path))
{
    Console.WriteLine(reader.ReadToEnd());
}   // ← reader.Dispose()

// using 선언 (C# 8): 변수의 스코프(보통 메서드)가 끝나면 Dispose
using var conn = new SqlConnection(cs);
conn.Open();
```

- 컴파일러는 `using`을 try-finally로 바꿈. 그래서 중간에 예외가 나도 Dispose가 반드시 호출됨.

```csharp
var reader = new StreamReader(path);
try     { ... }
finally { reader?.Dispose(); }
```

#### 여러 개 사용

```csharp
using var input  = File.OpenRead(src);
using var output = File.Create(dst);
input.CopyTo(output);
// 선언의 역순으로 Dispose (output → input)
```

#### 비동기 정리: `IAsyncDisposable` (C# 8)

```csharp
await using var stream = new FileStream(path, FileMode.Open);
// 스코프 끝에서 await stream.DisposeAsync()
```

- 정리 작업 자체가 I/O를 할 때(버퍼 flush, 네트워크 종료) 스레드를 막지 않음.

#### Dispose의 계약

- 여러 번 호출해도 안전해야 함. 두 번째 호출부터는 아무 일도 하지 않음.
- Dispose 이후 메서드를 쓰면 `ObjectDisposedException`을 던짐.
- Dispose 안에서는 예외를 던지지 않음. finally에서 호출되므로 원래 예외를 덮어쓸 수 있음.

## 기능

| 자원 | 대표 타입 |
| --- | --- |
| 파일 | `FileStream`, `StreamReader`, `StreamWriter`, `BinaryWriter` |
| 네트워크 | `Socket`, `TcpClient`, `HttpResponseMessage` |
| DB | `SqlConnection`, `DbCommand`, `DbDataReader` |
| 동기화·타이머 | `CancellationTokenSource`, `SemaphoreSlim`, `Timer` |
| 그래픽·이미지 | `Bitmap`, `Graphics` (System.Drawing) |
| Unity | `NativeArray<T>`, `NativeList<T>`, `UnityWebRequest`, `CommandBuffer`, `ComputeBuffer` |
| 구독 해제 | Rx의 `IDisposable` 구독 토큰, 커스텀 이벤트 구독 |