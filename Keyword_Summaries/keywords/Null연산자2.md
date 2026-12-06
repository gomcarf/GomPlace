# [null 연산자(?.)](../KeywordsList.md)

<img src="../Images/image185.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 왼쪽이 null이면 null 반환, 아니면 멤버 접근 |
| **형태** | `a?.b`, `a?.M()`, `a?[i]` |
| **도입** | C# 6 (대입은 C# 14) |
| **단락 평가** | null이면 체인 뒤쪽과 인수 계산 전부 생략 |
| **결과 타입** | 값 형식 `T` → `T?`, 참조 형식은 그대로 |
| **평가 횟수** | 왼쪽 식은 1회만 → 이벤트 호출이 스레드 안전 |
| **짝꿍** | `??` (null이면 기본값) |
| **if에서** | `== true` 또는 `?? false`로 bool로 만들기 |
| **주의 1** | 남용하면 버그가 조용히 숨음 |
| **주의 2** | Unity Object에는 쓰지 말 것 |

## 정의

- 왼쪽 피연산자가 null이면 멤버 접근을 하지 않고 그 자리에서 null을 반환.
- null이 아니면 평소의 `.`처럼 멤버에 접근.
- 인덱서용 `?[]`도 있음. 둘 다 null을 확인하는 `if` 문을 한 줄로 줄여 주고, `NullReferenceException`을 막아 줌.

```csharp
// 예전
int? len = null;
if (name != null) len = name.Length;

// ?. 사용
int? len = name?.Length;
```

## 특징

#### 1. 단락 평가: 체인 전체를 건너뜀

```csharp
string city = user?.Address?.City;
```

| 상황 | 결과 |
| --- | --- |
| `user`가 null | 즉시 `null` (`.Address`, `.City` 모두 평가 안 함) |
| `Address`가 null | 즉시 `null` (`.City` 평가 안 함) |
| 모두 null이 아님 | `"Seoul"` |

`?.` 뒤에 이어지는 일반 `.`도 함께 생략됨.

```csharp
string up = text?.Trim().ToUpper();   // text가 null이면 Trim, ToUpper 둘 다 실행 안 함
```

메서드 인수 계산도 생략됨. `obj?.Do(Expensive())`에서 obj가 null이면 `Expensive()`는 호출되지 않음.

#### 2. 결과가 값 형식이면 Nullable로 바뀜

```csharp
int  a = name.Length;      // int
int? b = name?.Length;     // int? — null이 나올 수 있으니까
bool? c = enemy?.IsDead;   // bool?
```

그래서 `int`로 받고 싶으면 `??`와 짝으로 씀.

```csharp
int len = name?.Length ?? 0;
```

#### 3. 왼쪽 식은 한 번만 평가됨

```csharp
GetPlayer()?.Heal(10);
// GetPlayer()는 한 번만 호출됨 (임시 변수에 저장 후 검사)
```

이 성질 덕분에 이벤트 호출이 스레드 안전해짐.

#### 4. if 조건에서는 `bool?` 처리가 필요

```csharp
if (enemy?.IsDead) { }           // ❌ CS0266: bool? → bool 변환 불가
if (enemy?.IsDead == true) { }   // ✓ null이면 false
if (enemy?.IsDead ?? false) { }  // ✓ 같은 의미
if (enemy is { IsDead: true }) { }  // ✓ 속성 패턴 (C# 8)
```

#### 5. 대입의 왼쪽 (C# 14+)

```csharp
player?.Hp = 100;   // C# 14부터 가능: player가 null이 아닐 때만 대입
                    // 이전 버전에서는 CS0131 컴파일 에러
```

Unity는 C# 9를 쓰므로 이 문법을 사용할 수 없음. `if (player != null) player.Hp = 100;`으로 씀.

## 기능

| 용도 | 예 |
| --- | --- |
| null일 수 있는 객체의 속성 읽기 | `int? len = name?.Length;` |
| null이면 호출 생략 | `callback?.Invoke(result);` |
| 깊은 객체 체인 탐색 | `config?.Graphics?.Resolution?.Width` |
| 컬렉션 요소 접근 | `items?[0]`, `dict?["key"]` |
| **이벤트 발생** | `OnDied?.Invoke();` |
| 선택적 의존성 | `_logger?.Log("저장 완료");` (로거가 없어도 동작) |