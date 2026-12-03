# [Queue](..KeywordsList.md)

<img src="../Imsges/image179.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 먼저 넣은 데이터가 먼저 나오는 FIFO 제네릭 컬렉션 |
| 네임스페이스 | `System.Collections.Generic` |
| 추가 / 제거 | `Enqueue()`로 뒤에 추가, `Dequeue()`로 앞에서 제거 |
| 확인 | `Peek()`: 앞 요소를 보기만 함 / `Count`: 개수 |
| 안전한 사용 | `TryDequeue()`, `TryPeek()`: 빈 큐 예외 방지 |
| 성능 | 추가·제거·조회 O(1), `Contains` O(n) |
| 제약 | 인덱스 접근 불가, foreach 중 수정 불가, 스레드 안전하지 않음 |
| 대안 | 동시성은 `ConcurrentQueue`, 우선순위는 `PriorityQueue`, LIFO는 `Stack` |
| 활용 | BFS, 작업 대기열, 오브젝트 풀링, 순차 대사 출력 |

## 정의

- 먼저 넣은 데이터가 먼저 나오는(FIFO, First-In First-Out) 구조의 제네릭 컬렉션

```csharp
using System.Collections.Generic;

Queue<int> queue = new Queue<int>();
```

## 특징

- FIFO 구조 : 데이터는 뒤(Back)로 들어가고 앞(Front)에서 나옴.
- 제네릭 타입 : `Queue<string>`, `Queue<Enemy>`처럼 타입을 정해서 쓰므로 형변환이 필요 없고 타입 안전성이 보장됨.
- 인덱스로 접근할 수 없음 : `queue[0]` 같은 문법은 쓸 수 없습니다. 맨 앞 요소만 꺼내거나 볼 수 있음.
- 크기 자동 확장 : 내부적으로 원형 배열(circular array)을 사용하며, 공간이 부족하면 자동으로 늘어남.
- null 허용: 참조 타입이면 `null`도 넣을 수 있음.
- 중복 허용: 같은 값을 여러 번 넣을 수 있음.

## 기능

| 멤버 | 설명 | 시간 복잡도 |
| --- | --- | --- |
| `Enqueue(item)` | 뒤에 요소 추가 | O(1), 확장 시 O(n) |
| `Dequeue()` | 맨 앞 요소를 반환하고 제거 | O(1) |
| `Peek()` | 맨 앞 요소를 반환만 함 (제거 X) | O(1) |
| `TryDequeue(out T)` | 안전하게 꺼내기, 성공 여부를 bool로 반환 | O(1) |
| `TryPeek(out T)` | 안전하게 보기 | O(1) |
| `Count` | 요소 개수 | O(1) |
| `Contains(item)` | 포함 여부 확인 | O(n) |
| `Clear()` | 전체 비우기 | O(n) |
| `ToArray()` | 배열로 복사 | O(n) |
| `TrimExcess()` | 남는 내부 용량 정리 | O(n) |

```csharp
Queue<string> q = new Queue<string>();
q.Enqueue("A");
q.Enqueue("B");
q.Enqueue("C");

Console.WriteLine(q.Peek());    // A (제거 안 됨)
Console.WriteLine(q.Dequeue()); // A (제거됨)
Console.WriteLine(q.Count);     // 2

foreach (var item in q)         // B, C 순서로 출력 (요소는 그대로 남음)
    Console.WriteLine(item);

while (q.TryDequeue(out string value)) // 예외 걱정 없이 다 꺼내기
    Console.WriteLine(value);
```

## 자주 쓰이는 곳

- BFS(너비 우선 탐색) 알고리즘
- 작업·이벤트·메시지를 순서대로 처리하는 대기열
- Unity에서 오브젝트 풀링: 비활성 오브젝트를 큐에 넣어 두었다가 꺼내 재사용
- Unity에서 대사·튜토리얼 문장을 순서대로 출력