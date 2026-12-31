# [이터레이터](../KeywordsList.md)

<img src="../Images/image223.png" width=600></img>

| 항목 | List 반환 | 이터레이터 (`yield return`) |
| --- | --- | --- |
| **만드는 시점** | 호출 즉시 전부 | 요청할 때 하나씩 |
| **메모리** | 전체 개수만큼 | 현재 위치만 기억 |
| **중간에 멈추면** | 이미 다 만든 뒤 | 나머지는 만들지 않음 |
| **여러 번 반복** | 저장된 값 재사용 | 매번 다시 실행 |
| **개수·인덱스** | `Count`, `[i]` 사용 가능 | 없음 |
| **어울리는 곳** | 결과를 여러 번 쓸 때 | 한 번 훑거나 일부만 쓸 때 |

## 정의

- 이터레이터는 값을 한꺼번에 만들지 않고 요청받을 때마다 하나씩 내주는 메서드
- yield return으로 값을 주고 그 자리에서 멈췄다가, 다음 요청이 오면 이어서 실행

```csharp
IEnumerable<int> Count()
{
    yield return 1;
    yield return 2;
    yield return 3;
}

foreach (int n in Count()) Print(n);   // 1 2 3
```

## 특징

- 지연 실행 : 메서드를 호출하는 것만으로는 본문이 실행되지 않음. `foreach`가 첫 값을 요청할 때 시작.
- 위치와 지역 변수를 기억 : 멈춘 자리와 변수 값이 그대로 유지됨. 컴파일러가 이를 저장하는 클래스(상태 머신)를 만들어 줌.
- 필요한 만큼만 만듦 : 중간에 `break`하면 나머지는 만들지 않음.
- 반복할 때마다 처음부터 다시 실행 : 결과를 저장해 두지 않음

```csharp
IEnumerable<int> Count()
{
    Print("A"); yield return 1;
    Print("B"); yield return 2;
    Print("C");
}
foreach (int n in Count()) Print(n);   // A 1 B 2 C
```

## 기능

| 용도 | 예 |
| --- | --- |
| **조건에 맞는 것만 골라 주기** | 살아 있는 적만 반환 |
| **큰 데이터를 조금씩 처리** | 파일을 한 줄씩 읽기 |
| **끝없는 수열** | 짝수, 웨이브 번호 |
| **내 클래스를 foreach로 돌리기** | `GetEnumerator()` 구현 |
| **LINQ** | `Where`, `Select`가 이 방식으로 동작 |
| **Unity 코루틴** | `IEnumerator` + `yield return` |

```csharp
// 직접 만든 클래스를 foreach로 돌리기
class Inventory : IEnumerable<Item>
{
    readonly List<Item> _items = new();

    public IEnumerator<Item> GetEnumerator()
    {
        foreach (var item in _items)
            if (item != null) yield return item;
    }
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
foreach (var item in inventory) { }
```

## 구성 요소

| 이름 | 역할 |
| --- | --- |
| `yield return 값;` | 값을 주고 멈춤 |
| `yield break;` | 반복을 바로 끝냄 |
| `IEnumerable<T>` | foreach로 돌 수 있는 것 |
| `IEnumerator<T>` | 지금 어디까지 왔는지 기억하는 것 (`MoveNext`, `Current`) |