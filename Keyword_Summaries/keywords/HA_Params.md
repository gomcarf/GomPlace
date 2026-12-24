# [숨은 할당 - params 배열(가변 파라미터 함수)](../KeywordsList.md)

<img src="../Images/image213.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **원인** | 나열한 인수를 담을 배열을 컴파일러가 생성 |
| **발생 시점** | 인수를 1개 이상 나열한 모든 호출 |
| **예외** | 인수 0개, 배열 직접 전달, 고정 인수 오버로드 |
| **가장 비싼 형태** | `params object[]` + 값 형식 (배열 + 박싱) |
| **위험한 곳** | `Update`, 루프, 물리 콜백 |
| **해결** | 오버로드 겹쳐 쓰기, 결과 캐싱, 배열 재사용, 전용 오버로드 |
| **확인 방법** | Profiler의 GC Alloc 열, Rider의 힙 할당 표시 |

## 정의

- 숨은 할당은 코드에 new가 보이지 않는데도 힙 메모리가 할당되는 것
- `params` 메서드가 대표적
- 인수를 쉼표로 나열하면 컴파일러가 그것을 담을 배열을 호출할 때마다 새로 만듦

```csharp
float m = Mathf.Max(a, b, c);
// 실제 실행되는 코드
float m = Mathf.Max(new float[] { a, b, c });
```

## 특징

#### 1. 인수를 나열하면 1개여도 배열이 생김

| 호출 (`params int[]` 기준) | 배열 할당 |
| --- | --- |
| `Sum(1, 2, 3)` | 매번 생성 |
| `Sum(1)` | 매번 생성 |
| `Sum()` | 없음 (공용 빈 배열 사용) |
| `Sum(cachedArray)` | 없음 (그대로 전달) |
| 고정 인수 오버로드가 선택된 경우 | 없음 |

#### 2. `params object[]`는 할당이 겹침

```csharp
Debug.LogFormat("{0}/{1}", hp, maxHp);
```

- 이 한 줄에서 object 배열 1개, int 박싱 2개, 결과 문자열까지 할당됨.

#### 3. 한 번은 작지만 쌓이면 커짐

- `float` 3개짜리 배열은 64비트 .NET 기준 40바이트.
- 적 100명이 매 프레임 호출하면 40B × 60fps × 100 = 초당 약 240KB의 쓰레기가 됨.
- Unity의 GC는 세대 구분이 없어 이런 작은 쓰레기에도 약함.

## 기능(params가 배열을 쓰는 이유)

- 배열로 묶는 덕분에 메서드 하나로 인수 개수에 상관없이 받을 수 있음.
- 편의를 얻는 대신 할당 비용을 내는 구조. 그래서 쓸 곳을 구분하면 됨.

| 상황 | 판단 |
| --- | --- |
| 초기화, 로딩, 에디터 툴, 가끔 찍는 로그 | 그대로 써도 됨 |
| `Update`, 큰 루프, 물리 콜백 | 제거 대상 |

#### 자주 숨어 있는 곳

| 코드 | 숨은 할당 |
| --- | --- |
| `Mathf.Max(a, b, c)`, `Mathf.Min` | `float[]` (2개짜리는 오버로드가 있어 안전) |
| `LayerMask.GetMask("Enemy", "Wall")` | `string[]` |
| `Debug.LogFormat(...)` | `object[]` + 박싱 |
| `string.Format` 인수 4개 이상 | `object[]` + 박싱 (3개 이하는 배열 없이 박싱만) |
| 문자열 `+`로 5개 이상 연결 | `string[]` |

#### 없애는 방법

```csharp
// ① 2개짜리 오버로드를 겹쳐 쓰기
float m = Mathf.Max(Mathf.Max(a, b), c);

// ② 결과가 변하지 않으면 한 번만 구해 저장
int _mask;
void Awake() => _mask = LayerMask.GetMask("Enemy", "Wall");

// ③ 직접 만드는 API에는 자주 쓰는 개수의 오버로드 추가
int Sum(int a, int b) => a + b;
int Sum(int a, int b, int c) => a + b + c;
int Sum(params int[] nums) { /* 그 외의 경우 */ }

// ④ 배열을 필드에 두고 재사용
readonly float[] _buf = new float[3];
_buf[0] = a; _buf[1] = b; _buf[2] = c;
float m2 = Mathf.Max(_buf);
```

- C# 13부터는 `params ReadOnlySpan<int>`로 선언해 힙 배열 없이 받을 수 있음.
- Unity의 C# 9에서는 쓸 수 없음.