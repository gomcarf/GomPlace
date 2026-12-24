# [숨은 할당 - 클로저](../KeywordsList.md)

<img src="../Images/image211.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 람다·무명 메서드·로컬 함수가 바깥 변수(지역 변수, 매개변수, `this`)를 캡처하는 것 |
| 할당 원리 | 캡처된 변수를 담는 숨은 클래스(`DisplayClass`) + 델리게이트 객체를 힙에 생성 |
| 캡처 없음 | 델리게이트를 static 필드에 캐싱 → 처음 1회만 할당 |
| `this`만 사용 | 숨은 클래스 없음, 델리게이트만 매번 할당 |
| 지역 변수 캡처 | 숨은 클래스 + 델리게이트, 매번 2개 할당 |
| 캡처 방식 | 값이 아니라 변수 자체를 공유 |
| `for` 루프 함정 | 반복 변수 하나를 공유 → 반복 안에서 복사본 변수 사용 |
| 할당 시점 | 람다 실행 시가 아니라 캡처된 변수의 스코프에 들어갈 때 |
| 수명 연장 | 델리게이트가 살아 있으면 캡처한 객체도 회수 안 됨 → 누수 위험 |
| 해결 ① | 델리게이트를 필드에 캐싱해 재사용 |
| 해결 ② | 상태를 캡처하지 말고 매개변수로 전달, 필드 활용 |
| 해결 ③ | 델리게이트로 변환하지 않는 로컬 함수는 무할당 |
| 해결 ④ | `static` 람다·로컬 함수로 캡처를 컴파일 오류로 차단 |
| 해결 ⑤ | 뜨거운 경로에서는 `Find`·LINQ 대신 `for` 문 |
| 확인 도구 | Unity Profiler GC Alloc, SharpLab, Rider Heap Allocations Viewer |

## 정의

- 클로저는 람다식, 무명 메서드, 로컬 함수가 자신의 바깥에 있는 변수(지역 변수, 매개변수, this)를 붙잡아(capture) 사용하는 것

```csharp
Enemy FindEnemy(int id)
{
    return enemies.Find(e => e.id == id);   // 람다가 바깥의 매개변수 id를 사용
}
```

- 람다는 나중에, 다른 곳에서 실행될 수도 있음. 그런데 `id`는 원래 `FindEnemy`가 끝나면 사라지는 지역 값임. 그래서 컴파일러는 `id`를 메서드가 끝난 뒤에도 살아 있을 수 있는 곳, 즉 힙으로 옮김. 이 과정에서 코드에 `new`가 없는데도 힙 할당이 생기므로 대표적인 숨은 할당.

## 컴파일러가 하는 일

위 코드를 컴파일러가 실제로 하는 일로 변경하면

```csharp
// 컴파일러가 몰래 만드는 클래스 (실제 이름은 <>c__DisplayClass0_0 같은 형태)
sealed class DisplayClass
{
    public int id;                                   // 캡처된 변수가 필드가 됨
    public bool Match(Enemy e) => e.id == this.id;   // 람다 본문이 메서드가 됨
}

Enemy FindEnemy(int id)
{
    var closure = new DisplayClass();                // 할당 ① 숨은 클래스 객체
    closure.id = id;
    return enemies.Find(new Predicate<Enemy>(closure.Match)); // 할당 ② 델리게이트 객체
}
```

- 즉, `FindEnemy`를 호출할 때마다 객체가 2개씩 힙에 생김. 이것을 `Update`에서 매 프레임 호출하면 초당 수백 개의 쓰레기가 쌓이게 됨.

## 캡처 종류에 따른 할당 차이

