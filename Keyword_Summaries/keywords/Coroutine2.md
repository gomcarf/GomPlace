# [비동기 흐름(Coroutine)](../KeywordsList.md)

<img src="../Images/image215.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | yield에서 멈췄다가 이어서 실행하는 메서드 |
| **형태** | `IEnumerator` 반환 + `yield return` |
| **시작 / 중단** | `StartCoroutine()` / `StopCoroutine()` |
| **실행 스레드** | 메인 스레드 |
| **반환값** | 없음 (필요하면 콜백이나 필드 사용) |
| **중단되는 경우** | Stop 호출, `SetActive(false)`, `Destroy` |
| **중단되지 않는 경우** | 컴포넌트의 `enabled = false` |

## 정의

- 코루틴은 실행을 중간에 멈췄다가 나중 프레임에 멈춘 자리부터 이어서 실행하는 Unity의 메서드
- IEnumerator를 반환하고, yield return에서 멈추며, StartCoroutine으로 시작

```csharp
IEnumerator Explode()
{
    ShowWarning();
    yield return new WaitForSeconds(1f);   // 1초 쉬고
    Boom();                                // 이어서 실행
}

StartCoroutine(Explode());
```

## 특징

- 게임을 멈추지 않음 : 기다리는 동안 다른 Update와 렌더링은 계속됨.
- 멀티스레드가 아님 : 모두 메인 스레드에서 실행됨. 그래서 Unity API를 자유롭게 쓸 수 있지만, 무거운 계산을 넣으면 그 프레임은 그대로 끊김.
- 지역 변수가 유지됨 : 멈췄다가 이어질 때 변수 값이 그대로 남아 있음.
- 오브젝트에 묶여 있음 : 시작한 MonoBehaviour가 파괴되면 함께 중단됨.

## 기능

#### 무엇을 기다릴 수 있나

| yield return | 다시 시작하는 때 |
| --- | --- |
| `null` | 다음 프레임 |
| `new WaitForSeconds(t)` | t초 뒤 (`timeScale` 영향을 받음) |
| `new WaitForSecondsRealtime(t)` | 실제 시간 t초 뒤 |
| `new WaitForFixedUpdate()` | 다음 물리 업데이트 뒤 |
| `new WaitForEndOfFrame()` | 렌더링이 끝난 뒤 |
| `new WaitUntil(() => 조건)` | 조건이 true가 되면 |
| `StartCoroutine(Other())` | 그 코루틴이 끝나면 |
- `yield break;`는 코루틴을 바로 끝냅니다.

#### 대표 용도: 페이드 연출

```csharp
IEnumerator FadeOut(CanvasGroup g, float time)
{
    for (float t = 0; t < time; t += Time.deltaTime)
    {
        g.alpha = 1f - t / time;
        yield return null;      // 한 프레임에 조금씩
    }
    g.alpha = 0f;
}
```

## 알아두면 좋은 내용

- 그냥 호출하면 실행되지 않음 : `Explode();`라고만 쓰면 에러 없이 아무 일도 일어나지 않음. 반드시 `StartCoroutine`으로 시작.
- 중단하려면 반환값을 저장 : `StopCoroutine(Explode())`는 새로 만든 것을 멈추려는 코드라 효과가 없음. `_co = StartCoroutine(...)`으로 저장해 둔 것을 넘김.
- 중복 실행 주의 : 버튼을 연타하면 같은 코루틴이 여러 개 돔. 시작하기 전에 이전 것을 멈춰야 함.
- 껐다 켜도 이어지지 않음 : `SetActive(false)`로 중단된 코루틴은 다시 켜도 재개되지 않음. 필요하면 `OnEnable`에서 새로 시작.
- 일시정지 메뉴 : `Time.timeScale = 0`이면 `WaitForSeconds`가 끝나지 않음. `WaitForSecondsRealtime`을 써야 함.
- 할당 줄이기 : 반복문에서는 `WaitForSeconds`를 한 번만 만들어 재사용. `StartCoroutine`도 호출마다 조금씩 할당이 생김.
- Unity 2023.1 이상 : `Awaitable`을 쓰면 `await Awaitable.WaitForSecondsAsync(1f);`처럼 async 문법으로 프레임과 시간을 기다릴 수 있음.