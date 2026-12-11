# [IDisposable - using](../KeywordsList.md)

<img src="../Images/image193.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | IDisposable 객체의 범위가 끝나면 Dispose를 자동 호출하는 문법 |
| **내부 동작** | try-finally + null 검사로 변환 |
| **보장** | 정상 종료, return, break, 예외 모두에서 Dispose 실행 |
| **using 문** | `using (...) { }`: 중괄호 끝에서 정리 (범위가 명확) |
| **using 선언** | `using var x = ...;`: 둘러싼 블록 끝에서 정리 (C# 8) |
| **여러 개** | 생성의 역순으로 Dispose |
| **비동기** | `await using` → `DisposeAsync()` (C# 8) |
| **제약** | IDisposable 필요 (CS1674), using 변수 재할당 불가 (CS1656) |
| **필드** | 필드에는 using 불가 → 소유 객체의 Dispose나 `OnDestroy`에서 정리 |
| **혼동 주의** | 파일 맨 위의 using 지시문(네임스페이스)과는 다른 기능 |

## 정의

- IDisposable 객체의 사용 범위를 정하고, 그 범위를 벗어날 때 Dispose()를 자동으로 호출해 주는 C# 문법
- 정상적으로 끝나든, 중간에 return/break로 빠져나가든, 예외가 나든 반드시 Dispose가 호출됨
- 사람이 Dispose 호출을 깜빡할 여지를 없애는 것이 핵심

```csharp
using (var reader = new StreamReader(path))
{
    Console.WriteLine(reader.ReadToEnd());
}   // ← 여기서 reader.Dispose() 자동 호출
```

## 특징

#### 1. 컴파일러가 try-finally로 바꿔 줌

```csharp
// 작성한 코드
using (var r = new StreamReader(p))
{
    Use(r);
}

// 컴파일러가 만드는 코드 (참조 형식 기준)
var r = new StreamReader(p);
try
{
    Use(r);
}
finally
{
    if (r != null) ((IDisposable)r).Dispose();
}
```

- finally에 들어가므로 예외가 나도 Dispose가 실행됨.
- null 검사가 들어가 있음. 변수가 null이면 Dispose를 건너뛰고 예외도 나지 않음.
- 객체 생성은 try 바깥에 있음. 그래서 생성자에서 예외가 나면 Dispose는 호출되지 않음. 만들어진 객체가 없으니 정상임.
- 대상이 struct면 null 검사 없이 박싱 없이 Dispose를 호출함.

#### 2. 네 가지 형태

| 형태 | 문법 | 버전 | Dispose 시점 |
| --- | --- | --- | --- |
| **using 문** | `using (var a = ...) { }` | C# 1 | 블록의 닫는 중괄호 |
| **using 선언** | `using var a = ...;` | C# 8 | 둘러싼 블록(보통 메서드)이 끝날 때 |
| **여러 개** | 선언을 연속으로 / 문을 중첩 | — | 만든 순서의 역순(LIFO) |
| **await using** | `await using var a = ...;` | C# 8 | 범위 끝에서 `await DisposeAsync()` |

```csharp
// 여러 개: 역순으로 정리됨 (dst → src)
using var src = File.OpenRead(a);
using var dst = File.Create(b);
src.CopyTo(dst);

// using 문을 쌓는 옛 방식 (같은 의미)
using (var src2 = File.OpenRead(a))
using (var dst2 = File.Create(b))
{
    src2.CopyTo(dst2);
}
```

#### using 변수는 읽기 전용

```csharp
using var s = Open();
s = Open();    // ❌ CS1656: using 변수에는 대입할 수 없음
```

- 다른 객체로 바꿔치기하면 원래 객체가 정리되지 않으므로, 컴파일러가 막습니다.

#### IDisposable 구현이 필요함

```csharp
using var x = new Player();   // ❌ CS1674: Player가 IDisposable을 구현하지 않음
```

- 예외로, `ref struct`는 인터페이스를 구현할 수 없음. 그래서 public `Dispose()` 메서드만 있으면 using에 쓸 수 있음(C# 8, 패턴 기반 using).

## 기능

| 상황 | 예 |
| --- | --- |
| 파일 읽기·쓰기 | `using var fs = File.OpenRead(path);` |
| DB 연결 | `using var conn = new SqlConnection(cs);` |
| 네트워크 요청 | `using var req = UnityWebRequest.Get(url);` |
| 임시 리소스 | `using var cts = new CancellationTokenSource(timeout);` |
| 측정·스코프 구간 | `using (new ProfilerScope("Load")) { ... }` |
| 락·상태 복구 | `using (EditorGUI.DisabledScope(true)) { ... }` (Unity 에디터 GUI) |