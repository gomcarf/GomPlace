# [제네릭 (Generic)](../KeywordsList.md)

<img src="../Images/image214.png" width=600></img>

| 항목 | object 방식 (`ArrayList`) | 제네릭 (`List<T>`) |
| --- | --- | --- |
| **타입 검사** | 실행 중 (예외 발생) | 컴파일 시점 |
| **꺼낼 때** | 캐스팅 필요 | 그대로 사용 |
| **값 형식 저장** | 박싱 발생 | 박싱 없음 |
| **코드 재사용** | 가능 | 가능 |

## 정의

- 타입을 매개변수처럼 받는 문법.
- T라는 자리만 만들어 두고, 실제 타입은 사용할 때 정함.
- 코드 하나로 여러 타입을 안전하게 다룰 수 있음

```csharp
public class Box<T>
{
    public T Value { get; set; }
}

var a = new Box<int> { Value = 5 };
var b = new Box<string> { Value = "검" };
a.Value = "글자";   // ❌ 컴파일 에러: int 상자에는 int만
```

## 특징

- 타입 안전 : 잘못된 타입을 넣으면 실행 전에 컴파일 에러로 알려 줌.
- 박싱이 없음 : `List<int>`는 int를 그대로 저장.
- 캐스팅이 필요 없음 : 꺼낼 때 이미 원래 타입.
- 타입 추론 : 제네릭 메서드는 인수를 보고 `T`를 알아냅니다. `Swap(ref x, ref y)`처럼 `<int>`를 생략할 수 있음.
- 타입마다 별개 : `Box<int>`와 `Box<string>`은 서로 다른 타입이고, static 필드도 따로 가짐.

## 기능

| 용도 | 예 |
| --- | --- |
| **컬렉션** | `List<T>`, `Dictionary<TKey, TValue>` |
| **범용 메서드** | `Swap<T>`, `GetComponent<T>()` |
| **재사용 구조** | `ObjectPool<T>`, `Singleton<T>`, `EventChannelSO<T>` |
| **델리게이트** | `Func<T, TResult>`, `Action<T>` |

#### 제약 조건 (`where`)

제약이 없으면 `T`가 무엇인지 몰라서 `ToString()` 같은 기본 멤버만 쓸 수 있습니다. 조건을 걸면 그 타입의 멤버를 쓸 수 있음.

```csharp
void Hit<T>(T target) where T : IDamageable
{
    target.TakeDamage(10);   // 제약 덕분에 호출 가능
}
```

| 제약 | T가 될 수 있는 것 |
| --- | --- |
| `where T : struct` | 값 형식 |
| `where T : class` | 참조 형식 |
| `where T : new()` | 매개변수 없는 생성자가 있는 타입 (`new T()` 가능) |
| `where T : Enemy` | Enemy 또는 그 자식 |
| `where T : IDamageable` | 해당 인터페이스를 구현한 타입 |
| `where T : Enum` | 열거형 (C# 7.3) |

## 알아두면 좋은 내용

- 기본값은 `default`: `T`가 값 형식일 수도 있어서 `return null;`은 쓸 수 없음. `return default;`를 쓰면 int는 0, 클래스는 null이 됨.
- 비교는 `EqualityComparer<T>.Default.Equals(a, b)`: 제약 없는 `T`에는 `==`를 쓸 수 없음.
- `List<Boss>`는 `List<Enemy>`가 아님 : Boss가 Enemy의 자식이어도 리스트끼리는 대입되지 않음. 읽기 전용인 `IEnumerable<Enemy>`로는 받을 수 있음(공변성).
- Unity : `Pool<T> : MonoBehaviour` 같은 제네릭 컴포넌트는 오브젝트에 바로 붙일 수 없음. `class BulletPool : Pool<Bullet> { }`처럼 타입을 정한 클래스를 만들어 붙임.