# [Span\<T>](../KeywordsList.md)

<img src="../Images/image188.png" width=600></img>

| 항목 | 핵심 내용 |
| --- | --- |
| 정의 | 연속 메모리 구간을 가리키는 타입 안전한 뷰 (참조 + 길이) |
| 도입 | C# 7.2 / .NET Core 2.1 |
| 형태 | `ref struct` → 스택에만 존재, 힙 할당 없음 |
| 대상 메모리 | 배열, `stackalloc`, 문자열, 네이티브 메모리 |
| 핵심 장점 | 복사 없이 자르기(`Slice`), GC 부담 감소, 범위 검사로 안전 |
| 읽기 전용 | `ReadOnlySpan<T>` (문자열 처리에 주로 사용) |
| 주요 API | `AsSpan`, `Slice`, `[a..b]`, `CopyTo`, `Fill`, `IndexOf`, `int.Parse(span)` |
| 제약 | 필드 저장, 박싱, 람다 캡처 불가 / `async`와 `yield`에서 제한 |
| 대안 | 힙 보관이나 비동기 작업이 필요하면 `Memory<T>` 사용 |
| 주의 | `stackalloc`은 작게, 원본 수명이 Span보다 길어야 함, 수정하면 원본에 반영됨 |

## 정의

- 연속된 메모리 구간을 가리키는 타입 안전한 "뷰(view)”
- 데이터를 소유하지 않음. 내부에는 "시작 위치에 대한 참조 + 길이"만 들어 있음.
- 그래서 배열의 일부를 다룰 때 새 배열을 만들지 않고, 데이터도 복사하지 않고 원본을 바로 읽고 쓸 수 있음.
- `ref struct`로 선언되어 있어서 스택에만 존재할 수 있음.

```csharp
int[] arr = { 10, 20, 30, 40, 50, 60, 70, 80 };
Span<int> s = arr.AsSpan(2, 4);   // 30, 40, 50, 60 구간을 가리킴 (복사 없음)

s[0] = 99;
Console.WriteLine(arr[2]);        // 99 → 원본이 바뀜
```

## 특징

1. **다양한 메모리를 같은 방식으로 다룸**
    - 아래 메모리들을 모두 하나의 API로 처리할 수 있음.
        - 관리 배열: `T[]`
        - 스택 메모리: `stackalloc`
        - 문자열: `ReadOnlySpan<char>`
        - 비관리 메모리: 포인터, `NativeMemory`

```csharp
Span<byte> stackBuf = stackalloc byte[128];  // 힙 할당 없이 스택 버퍼
ReadOnlySpan<char> text = "Hello World".AsSpan();
```

1. **할당과 복사가 없음**
    - `Slice()`도 새로운 뷰를 만들 뿐. `string.Substring()`이나 `Array.Copy()`와 달리 GC가 수거할 쓰레기가 생기지 않음.
2. **배열처럼 쓸 수 있고 안전함**
    - 인덱서 `s[i]`, `Length`, `foreach`를 지원합니다.
    - **범위 검사**가 있어서, 포인터처럼 빠르면서도 범위를 벗어나면 예외가 발생합니다.
3. **읽기 전용 버전 `ReadOnlySpan<T>`**
    - 원본을 수정하면 안 될 때 사용. 문자열은 불변이므로 `string`에서 얻는 Span은 항상 `ReadOnlySpan<char>`

## 기능

| 분류 | 메서드 / 문법 |
| --- | --- |
| 생성 | `arr.AsSpan()`, `new Span<T>(arr, start, len)`, `stackalloc` |
| 자르기 | `Slice(start, length)`, 범위 문법 `s[1..3]`, `s[^2..]` |
| 복사·채우기 | `CopyTo`, `TryCopyTo`, `Fill`, `Clear`, `ToArray()` (이것만 새 배열을 할당함) |
| 검색·비교 | `IndexOf`, `Contains`, `SequenceEqual`, `StartsWith`, `EndsWith` (`MemoryExtensions`) |
| 변환·파싱 | `int.Parse(ReadOnlySpan<char>)`, `TryFormat`, `MemoryMarshal.Cast<TFrom, TTo>` |