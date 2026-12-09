# [null 연산자(??=)](../KeywordsList.md)

<img src="../Images/image189.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 왼쪽이 `null`일 때만 오른쪽 값을 대입 |
| 도입 버전 | C# 8.0 |
| 같은 코드 | `if (a == null) a = b;` / `a = a ?? b;` |
| 단락 평가 | 왼쪽이 null이 아니면 오른쪽 식을 실행하지 않음 |
| 결과값 | 연산 후 왼쪽 값 (`return _x ??= new X();` 가능) |
| 왼쪽 조건 | 변수·속성·인덱서만 가능, 값 형식은 `T?` |
| 결합 방향 | 오른쪽 결합: `a ??= b ??= c` |
| 오버로드 | 불가 |
| 주의 ① | 스레드에 안전하지 않음 → `Lazy<T>`, `Interlocked` |
| 주의 ② | Unity의 `UnityEngine.Object`에는 사용 금지 (`==` 재정의를 무시함) |
| 주의 ③ | `dict[key] ??=`는 키가 없으면 예외 발생 |
| 주 용도 | 지연 초기화, 기본값 설정, 캐싱 |

## 정의

- 왼쪽 피연산자가 null일때만 오른쪽 값을 대입하는 연산자
- 널 병합 할당 연산자

```csharp
List<int> numbers = null;
numbers ??= new List<int>();   // numbers가 null이므로 새 리스트를 대입
numbers ??= new List<int>();   // 이미 값이 있으므로 아무 일도 하지 않음
```

```csharp
if (numbers == null)
    numbers = new List<int>();
// 또는 numbers = numbers ?? new List<int>();
```

## 특징

1. 단락 평가(short-circuit)
    - 왼쪽 값이 `null`이 아니면 오른쪽 식은 실행되지 않음. 그래서 비용이 큰 작업을 꼭 필요할 때만 실행할 수 있음.

```csharp
_config ??= LoadConfigFromDisk();  // _config가 null일 때만 파일을 읽음
```

1. 식 자체가 값을 가짐
    - `a ??= b`는 연산을 마친 뒤의 `a` 값을 결과로 돌려줌. 그래서 한 줄로 지연 초기화를 할 수 있음.

```csharp
private Dictionary<string, int> _cache;
public Dictionary<string, int> Cache => _cache ??= new Dictionary<string, int>();
```

1. 왼쪽에 올 수 있는 것
    - 왼쪽에는 변수, 속성(property), 인덱서만 올 수 있음. `GetValue() ??= 1`처럼 메서드 호출 결과에는 쓸 수 없음.
    - 값 형식은 nullable 형식이어야 함. `int`는 `null`이 될 수 없으므로 `int?`를 써야 함.

```csharp
int? count = null;
count ??= 0;          // OK
int n = (count ??= 5); // int?에 int를 대입하면 식의 결과 형식은 int
```

1. 오른쪽 결합
    - `a ??= b ??= c`는 `a ??= (b ??= c)`로 해석됨.
2. 오버로드 불가
    - 사용자 정의 클래스에서 `??`와 `??=`의 동작을 바꿀 수 없음.