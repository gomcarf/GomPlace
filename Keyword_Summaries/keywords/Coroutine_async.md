# [비동기 흐름(Coroutine) - async](../KeywordsList.md)

<img src="../Images/image216.png" width=600></img>

| 항목 | 코루틴 | async/await |
| --- | --- | --- |
| **반환값** | 없음 | 있음 |
| **예외 처리** | catch가 있는 try 안에서 yield 불가 | try-catch 가능 |
| **동시에 기다리기** | 직접 구현 | `Task.WhenAll` |
| **백그라운드 계산** | 불가 | `Task.Run` |
| **`SetActive(false)`** | 중단됨 | 계속 실행 |
| **`Destroy`** | 중단됨 | 취소 토큰이 없으면 계속 실행 |
| **어울리는 곳** | 짧은 연출, 타이머 | 로딩, 네트워크, 결과가 필요한 흐름 |

## 정의

- `async`는 메서드 안에서 `await`로 작업이 끝나기를 기다릴 수 있게 해 주는 C# 키워드
- `await`를 만나면 메서드를 잠시 빠져나가고, 작업이 끝나면 그다음 줄부터 이어서 실행
- 코루틴의 `yield return`과 역할이 비슷

```csharp
// 코루틴
IEnumerator Explode()
{
    yield return new WaitForSeconds(1f);
    Boom();
}

// async (Unity 2023.1+)
async Awaitable ExplodeAsync(CancellationToken ct)
{
    await Awaitable.WaitForSecondsAsync(1f, ct);
    Boom();
}
```

## 특징

- 게임을 멈추지 않음. 기다리는 동안 다른 코드와 렌더링이 계속됨.
- 값을 반환할 수 있음. `int score = await LoadScoreAsync();`
- try-catch를 쓸 수 있음. 실패 처리가 자연스러움.
- 자동으로 다른 스레드에서 실행되지 않음. Unity에서는 기본적으로 `await` 뒤의 코드도 메인 스레드로 돌아와 실행됨.
- 오브젝트에 묶이지 않음. 오브젝트를 끄거나 파괴해도 저절로 멈추지 않음. 코루틴과 가장 크게 다른 점.

## 기능

#### 코루틴을 async로 바꾸기

| 코루틴 | async (Awaitable) |
| --- | --- |
| `yield return null` | `await Awaitable.NextFrameAsync(ct)` |
| `new WaitForSeconds(t)` | `await Awaitable.WaitForSecondsAsync(t, ct)` |
| `new WaitForFixedUpdate()` | `await Awaitable.FixedUpdateAsync(ct)` |
| `new WaitForEndOfFrame()` | `await Awaitable.EndOfFrameAsync(ct)` |
| `yield return StartCoroutine(A())` | `await AAsync(ct)` |
| `yield break` | `return` |

#### 코루틴으로는 어려운 일

```csharp
// 여러 작업을 동시에 시작하고 모두 끝나기를 기다리기
await Task.WhenAll(LoadUserAsync(), LoadItemsAsync());

// 무거운 계산을 다른 스레드에서 실행하고 결과 받기
var path = await Task.Run(() => FindPath(grid, start, goal));
transform.position = path[0];   // 메인 스레드로 돌아왔으므로 안전
```

`Task.Run` 안에서는 `transform` 같은 Unity API를 쓸 수 없음.

## 반환 타입 고르기

| 타입 | 특징 |
| --- | --- |
| `Task`, `Task<T>` | .NET 표준, 모든 버전에서 사용, 호출마다 할당 |
| `Awaitable`, `Awaitable<T>` | Unity 내장 (2023.1+), 프레임 대기 지원, 객체를 재사용해 할당이 적음 |
| `UniTask` | 외부 패키지, 할당이 매우 적고 구버전도 지원 |
| `async void` | 버튼 클릭이나 `Start` 같은 이벤트 함수에만 |

## 알아두면 좋은 내용

#### 1. 취소 토큰은 꼭 넘기기

```csharp
async void Start()
{
    try
    {
        await ExplodeAsync(destroyCancellationToken);
    }
    catch (OperationCanceledException)
    {
        // 오브젝트가 파괴되어 취소됨: 정상 상황
    }
}
```

- `destroyCancellationToken`(Unity 2022.2+)은 오브젝트가 파괴될 때 취소됨. 이전 버전에서는 `CancellationTokenSource`를 만들어 `OnDestroy`에서 `Cancel()`과 `Dispose()`를 호출함.
- 비활성화할 때도 멈추고 싶다면 `OnDisable`에서 취소하는 토큰을 따로 만들어야 함.

#### 2. `async void`를 피하는 이유

- 호출한 쪽에서 `await`로 기다릴 수 없음.
- 호출한 쪽의 try-catch로 예외를 잡을 수 없음.

일반 메서드는 `Task`나 `Awaitable`을 반환하게 하고, `async void` 안에서는 직접 try-catch로 감싸야 됨.

#### 3. `.Result`와 `.Wait()`는 금지

```csharp
var data = LoadAsync().Result;   // ✗ 게임이 멈춘 채 풀리지 않을 수 있음
```

메인 스레드는 결과를 기다리느라 멈춰 있고, `LoadAsync`의 나머지는 메인 스레드가 비기를 기다림. 서로 기다리는 교착 상태(데드락)입니다. 항상 `await`를 씀.

#### 4. `Task.Delay`는 게임 시간을 따르지 않음

`Task.Delay(1000)`은 실제 시간 기준이라 `Time.timeScale = 0`으로 일시정지해도 계속 흐름. 게임 플레이 타이머에는 맞지 않음.

#### 5. `Awaitable`은 한 번만 await

완료된 객체를 재사용하는 구조라 같은 `Awaitable`을 변수에 담아 두 번 await하면 안 됨. 여러 번 기다려야 하면 `Task`를 씀.

#### 6. 무엇을 고를까

| 상황 | 추천 |
| --- | --- |
| 페이드, 깜빡임, 쿨타임 | 코루틴 |
| 오브젝트가 꺼지면 함께 멈춰야 함 | 코루틴 |
| 서버 요청, 파일 저장·불러오기 | async |
| 결과값이나 예외 처리가 필요함 | async |
| WebGL 빌드 | `Task.Run`은 피하기 (C# 스레드 제약) |