# [Generics](../KeywordsList.md)

<img src="../Images/image204.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 형식을 매개변수(`<T>`)로 받아 하나의 코드를 여러 형식에 재사용 |
| 도입 버전 | C# 2.0 |
| 장점 | 컴파일 시점 형식 검사, 값 형식 박싱 없음, 형변환 불필요 |
| 적용 대상 | 클래스, 구조체, 인터페이스, 메서드, 대리자 |
| 적용 불가 | 속성·인덱서·이벤트·생성자·연산자의 자체 형식 매개변수 |
| 형식 추론 | 제네릭 메서드는 인수로 T 추론 (반환형만으로는 불가) |
| 제약 조건 | `class`, `struct`, `new()`, 부모 클래스, 인터페이스, `unmanaged`, `notnull` |
| 기본값 | `default(T)` / `default` |
| 공변·반공변 | `out T` / `in T`, 인터페이스·대리자와 참조 형식에만 |
| 런타임 | 형식 정보 유지(`typeof(T)` 가능), 값 형식은 전용 코드, 참조 형식은 공유 |
| static 필드 | 닫힌 형식마다 따로 존재 |
| 주의 | T끼리 `+`, `==` 불가 → `EqualityComparer<T>`, `IComparable<T>` |
| Unity | `GetComponent<T>()`, 제네릭 싱글턴, 열린 제네릭 컴포넌트는 직접 부착 불가 |

## 정의

- 형식(type)을 매개변수처럼 받아서, 하나의 코드를 여러 형식에 재사용할 수 있게 하는 기능
- 형식 자리에 T 같은 형식 매개변수를 두고, 사용할 때 실제 형식을 넣음

```csharp
public class Box<T>          // T: 형식 매개변수
{
    public T Item;
}

Box<int> a = new Box<int>();        // T = int
Box<string> b = new Box<string>();  // T = string
```

## 왜 필요한가(Object와 비교)

- 제네릭이 없던 시절에는 아무 형식이나 담으려고 `object`를 사용

```csharp
ArrayList list = new ArrayList();
list.Add(10);              // int → object 변환(박싱)
list.Add("abc");           // 다른 형식도 그냥 들어감
int n = (int)list[1];      // 컴파일은 되지만 실행 중 InvalidCastException
```

```csharp
List<int> list = new List<int>();
list.Add(10);              // 박싱 없음
// list.Add("abc");        // 컴파일 오류로 미리 차단
int n = list[0];           // 형변환 필요 없음
```

| 비교 | `object` 방식 | 제네릭 |
| --- | --- | --- |
| 형식 검사 | 실행 중 (오류를 늦게 발견) | 컴파일 시점 |
| 값 형식 | 박싱·언박싱 발생 | 박싱 없음 |
| 형변환 | 매번 필요 | 필요 없음 |
| 코드 재사용 | 가능 | 가능 |

## 제네릭 사용 가능한 곳

#### **제네릭 클래스·구조체**

```csharp
public class Pool<T> { private Stack<T> items = new(); }
public struct Pair<TKey, TValue> { public TKey Key; public TValue Value; }
```

- 형식 매개변수는 여러 개 쓸 수 있음.
- 하나면 `T`, 여러 개면 `TKey`, `TValue`처럼 `T`로 시작하는 이름을 붙이는 것이 관례.

#### **제네릭 인터페이스**

```csharp
public interface IRepository<T> { T Get(int id); void Add(T item); }
```

#### **제네릭 메서드**

- 클래스가 제네릭이 아니어도 메서드만 제네릭으로 만들 수 있음.

```csharp
public static void Swap<T>(ref T a, ref T b)
{
    T temp = a; a = b; b = temp;
}
```

#### **제네릭 대리자**

```csharp
Func<int, int, int> add = (x, y) => x + y;
Action<string> log = msg => Console.WriteLine(msg);
```

- 사용할 수 없는 곳 : 속성, 인덱서, 이벤트, 생성자, 연산자는 자기만의 형식 매개변수를 가질 수 없음. 클래스의 `T`를 쓰는 것은 가능.

## 기능

#### **형식 추론**

- 제네릭 메서드는 인수를 보고 T를 자동으로 추론.

```csharp
int x = 1, y = 2;
Swap(ref x, ref y);        // Swap<int>로 추론
```

- 반환형만으로는 추론하지 못하므로, 그때는 `Get<int>()`처럼 직접 적어야 함.

#### **제약 조건 (`where`)**

- T에 올 수 있는 형식을 제한.
- 제약을 걸면 그 형식이 가진 기능을 T에서 쓸 수 있음.

```csharp
public T Create<T>() where T : new() => new T();   // new()가 있어야 new T() 가능

public T Max<T>(T a, T b) where T : IComparable<T>
    => a.CompareTo(b) > 0 ? a : b;                 // CompareTo 사용 가능
```

| 제약 | 의미 |
| --- | --- |
| `where T : class` | 참조 형식만 |
| `where T : struct` | null이 아닌 값 형식만 |
| `where T : new()` | 매개변수 없는 public 생성자가 있어야 함 |
| `where T : 부모클래스` | 해당 클래스이거나 상속한 형식 |
| `where T : 인터페이스` | 해당 인터페이스를 구현한 형식 |
| `where T : U` | 다른 형식 매개변수 U이거나 U를 상속한 형식 |
| `where T : unmanaged` | 참조 필드가 없는 값 형식 (C# 7.3) |
| `where T : notnull` | null을 허용하지 않는 형식 (C# 8.0) |
- 여러 제약을 함께 쓸 때는 `class`/`struct`를 맨 앞, `new()`를 맨 뒤에 둠.

```csharp
where T : class, IDisposable, new()
```

#### **`default(T)`**

- T가 무엇인지 모를 때 기본값을 얻음.
- 참조 형식은 `null`, 숫자는 `0`, `bool`은 `false`.
- C# 7.1부터는 `default`만 써도 됨.

```csharp
public T FindOrDefault(Predicate<T> match)
{
    foreach (var item in items) if (match(item)) return item;
    return default;
}
```

#### **공변성(`out`)과 반공변성(`in`)**

- 인터페이스와 대리자의 형식 매개변수에 붙여, 상속 관계에 있는 형식끼리 대입할 수 있게 함.

```csharp
IEnumerable<string> strs = new List<string>();
IEnumerable<object> objs = strs;          // 공변성: IEnumerable<out T>

Action<object> printObj = o => Console.WriteLine(o);
Action<string> printStr = printObj;       // 반공변성: Action<in T>
```

- `out T`: T를 반환에만 사용 → 자식 형식을 부모 형식으로 대입 가능
- `in T`: T를 매개변수에만 사용 → 부모 형식을 자식 형식으로 대입 가능
- 인터페이스와 대리자에만, 그리고 참조 형식에만 적용됨. 그래서 `List<string>`을 `List<object>`에 넣거나 `IEnumerable<int>`를 `IEnumerable<object>`에 넣을 수는 없음.