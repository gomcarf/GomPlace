# [이벤트 버스](../KeywordsList.md)

<img src="../Images/image168.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 중앙 버스를 통해 이벤트를 발행·구독하는 통신 구조 |
| 기반 패턴 | 발행-구독 (Pub/Sub) |
| 구성 | 이벤트, 발행자, 버스, 구독자 |
| 핵심 API | `Subscribe<T>()`, `Unsubscribe<T>()`, `Publish<T>()` |
| 관계 | N : M, 서로 모름 |
| 장점 | 완전한 분리, 기능 추가 쉬움(OCP), 시스템 간 독립 개발·테스트 |
| 단점 | 흐름 추적 어려움, 구독 해제 누락 시 메모리 누수, 순서 보장 없음, 남용 시 스파게티 |
| .NET 라이브러리 | CommunityToolkit `WeakReferenceMessenger`, MediatR(Notification), MessagePipe |
| 분산 버전 | RabbitMQ, Kafka, Azure Service Bus, MassTransit |

## 정의

- 프로그램의 여러 부분이 중앙 통로(버스)를 통해 이벤트를 주고받는 구조
- 발행자(Publisher)는 "이런 일이 일어났다"는 이벤트를 버스에 올리기만 함.
- 구독자(Subscriber)는 관심 있는 이벤트 타입을 버스에 구독해 두고, 해당 이벤트가 오면 반응
- 발행자와 구독자는 서로의 존재를 전혀 모름.
- 발행-구독(Publish-Subscribe, Pub/Sub) 패턴을 구현한 대표적인 형태

## 구현

```csharp
// 1. 이벤트 = 무슨 일이 있었는지 담은 작은 데이터 (과거형 이름)
public readonly record struct EnemyKilled(string Name, int Exp);
public readonly record struct PlayerDied(int Score);

// 2. 이벤트 버스
public static class EventBus
{
    private static readonly Dictionary<Type, List<Delegate>> _handlers = new();

    public static void Subscribe<T>(Action<T> handler)
    {
        if (!_handlers.TryGetValue(typeof(T), out var list))
            _handlers[typeof(T)] = list = new List<Delegate>();
        list.Add(handler);
    }

    public static void Unsubscribe<T>(Action<T> handler)
    {
        if (_handlers.TryGetValue(typeof(T), out var list))
            list.Remove(handler);
    }

    public static void Publish<T>(T evt)
    {
        if (!_handlers.TryGetValue(typeof(T), out var list)) return;

        foreach (var h in list.ToArray())          // 복사본 순회: 처리 중 구독 해제돼도 안전
        {
            try { ((Action<T>)h)(evt); }
            catch (Exception ex) { Console.WriteLine($"[EventBus] {typeof(T).Name} 처리 오류: {ex}"); }
        }
    }
}

// 3. 구독자: 버스만 앎
public class ScoreSystem
{
    public int Score { get; private set; }
    public ScoreSystem() => EventBus.Subscribe<EnemyKilled>(OnEnemyKilled);
    private void OnEnemyKilled(EnemyKilled e) => Score += e.Exp;
}

// 4. 발행자: 누가 듣는지 모름
public class Enemy
{
    public string Name { get; init; } = "Slime";
    public void Die() => EventBus.Publish(new EnemyKilled(Name, 10));
}
```

## 구성 요소

| 구성 요소 | 역할 | 예 |
| --- | --- | --- |
| **이벤트 (Event)** | 일어난 일을 담은 데이터 (보통 불변) | `EnemyKilled`, `PlayerDied`, `ItemBought` |
| **발행자 (Publisher)** | 이벤트를 버스에 올림 | `Enemy`, `Player`, `ShopUI` |
| **이벤트 버스 (Bus)** | 이벤트 타입별 구독자 목록 관리, 받은 이벤트를 전달 | `EventBus` |
| **구독자 (Subscriber)** | 관심 있는 이벤트 타입을 구독하고 반응 | `ScoreSystem`, `SoundManager`, `QuestSystem` |

## 특징

- 완전한 분리(Decoupling) : 발행자와 구독자가 서로를 참조하지 않음.
- N : M 관계 : 여러 발행자가 같은 이벤트를 보낼 수 있고, 여러 구독자가 같은 이벤트를 받을 수 있음.
- 타입 기반 라우팅 : 보통 이벤트 타입(클래스, 구조체)으로 누구에게 보낼지 정함.
- 기능 추가가 쉬움. 업적 시스템을 새로 만들 때 구독만 추가하면 되고, `Enemy`는 수정하지 않음(OCP).
- 전역 접근 : 보통 static이나 싱글톤으로 어디서든 접근. 전역 상태의 단점도 함께 가짐.
- 동기 / 비동기 : 위 구현은 `Publish` 안에서 바로 처리하는 동기 방식. 큐에 넣었다가 나중에 처리하는 비동기 방식도 있음.

## 기능

| 분야 | 예 |
| --- | --- |
| **게임** | 적 처치 → 점수·퀘스트·사운드·업적, 플레이어 사망 → 게임오버 UI·저장, 레벨업 → 이펙트·UI |
| **UI 앱 (MVVM)** | 화면(ViewModel) 간 통신: 로그인 완료 → 다른 화면 갱신 |
| **모듈 간 통신** | 플러그인, 모듈이 서로 몰라도 협력 |
| **도메인 이벤트** | 주문 완료 → 재고 차감·이메일·포인트 적립 |
| **마이크로서비스** | 서비스 간 메시지 전달 (분산 이벤트 버스: RabbitMQ, Kafka, Azure Service Bus) |