| 람다의 형태 | 예시 | 할당 |
| --- | --- | --- |
| 아무것도 캡처하지 않음 | `e => e.hp <= 0` | 처음 한 번만. 컴파일러가 델리게이트를 static 필드에 캐싱해 재사용 |
| `this`(필드·메서드)만 사용 | `e => e.hp <= hpLimit` (hpLimit은 필드) | 숨은 클래스 없음, 델리게이트만 매번 1개 |
| 지역 변수·매개변수 캡처 | `e => e.id == id` | 숨은 클래스 + 델리게이트, 매번 2개 |
- 같은 `Find` 호출이라도 람다 안에서 무엇을 쓰느냐에 따라 비용이 달라짐.
- 그래서 할당 여부는 람다가 바깥의 무엇을 참조하는지를 보고 판단해야 함.

## 특징

1. 값이 아니라 "변수 자체"를 캡처
- 클로저는 캡처 시점의 값을 복사하지 않고, 변수를 공유.
- 바깥에서 변수를 바꾸면 람다 안에서도 바뀐 값이 보이고, 람다 안에서 바꾸면 바깥에도 반영됨.

```csharp
int count = 0;
Action inc = () => count++;
inc(); inc();
Console.WriteLine(count);   // 2
```

1. `for` 루프 변수 함정

`for`의 반복 변수는 루프 전체에서 하나의 변수. 그래서 모든 람다가 같은 변수를 공유.

```csharp
for (int i = 0; i < buttons.Length; i++)
    buttons[i].onClick.AddListener(() => SelectSlot(i));
// 어떤 버튼을 눌러도 SelectSlot(buttons.Length) 호출!

for (int i = 0; i < buttons.Length; i++)
{
    int index = i;                       // 반복마다 새 변수
    buttons[i].onClick.AddListener(() => SelectSlot(index));
}
```

- Unity UI에서 버튼을 반복문으로 연결할 때 매우 자주 생기는 실수.
- `foreach`의 반복 변수는 C# 5부터 반복마다 새로 만들어지므로 이 문제가 없음.
1. 같은 스코프의 람다들은 숨은 클래스를 공유
- 한 메서드 안에서 여러 람다가 변수를 캡처하면 컴파일러는 숨은 클래스 하나에 모두 담음.
- 그래서 람다 A는 `bigData`를 쓰지 않아도, 람다 B가 `bigData`를 캡처했다면 A가 살아 있는 동안 `bigData`도 함께 살아 있음.
1. 할당은 람다가 실행될 때가 아니라 스코프에 들어갈 때
- 숨은 클래스 객체는 캡처된 변수가 선언된 스코프에 들어가는 순간 만들어짐.
- 매개변수를 캡처했다면 메서드 시작 지점. 그래서 람다가 들어 있는 분기가 실행되지 않아도 할당이 생김.

```csharp
Enemy Get(int id, bool useCache)
{
    // 메서드에 들어오자마자 DisplayClass 할당 (id를 캡처하므로)
    if (useCache && cache.TryGetValue(id, out var e)) return e;   // 이 경로에서도 할당됨
    return enemies.Find(x => x.id == id);
}
```

- 이 경우 람다 부분을 별도 메서드로 분리하면 캐시 경로에서는 할당이 사라짐.
1. 수명 연장과 메모리 누수
- 델리게이트가 숨은 클래스를 참조하고, 숨은 클래스가 캡처한 변수를 참조.
- 따라서 델리게이트가 살아 있는 동안 캡처한 모든 객체도 GC에 회수되지 않음.

```csharp
void Start()
{
    var hugeTexture = LoadBigTexture();
    GameEvents.OnPause += () => Debug.Log(hugeTexture.width);   // static 이벤트에 등록
    // 해제하지 않으면 hugeTexture와 이 MonoBehaviour까지 계속 살아 있음
}
```

- 게다가 람다로 구독하면 `-=`로 해제할 수도 없어서 누수가 생기기 쉬움.

## **확인 방법**

- Unity Profiler의 GC Alloc 열과 할당 콜스택에서 `<>c__DisplayClass`, `Predicate`, `Action` 생성 확인
- SharpLab(sharplab.io)에 코드를 넣고 C# 결과를 보면 `<>c__DisplayClass` 클래스가 실제로 만들어지는지 확인할 수 있음.
- Rider의 Heap Allocations Viewer는 클로저 할당 위치에 바로 표시를 해줌.