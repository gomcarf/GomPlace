# [stackalloc](../KeywordsList.md)

<img src="../Images/image190.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 스택에 메모리 블록을 할당하는 식 |
| 메모리 관리 | GC 대상 아님, 메서드가 반환될 때 자동 해제 |
| 받는 형식 | `Span<T>` / `ReadOnlySpan<T>` (C# 7.2+, 권장), 포인터 (`unsafe` 필요) |
| 초기화 구문 | `stackalloc[] { 1, 2, 3 }` (C# 7.3+) |
| 식 안에서 사용 | `len <= 256 ? stackalloc byte[len] : new byte[len]` (C# 8.0+) |
| 요소 형식 | unmanaged 형식만 (기본 숫자형, 참조 필드 없는 struct) |
| 장점 | 빠른 할당, 가비지 없음 |
| 제약 | 반환·필드 저장·await 너머 사용 불가, catch/finally 안에서 사용 불가 |
| 주의 ① | 스택 오버플로 → catch 불가, 프로세스 종료 → 작은 크기만 할당 |
| 주의 ② | 반복문 안에서 할당 금지 (메서드가 끝날 때까지 쌓임) |
| 주의 ③ | 초기값을 믿지 말고 직접 초기화 |
| 큰 버퍼 대안 | `ArrayPool<T>.Shared` |

## 정의

- 힙(heap)이 아니라 스택(stack)에 메모리 블록을 할당하는 식
- 이렇게 할당한 메모리는 가비지 컬렉터(GC)가 관리하지 않고, 메서드가 끝날 때 자동으로 해제됨.

```csharp
Span<int> buffer = stackalloc int[16];   // int 16개 크기의 공간을 스택에 확보
buffer[0] = 10;
```

- `new int[16]`은 힙에 배열 객체를 만들고 나중에 GC가 회수해야 함. `stackalloc`은 스택 포인터만 옮기면 되므로 할당이 매우 빠르고 가비지가 생기지 않음.

## 문법

```csharp
const int MaxStack = 256;
Span<byte> buf = length <= MaxStack
    ? stackalloc byte[length]   // 작으면 스택
    : new byte[length];         // 크면 힙
```

## 특징

1. GC 부담이 없음
    - 힙을 쓰지 않으므로 가비지가 생기지 않음.
    - 자주 호출되는 메서드 안의 짧은 임시 버퍼(문자열 가공, 파싱, 숫자 변환 등)에 효과가 큼.
2. 해제 시점은 "메서드가 끝날 때"
    - `{ }` 블록이 끝날 때가 아니라 메서드가 반환될 때 해제됨.
3. unmanaged 형식만 가능
    - `int`, `float`, `byte`, `char`, `bool`, enum, 그리고 참조 형식 필드가 없는 struct만 담을 수 있음. `string`이나 클래스는 담을 수 없음.

```csharp
Span<Vector3> v = stackalloc Vector3[4];   // OK (필드가 float뿐인 struct)
// Span<string> s = stackalloc string[4];  // 컴파일 오류
```

1. 메서드 밖으로 내보낼 수 없음
    - `Span<T>`는 `ref struct`라서 다음과 같은 제약이 있고, 컴파일러가 막아 줌.
        - 메서드에서 반환할 수 없음 (해제된 메모리를 가리키게 되므로)
        - 클래스 필드에 저장할 수 없음
        - 박싱하거나 람다에서 캡처할 수 없음
        - `async` 메서드에서 `await`를 넘어 사용할 수 없음
2. 크기에 변수를 쓸 수 있음
    - `stackalloc byte[length]`처럼 실행 중에 정한 크기도 쓸 수 있음. 크기 제한 문제 때문에 상한을 꼭 정해야 함.