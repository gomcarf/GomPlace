# [ScriptableObject 이벤트 채널로 시스템 간 결합 제거 방법](../KeywordsList.md)

<img src="../Images/image172.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | ScriptableObject 에셋을 이벤트 통로로 쓰는 Unity 패턴 |
| **구성** | 채널 SO(에셋), Raiser(`RaiseEvent`), Listener(구독) |
| **결합 제거 원리** | 양쪽 모두 채널 에셋만 참조, 서로 모름 |
| **연결 방법** | 인스펙터에 같은 에셋을 드래그 (코드 수정 없음) |
| **장점** | 씬·프리팹 간 통신, 싱글톤 제거, 기획자 친화적, 단독 테스트 |
| **필수 규칙** | `OnEnable` 구독, `OnDisable` 해제를 짝으로 |
| **제네릭** | `EventChannelSO<T>` + 구체 타입 한 줄 선언 |
| **단점** | 에셋 수 증가, 흐름 추적 어려움, 해제 누락 시 누수 |
| **유사 패턴** | 옵저버, 이벤트 버스 (통로가 static 대신 에셋) |

## 정의

- ScriptableObject 이벤트 채널 : ScriptableObject 에셋(.asset 파일)을 이벤트 통로로 쓰는 패턴.
    - 이벤트를 보내는 오브젝트(Raiser)와 받는 오브젝트(Listener)는 서로를 참조하지 않음.
    - 둘 다 같은 채널 에셋만 인스펙터에서 참조.
    - 보내는 쪽은 채널에 `RaiseEvent()`를 호출하고, 받는 쪽은 채널의 이벤트를 구독.
- 원리
    - ScriptableObject는 씬 밖에 존재
        - 에셋은 특정 씬에 속하지 않음
        - 그래서 씬 A의 Player와 UI 씬의 HpBar가 같은 에셋을 참조할 수 있음
    - 양쪽이 아는 것은 "채널 에셋" 하나뿐
        - Player는 HpBarUI, 사운드, 퀘스트 시스템의 존재를 모름.
        - 의존 방향은 모두 채널을 향함. DIP의 추상화 역할을 에셋이 맡는 셈
    - 연결이 코드가 아니라 데이터(인스펙터)
        - 어떤 에셋을 꽂느냐로 연결이 정해짐
        - 그래서 코드를 고치지 않고 연결을 바꾸거나 구독자를 추가할 수 있음

## 구현 방법

#### **① 채널 에셋 정의**

```csharp
[CreateAssetMenu(menuName = "Events/Int Event Channel")]
public class IntEventChannelSO : ScriptableObject
{
    public event Action<int> OnEventRaised;

    public void RaiseEvent(int value) => OnEventRaised?.Invoke(value);
}
```

- Project 창에서 Create → Events → Int Event Channel을 선택해 `PlayerHpChanged.asset`을 만듦. 이벤트 하나당 에셋 하나를 둠.

#### **② 보내는 쪽 (Raiser)**

```csharp
public class Player : MonoBehaviour
{
    [SerializeField] IntEventChannelSO onHpChanged;   // 인스펙터에 에셋 드래그
    int hp = 100;

    public void TakeDamage(int d)
    {
        hp -= d;
        onHpChanged.RaiseEvent(hp);   // 누가 듣는지 모름
    }
}
```

#### **③ 받는 쪽 (Listener)**

```csharp
public class HpBarUI : MonoBehaviour
{
    [SerializeField] IntEventChannelSO onHpChanged;   // 같은 에셋 드래그
    [SerializeField] Slider bar;

    void OnEnable()  => onHpChanged.OnEventRaised += UpdateBar;
    void OnDisable() => onHpChanged.OnEventRaised -= UpdateBar;   // ⚠ 반드시 해제
    void UpdateBar(int hp) => bar.value = hp;
}
```

#### **④ (선택) 제네릭으로 중복 줄이기**

```csharp
public abstract class EventChannelSO<T> : ScriptableObject
{
    public event Action<T> OnEventRaised;
    public void RaiseEvent(T value) => OnEventRaised?.Invoke(value);
}

// Unity는 제네릭 타입을 에셋으로 만들 수 없음 → 구체 타입을 한 줄로 선언
[CreateAssetMenu(menuName = "Events/Int")]    public class IntEventChannelSO    : EventChannelSO<int> { }
[CreateAssetMenu(menuName = "Events/String")] public class StringEventChannelSO : EventChannelSO<string> { }

// 매개변수 없는 이벤트는 따로
[CreateAssetMenu(menuName = "Events/Void")]
public class VoidEventChannelSO : ScriptableObject
{
    public event Action OnEventRaised;
    public void RaiseEvent() => OnEventRaised?.Invoke();
}
```

#### **⑤ (선택) 코드 없이 연결하는 범용 리스너**

```csharp
public class VoidEventListener : MonoBehaviour
{
    [SerializeField] VoidEventChannelSO channel;
    [SerializeField] UnityEvent response;     // 인스펙터에서 반응 지정

    void OnEnable()  => channel.OnEventRaised += response.Invoke;
    void OnDisable() => channel.OnEventRaised -= response.Invoke;
}
```

- 이 컴포넌트를 붙이면 "EnemyDied가 오면 이 파티클을 켜고 이 사운드를 재생" 같은 연결을 기획자가 인스펙터에서 할 수 있음.

## 특징

- 에셋 기반 : 이벤트 하나가 `.asset` 파일 하나이고, Project 창에서 보고 검색할 수 있음.
- 씬 독립 : 씬 전환, Additive 씬, 프리팹 사이에서도 통신할 수 있음.
- 싱글톤 불필요 : `GameManager.Instance.ui.hpBar...` 같은 체인이 사라짐.
- 인스펙터 주도 연결 : 일종의 에디터에서 하는 의존성 주입.
- 테스트·디버깅 용이 : 채널 에셋의 커스텀 에디터에 "Raise" 버튼을 만들면 Player 없이도 UI 반응을 확인할 수 있음.

## 기능

| 상황 | 예 |
| --- | --- |
| 게임플레이 → UI 알림 | HP·골드·점수 변경 → HUD 갱신 |
| 씬 간 통신 | 게임 씬에서 클리어 → 로딩 씬 전환 요청 |
| 여러 시스템의 동시 반응 | 보스 사망 → 사운드, 카메라 흔들림, 업적, 퀘스트 |
| 기획자 작업 분리 | 프로그래머는 채널만 만들고, 연결은 기획자가 인스펙터에서 |
| 프리팹 재사용 | 같은 적 프리팹이 씬마다 다른 시스템과 연결 |