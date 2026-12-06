# [null 연산자(??)](../KeywordsList.md)

<img src="../Images/image187.png" width=600></img>

| 항목 | `??` | `??=` |
| --- | --- | --- |
| **의미** | 왼쪽이 null이면 오른쪽 값 사용 | 왼쪽이 null이면 오른쪽을 대입 |
| **도입** | C# 2 | C# 8 |
| **같은 코드** | `a != null ? a : b` | `if (a == null) a = b;` |
| **왼쪽 조건** | 참조 형식 또는 `T?` | 변수, 프로퍼티, 인덱서 (참조 형식 또는 `T?`) |
| **오른쪽 평가** | 왼쪽이 null일 때만 (지연) | 왼쪽이 null일 때만 |
| **결합** | 오른쪽 결합 `a ?? (b ?? c)` | — |
| **우선순위** | 매우 낮음 → 괄호 주의 | 대입 연산자 수준 |
| **대표 용도** | 기본값, `?.`의 결과 정리 | 지연 초기화, 캐싱 |

## 정의

- `??` (null 병합 연산자, C# 2) : 왼쪽 값이 null이 아니면 왼쪽을, null이면 오른쪽을 결과로 돌려줌. "null일 때 쓸 기본값"을 한 줄로 지정하는 연산자.
- `??=` (null 병합 할당 연산자, C# 8) : 왼쪽 변수가 null일 때만 오른쪽 값을 대입.

```csharp
string display = nickname ?? "익명";
// 같은 의미
string display = nickname != null ? nickname : "익명";

_items ??= new List<Item>();
// 같은 의미
if (_items == null) _items = new List<Item>();
```

## 특징

#### **1. 지연 평가 : 오른쪽은 필요할 때만 실행**

```csharp
var data = cached ??LoadFromDisk();
```

- `cached`가 null이 아니면 `LoadFromDisk()`는 호출되지 않음. 그래서 비용이 큰 기본값을 오른쪽에 둬도 안전. 왼쪽 식도 한 번만 평가됨.

#### **2. 왼쪽은 null이 될 수 있는 타입이어야 함**

```csharp
int  a =5;
int  b = a ??0;        // ❌ CS0019: int는 null이 될 수 없음
int? c =null;
int  d = c ??0;        // ✓
```

- 왼쪽에 올 수 있는 것은 참조 형식(string, 클래스 등)과 Nullable 값 형식(`int?` 등).

#### **3. 결과 타입은 오른쪽에 따라 정해짐**

| **식** | **결과 타입** |
| --- | --- |
| `int? ?? int` | `int` (null이 사라짐) |
| `int? ?? int?` | `int?` (여전히 null 가능) |
| `string ?? string` | `string` |
- 그래서 `?.`의 결과(`T?`)를 다시 `T`로 돌려놓을 때 짝으로 씀.

```csharp
int len = name?.Length ??0;     // int? → int
```

#### **4. 오른쪽 결합: 여러 후보를 순서대로**

```csharp
var cfg = userCfg ?? projectCfg ?? defaultCfg;
// = userCfg ?? (projectCfg ?? defaultCfg)
// 처음으로 null이 아닌 값을 선택
```

#### **5. 우선순위가 매우 낮음**

- `??`는 산술, 비교, 논리 연산자보다 나중에 계산됨.

```csharp
int a = bonus ??0 +10;// ✗ bonus ?? (0 + 10) 으로 해석 → bonus가 5면 결과 5
int b =(bonus ??0) +10;// ✓ 의도대로라면 괄호 필수
```

## 기능

| 용도 | 예 |
| --- | --- |
| 기본값 지정 | `string name = input ?? "익명";` |
| Nullable → 일반 값 변환 | `int hp = savedHp ?? 100;` |
| `?.`와 조합 | `int count = list?.Count ?? 0;` |
| 우선순위 있는 후보 선택 | `user ?? project ?? default` |
| null이면 예외 (C# 7) | `_x = x ?? throw new ArgumentNullException(nameof(x));` |
| 지연 초기화 (`??=`) | `_cache ??= Load();` |
| 캐싱 프로퍼티 (`??=`) | `public Shop Shop => _shop ??= FindShop();` |
| 선택적 매개변수 기본값 (`??=`) | `void Spawn(List<Item> items = null) { items ??= new(); }` |