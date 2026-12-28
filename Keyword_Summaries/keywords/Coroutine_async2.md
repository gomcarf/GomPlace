# [비동기 흐름 - async](../keywordsList.md)

<img src="../Images/image219.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **시작 시점** | 메서드를 호출하는 순간 |
| **갈라지는 지점** | 끝나지 않은 작업을 `await`할 때 |
| **멈춘 동안** | 호출한 쪽으로 제어가 돌아가고 스레드는 자유로움 |
| **재개 위치** | `await` 바로 다음 |
| **재개 스레드** | Unity·WPF는 메인 스레드, 콘솔·ASP.NET Core는 스레드 풀 |
| **예외** | Task에 저장되었다가 `await`할 때 던져짐 |
| **취소** | `CancellationToken` → `OperationCanceledException` |
| **내부 구현** | 컴파일러가 만드는 상태 머신 |

## 정의

- async 흐름은 메서드가 await에서 잠시 멈춰 호출한 쪽으로 돌아갔다가, 기다리던 작업이 끝나면 멈춘 자리부터 이어서 실행되는 방식
- **`async`**: 이 메서드 안에서 `await`를 쓰겠다는 표시. 이것만으로는 비동기가 되지 않음.
- **`await`**: 흐름이 실제로 갈라지는 지점.

## 특징

```csharp
async Task MainAsync()
{
    Print(1);
    Task work = WorkAsync();
    Print(3);
    await work;
    Print(5);
}

async Task WorkAsync()
{
    Print(2);
    await Task.Delay(1000);
    Print(4);
}
// 출력: 1 → 2 → 3 → (약 1초) → 4 → 5
```

1. 호출하는 순간 시작됨. `await`를 붙이지 않아도 `WorkAsync()`는 바로 실행됨.
2. 첫 await까지는 일반 메서드와 같음. 그래서 2가 3보다 먼저 나옴.
3. 끝나지 않은 작업을 만나면 돌아감. 호출한 쪽은 진행 중인 `Task`를 받고 다음 줄(3)로 넘어감.
4. 기다리는 동안 스레드를 붙잡지 않음. 그 스레드는 다른 일을 할 수 있음.
5. 이미 끝난 작업이면 멈추지 않음. 곧바로 다음 줄로 진행.

## 기능

| 흐름 | 코드 | 1초짜리 작업 2개일 때 |
| --- | --- | --- |
| **순서대로** | `await A(); await B();` | 약 2초 |
| **함께** | `await Task.WhenAll(A(), B());` | 약 1초 |
| **먼저 끝나는 것** | `await Task.WhenAny(A(), B());` | 빠른 쪽이 끝날 때까지 |

```csharp
// 함께 실행하고 결과 받기
var userTask = LoadUserAsync();
var itemTask = LoadItemsAsync();
await Task.WhenAll(userTask, itemTask);
var user = await userTask;    // 이미 끝났으므로 바로 값을 받음
var items = await itemTask;
```

B가 A의 결과를 써야 하면 순서대로, 서로 관계가 없으면 함께 실행

## 알아두면 좋은 내용

#### 1. 멈춘 자리를 기억하는 원리

컴파일러는 async 메서드를 상태 머신으로 바꿈. `await`를 기준으로 코드를 여러 조각으로 나누고, 지역 변수와 "몇 번째 조각까지 했는지"를 저장. 코루틴이 `yield`에서 이어지는 것과 같은 원리.

#### 2. async라고 해서 다른 스레드에서 돌지는 않음

```csharp
async Task HeavyAsync()
{
    for (int i = 0; i < 1_000_000_000; i++) { }   // ✗ 호출한 스레드가 그대로 멈춤
    await Task.Delay(1);
}
```

첫 `await` 전의 무거운 계산은 호출한 스레드를 막음. 계산이 무거우면 `await Task.Run(() => Heavy());`로 다른 스레드에 맡기는 게 좋음.

| 작업 종류 | 예 | 방법 |
| --- | --- | --- |
| **기다리는 일 (I/O)** | 네트워크, 파일 | 비동기 API를 그대로 `await` |
| **계산하는 일 (CPU)** | 경로 탐색, 압축 | `Task.Run`으로 옮겨 `await` |

#### 3. await를 빠뜨리면

```csharp
SaveAsync();          // ⚠ 저장이 끝나기 전에 다음 줄로 진행 (async 메서드 안이면 CS4014 경고)
QuitGame();
```

순서가 보장되지 않고, 저장 중에 난 예외도 조용히 사라짐. 일부러 기다리지 않는 경우에는 `_ = SaveAsync();`로 의도를 드러내고, 메서드 안에서 예외를 처리해야 함.

#### 4. 예외가 던져지는 시점

```csharp
Task t = FailAsync();        // 여기서는 예외가 나지 않음
try { await t; }             // 여기서 던져짐
catch (IOException e) { }
```

`Task.WhenAll`에서 여러 작업이 실패하면 `await`는 그중 하나만 던짐. 나머지까지 보려면 `WhenAll`이 돌려준 Task를 변수에 담아 두고 `Exception` 속성을 확인해야 함.

#### 5. async는 위로 이어짐

`await`를 쓰는 메서드는 async가 되고, 그 메서드를 기다리는 쪽도 async가 됨. 중간에 `.Result`나 `.Wait()`로 끊으면 Unity나 WPF에서는 교착 상태가 생길 수 있음. 맨 위(이벤트 함수나 `Main`)까지 이어줘야 함.