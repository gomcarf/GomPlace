# [비동기 흐름 - await](../keywordsList.md)

<img src="../Images/image221.png" width=600></img>

| 항목 | `await` | `.Result` / `.Wait()` |
| --- | --- | --- |
| **기다리는 동안** | 스레드가 자유로움 | 스레드가 멈춤 |
| **게임·UI** | 계속 움직임 | 화면이 굳음 |
| **교착 상태** | 일으키지 않음 | Unity·WPF에서 발생할 수 있음 |
| **예외** | 원래 예외 그대로 | `AggregateException`으로 감쌈 |
| **쓸 수 있는 곳** | async 메서드 안 | 어디서나 |

## 정의

- await는 비동기 작업이 끝날 때까지 기다렸다가 결과를 꺼내는 연산자
- 기다리는 동안 스레드를 멈추지 않음.

```csharp
Task<int> task = LoadScoreAsync();         // 진행 중인 작업
int score = await task;                    // 끝나면 int를 꺼냄

int score2 = await LoadScoreAsync();       // 보통 한 줄로 씀
```

## 특징

`await`를 만나면 다음 순서로 진행됨.

1. 작업이 이미 끝났는지 확인.
2. 끝났으면 멈추지 않고 바로 결과를 꺼냄.
3. 끝나지 않았으면 나머지 코드를 예약해 두고 호출한 쪽으로 돌아감.
4. 작업이 끝나면 결과를 꺼내 다음 줄부터 이어서 실행함.
5. 작업이 실패했다면 결과 대신 예외가 던져짐.

`await`가 작업을 시작하는 것은 아님. 작업은 메서드를 호출할 때 시작되고, `await`는 기다리기만 함.

## 기능

| 형태 | 하는 일 |
| --- | --- |
| `await task` | 끝날 때까지 기다림 |
| `var x = await taskOfT` | 기다리고 결과를 꺼냄 |
| `await Task.WhenAll(a, b)` | 모두 끝날 때까지 기다림 |
| `await Task.WhenAny(a, b)` | 하나라도 끝날 때까지 기다림 |
| `await foreach (var x in stream)` | 하나씩 도착하는 데이터를 차례로 처리 (C# 8) |
| `await using var f = ...` | 범위가 끝날 때 비동기로 정리 (C# 8) |

예외 처리는 일반 코드와 똑같이 씀.

```csharp
try
{
    var data = await DownloadAsync(url);
    Show(data);
}
catch (HttpRequestException)
{
    ShowError("다운로드에 실패했습니다");
}
```

## 알아두면 좋은 내용

#### 1. 기다린 뒤에는 상태를 다시 확인하기

`await` 동안 다른 코드가 실행되므로, 앞에서 확인한 조건이 더는 맞지 않을 수 있음. 스레드가 하나여도 마찬가지.

```csharp
async Task BuyAsync(int price)
{
    if (gold < price) return;
    await server.RequestAsync();   // 이 사이에 다른 물건을 샀을 수 있음
    if (gold < price) return;      // 다시 확인
    gold -= price;
}
```

Unity에서는 기다리는 동안 오브젝트가 파괴됐을 수도 있음. `await` 뒤에 `if (this == null) return;`으로 확인하거나 취소 토큰을 씀.

#### 2. 버튼 연타 막기

```csharp
async void OnBuyClicked()
{
    buyButton.interactable = false;
    try     { await BuyAsync(100); }
    catch (Exception e) { Debug.LogException(e); }
    finally { buyButton.interactable = true; }
}
```

`await` 동안에도 버튼은 눌림. 처리하는 동안 꺼 두면 중복 실행을 막을 수 있음.

#### 3. `lock` 대신 `SemaphoreSlim`

```csharp
readonly SemaphoreSlim _gate = new(1, 1);

async Task SaveAsync()
{
    await _gate.WaitAsync();
    try     { await WriteFileAsync(); }
    finally { _gate.Release(); }
}
```

`lock`은 잠근 스레드가 직접 풀어야 하는데, `await` 뒤에는 다른 스레드에서 이어질 수 있음. 그래서 `lock` 안에서는 `await`가 금지됨.

#### 4. 시간 제한 두기

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
await DownloadAsync(url, cts.Token);   // 5초가 지나면 취소
```

토큰을 받는 메서드에서만 실제로 중단됨. `Task.WhenAny`로 `Task.Delay`와 경쟁시키는 방법도 있지만, 이때 늦은 쪽 작업은 취소되지 않고 계속 실행됨.

#### 5. `return await`와 `return`의 차이

```csharp
async Task<string> ReadAsync(string path)
{
    using var reader = new StreamReader(path);
    return await reader.ReadToEndAsync();   // ✓ 다 읽은 뒤에 닫힘
}

Task<string> ReadWrongAsync(string path)
{
    using var reader = new StreamReader(path);
    return reader.ReadToEndAsync();         // ✗ 읽는 중에 닫힐 수 있음
}
```

`using`이나 `try` 안에서는 반드시 `await`를 붙임. 단순히 다른 메서드의 Task를 넘겨주기만 할 때는 생략해도 됨.

#### 6. `ConfigureAwait(false)`

"원래 스레드로 돌아오지 않아도 된다"는 뜻. 화면과 관계없는 범용 라이브러리 코드에서 씀. Unity 게임 코드에서 쓰면 `await` 뒤가 메인 스레드가 아닐 수 있어 Unity API 호출이 실패하므로 쓰지 않음.