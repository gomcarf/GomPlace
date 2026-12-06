# [StringBuilder의 필요성](../KeywordsList.md)

<img src="../Images/image184.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 내용을 직접 수정할 수 있는 가변 문자열 버퍼 |
| **필요한 이유** | string은 불변 → 반복 결합 시 매번 새 할당과 전체 복사 (O(n²)) |
| **동작 원리** | 미리 확보한 char 버퍼에 기록, 차면 크게 확장 |
| **반복 결합 비용** | ≈ O(n), 할당 몇 번 |
| **최종 결과** | `ToString()`으로 string 1개 생성 |
| **성능 팁** | 예상 크기를 `Capacity`로 지정, `Clear()`로 재사용 |
| **적합** | 루프 조립, 개수 미정, 삽입·삭제·치환 반복 |
| **부적합** | 2~4개 한 번 결합 (`+`, `$""`가 더 간단하고 빠름) |
| **주의** | 스레드 안전 ✗, Dictionary 키로 ✗ |

## 정의

- `StringBuilder(System.Text` 네임스페이스)는 내용을 수정할 수 있는(가변) 문자열 버퍼 클래스
- 내부에 char 버퍼를 갖고 있어서, 글자를 붙이고(Append), 끼우고(Insert), 지우고(Remove), 바꿀(Replace) 때 그 버퍼를 직접 수정
- 다 만든 뒤 `ToString()`을 한 번 호출해 최종 `string`을 얻음

```csharp
var sb = new StringBuilder();
sb.Append("HP: ").Append(hp).Append('/').Append(maxHp);
string text = sb.ToString();
```

## 왜 필요한가

- string은 불변이라 "붙이기"가 사실은 "새로 만들기"

```csharp
string s = "";
for (int i = 0; i < 10000; i++)
    s += "A";
```

- `s += "A"` 한 번마다 다음 일이 일어납니다:
    1. 지금 길이 + 1만큼의 새 문자열을 힙에 할당.
    2. 기존 내용을 처음부터 전부 복사하고 "A"를 붙입.
    3. 이전 문자열은 쓰레기가 되어 GC를 기다림.
- 그래서 n번 붙이면 다음과 같음 :
    - 복사량: 1 + 2 + 3 + … + n = n(n+1)/2 → O(n²)
    - 10,000번이면 약 5천만 글자 복사와 중간 문자열 10,000개가 생김.
- StringBuilder는 버퍼의 빈 칸에 그냥 써 넣음
    
    ```csharp
    [A][B][C][D][ ][ ][ ][ ][ ][ ][ ][ ]   ← Capacity만큼 미리 확보
    ```
    
    - 빈 칸이 있으면 복사 없이 바로 기록.
    - 버퍼가 차면 한 번에 크게 확장. .NET Core 이후 버전은 새 청크를 연결하는 방식이라 기존 내용을 복사하지도 않음.
    - 결과적으로 n번 붙여도 ≈ O(n)이고, 할당은 몇 번 뿐.

## 특징

1. 가변(mutable): 같은 객체 안에서 내용이 바뀜. `sb[0] = 'X'`처럼 글자도 직접 수정할 수 있음.
2. 용량(Capacity) 개념 :
    - 기본 용량은 16자이고, 생성자로 미리 지정할 수 있음.
    - `Length`는 실제 글자 수, `Capacity`는 확보된 공간.
3. 메서드 체이닝 : `Append`, `Insert` 등이 자기 자신을 반환. 그래서 `.Append(a).Append(b)`처럼 이어 쓸 수 있음.
4. 타입별 오버로드 : `Append(int)`, `Append(float)`, `Append(char)` 등이 있어서 `object`로 받지 않음. 박싱이 없음.
5. 스레드 안전하지 않음 : 여러 스레드가 동시에 쓰면 안 됨.
6. 재사용 가능 : `Clear()`는 내용만 지우고 버퍼 메모리는 유지. 다음 조립에 그대로 다시 쓸 수 있음.

## 기능

| 메서드 | 기능 |
| --- | --- |
| `Append(x)` | 끝에 추가 (모든 기본 타입 오버로드) |
| `AppendLine(x)` | 추가 후 줄바꿈 |
| `AppendFormat(fmt, args)` | 서식 문자열로 추가 |
| `AppendJoin(sep, items)` | 구분자로 이어 붙이기 (.NET Core 2.0+) |
| `Insert(index, x)` | 중간에 삽입 |
| `Remove(start, length)` | 일부 삭제 |
| `Replace(old, new)` | 문자·문자열 치환 |
| `Clear()` | 내용 비우기 (용량 유지) |
| `this[i]` | 글자 읽기·쓰기 |
| `Length` / `Capacity` | 현재 길이 / 확보된 용량 |
| `ToString()` | 최종 string 생성 |