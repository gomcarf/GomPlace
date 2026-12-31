# [yield return](../KeywordsList.md)

<img src="../Images/image225.png" width=600></img>

| 항목 | `return` | `yield return` |
| --- | --- | --- |
| **메서드 상태** | 끝남 | 멈춰 있음 |
| **지역 변수** | 사라짐 | 유지됨 |
| **내주는 값** | 하나 | 여러 개를 차례로 |
| **실행 시점** | 호출 즉시 | 값을 요청받을 때 |
| **반환 타입** | 자유 | `IEnumerable<T>`, `IEnumerator<T>` 등 |
| **끝내기** | `return` | `yield break` 또는 메서드 끝 |

## 정의

- yield return은 값을 하나 내주고 메서드를 그 자리에 멈춰 두는 문장
- 다음 값을 요청받으면 바로 다음 줄부터 이어서 실행

| 문장 | 하는 일 |
| --- | --- |
| `return 값;` | 값을 돌려주고 메서드를 끝냄 |
| `yield return 값;` | 값을 하나 주고 멈춤, 나중에 이어서 실행 |
| `yield break;` | 값 없이 반복을 끝냄 |

```csharp
IEnumerable<int> Count(int max)
{
    if (max <= 0) yield break;
    for (int i = 1; i <= max; i++)
        yield return i;
}
```

## 특징

- 한 메서드에서 여러 번 쓸 수 있음. 실행된 횟수만큼 값이 나옴.
- 반환 타입이 정해져 있음. `IEnumerable`, `IEnumerator`와 그 제네릭 버전만 됨. 비동기 버전은 `IAsyncEnumerable<T>`.
- 일반 `return 값;`과 섞을 수 없음. (CS1622) 끝낼 때는 `yield break;`를 씀.
- 컴파일러가 클래스로 바꿔 줌. 멈춘 위치와 지역 변수를 필드에 저장해서 이어서 실행할 수 있음.

## 컴파일러가 만드는 코드

```csharp
class CountIterator
{
    int _state;          // 멈춘 위치
    int _i, _max;        // 지역 변수와 매개변수
    public int Current;  // 내줄 값

    public bool MoveNext()
    {
        if (_state == 0) { _i = 1; _state = 1; }
        else _i++;
        if (_i > _max) return false;
        Current = _i;
        return true;
    }
}
```

`foreach`는 `MoveNext()`를 부르고 `Current`를 읽는 일을 false가 나올 때까지 반복.

## 기능

#### 1. 처리 단계를 이어 붙이기

```csharp
IEnumerable<int> Make()
{
    for (int i = 1; i <= 3; i++) { Print($"만들기 {i}"); yield return i; }
}

IEnumerable<int> Double(IEnumerable<int> source)
{
    foreach (int n in source) { Print($"변환 {n}"); yield return n * 2; }
}

foreach (int x in Double(Make())) { }
// 만들기 1 → 변환 1 → 만들기 2 → 변환 2 → 만들기 3 → 변환 3
```

전부 만든 뒤 변환하는 것이 아니라 하나씩 끝까지 흘러감. 중간 리스트가 필요 없고, 첫 결과가 빨리 나옴. LINQ의 `Where`와 `Select`가 이렇게 동작함.

#### 2. 복잡한 구조를 한 줄로 펼치기

```csharp
IEnumerable<Transform> AllChildren(Transform t)
{
    foreach (Transform child in t)
    {
        yield return child;
        foreach (var grand in AllChildren(child))   // 하위 결과도 하나씩 다시 내줌
            yield return grand;
    }
}
```

#### 3. 규칙을 순서대로 나열하기

```csharp
IEnumerable<string> Validate(Item item)
{
    if (string.IsNullOrEmpty(item.Name)) yield return "이름이 없습니다";
    if (item.Price < 0) yield return "가격이 음수입니다";
}
```

리스트를 만들고 추가하는 코드 없이 오류 목록을 돌려줄 수 있음