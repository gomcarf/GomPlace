# [숨은 할당 - 문자열 연결](../KeywordsList.md)

<img src="../Images/image209.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | `string`이 불변이라 연결·수정할 때마다 새 문자열 객체가 힙에 생기는 숨은 할당 |
| 한 문장의 `+` | `string.Concat` 한 번으로 합쳐짐, 조각 5개 이상이면 배열 추가 할당 |
| 상수 연결 | 컴파일 시점에 합쳐져 할당 없음 |
| 반복문 `+=` | 매번 전체 복사 → O(n²), 중간 문자열 모두 쓰레기 |
| `$""` 보간 | C# 9 이하(Unity)는 `string.Format` → 값 형식 박싱, C# 10+는 개선 |
| 기타 원인 | `ToString`, `Format`, `Substring`, `Split`, `ToLower`, `tag`, `name`, `Debug.Log` |
| 해결 ① | 값이 바뀔 때만 문자열 생성 (조건 검사, 이벤트) |
| 해결 ② | `StringBuilder`를 필드로 재사용 + `Clear()`, 최종 `ToString()` 1회 할당 |
| 해결 ③ | TextMeshPro `SetText("{0}", value)` 무할당 출력 |
| 해결 ④ | 숫자·고정 문자열 캐싱, `Animator.StringToHash` |
| 해결 ⑤ | `Span<char>` + `TryFormat`, ZString 라이브러리 |
| 비교 | `CompareTag`, `string.Equals(..., OrdinalIgnoreCase)` |
| 로그 | `[Conditional("UNITY_EDITOR")]` 래퍼로 빌드에서 제거 |
| 주의 | 1~2회 연결은 `+`로 충분, 프로파일러로 측정 후 최적화 |

## 정의

- string은 불변(immutable) 참조 형식
- 문자열을 바꾸는 것처럼 보이는 모든 작업은 실제로는 새 문자열 객체를 힙에 만듦.
- 이전 문자열은 더 이상 쓰이지 않으면 쓰레기가 되어 GC가 회수해야 함.
- 코드에 `new`가 없는데도 할당이 생기므로 대표적인 숨은 할당

```csharp
string s = "HP: ";
s += 100;        // "HP: "는 그대로 두고, "HP: 100"이라는 새 문자열을 만들어 s에 대입
```

## 불변인 이유

- 안전성 : 여러 곳에서 같은 문자열을 참조해도 누군가 내용을 바꿀 수 없음. Dictionary의 키로 써도 해시값이 변하지 않음.
- 스레드 안전 : 내용이 바뀌지 않으므로 동기화 없이 공유할 수 있음.
- 인터닝(Interning) : 코드에 쓴 문자열 리터럴(`"점수"`)은 런타임이 하나만 만들어 공유함.

## 할당이 생기는 방식

1. `+` 연결

```csharp
string a = "Lv." + level + " " + name;
```

- 컴파일러는 한 문장 안의 `+`들을 모아 `string.Concat(...)` 한 번으로 바꿈. 그래서 위 코드의 최종 문자열 할당은 한 번. 다만 추가로 다음 할당이 생길 수 있음.
    - `level`(int)을 문자열로 바꾸는 `ToString()` 할당
    - 컴파일러 버전에 따라 `string.Concat(object, object)`가 쓰여 박싱이 생기기도 함(최신 컴파일러는 `ToString()`을 호출해 박싱을 피함).
    - 연결할 조각이 5개 이상이면 조각들을 담을 `string[]` 배열도 할당됨.
- 참고로 상수끼리의 연결(`"a" + "b"`, `const` 문자열끼리)은 컴파일할 때 미리 합쳐지므로 할당이 없음.
1. 반복문 안의 `+=` (가장 위험)

```csharp
string s = "";
for (int i = 0; i < 1000; i++)
    s += i;      // 매번 지금까지의 내용 전체를 복사한 새 문자열 생성
```

- 반복할 때마다 새 문자열 + 이전 내용 전체 복사가 일어남.
- 문자열이 길어질수록 복사량이 늘어나 전체 비용이 O(n²)가 됨.
- 중간에 만들어진 문자열 999개는 모두 쓰레기가 됨.
1. 문자열 보간 `$""`

```csharp
string msg = $"HP {hp}/{maxHp}";
```

- C# 9 이하(Unity 포함) : 내부적으로 `string.Format`으로 바뀜. `hp`, `maxHp` 같은 값 형식은 `object`로 박싱되고, 인수가 4개 이상이면 `object[]` 배열도 만들어짐. (모든 조각이 문자열이면 `string.Concat`으로 바뀝니다.)
- C# 10 이상(.NET 6+) : `DefaultInterpolatedStringHandler`를 사용해 박싱과 중간 할당을 크게 줄였음. 하지만 최종 문자열 1개는 여전히 할당됨.
1. `string.Format`, `string.Join`, `ToString()`

```csharp
string.Format("{0:F1}초", time);  // 박싱 + params 배열 + 결과 문자열
time.ToString("F1");              // 결과 문자열
```

1. 문자열을 반환하는 메서드들
- `Substring`, `Split`(배열 + 조각 문자열들), `Replace`, `Trim`, `ToLower`, `ToUpper`, `PadLeft` 등은 모두 새 문자열을 반환함. 원본은 바뀌지 않음.

```csharp
name.ToLower();          // ❌ 결과를 버리면 아무 효과 없이 할당만 생김
name = name.ToLower();   // 새 문자열을 받아야 함
```

1. Unity에서 문자열을 만드는 API
- `gameObject.tag`, `gameObject.name`: 접근할 때마다 네이티브 문자열을 C# 문자열로 복사.
- `Debug.Log`: 메시지 문자열과 스택 트레이스 문자열을 만듦. 빌드에서도 실행

## 특징

- 문자열 할당은 크기가 제각각이라 비압축 GC(Unity의 Boehm GC)에서 단편화를 일으키기 쉬움.
- 한 번의 연결은 매우 작은 비용이지만, UI 갱신처럼 매 프레임 실행되는 코드에 들어가면 초당 수십~수백 개의 쓰레기 문자열이 쌓임.
- 할당이 코드에 드러나지 않아 프로파일러로 확인하기 전에는 놓치기 쉬움.

## 해결 방법

1. 값이 바뀔 때만 문자열 만들기 (가장 효과적)

```csharp
int lastScore = -1;
void Update()
{
    if (score != lastScore)
    {
        lastScore = score;
        scoreText.text = "점수: " + score;   // 점수가 바뀔 때만 할당
    }
}
```

이벤트를 쓰면 더 깔끔함. `OnScoreChanged` 이벤트가 발생할 때만 텍스트를 갱신하면 `Update`가 필요 없음.

1. `StringBuilder` 재사용

여러 조각을 반복해서 붙일 때 씀. 내부 버퍼(`char[]`)에 이어서 쓰므로 중간 문자열이 생기지 않음.

```csharp
private readonly StringBuilder sb = new StringBuilder(64);   // 필드로 한 번만 생성

string BuildLog(List<string> items)
{
    sb.Clear();                       // 버퍼 재사용
    for (int i = 0; i < items.Count; i++)
        sb.Append(items[i]).Append(", ");
    return sb.ToString();             // 최종 문자열 1개만 할당
}
```

주의할 점 :

- `ToString()`을 호출하면 최종 문자열은 결국 할당됨.
- 메서드 안에서 매번 `new StringBuilder()`를 만들면 그 자체가 할당. 필드로 두고 `Clear()`로 재사용.
- `sb.Append(int)`는 박싱 없이 숫자를 붙임. `sb.AppendFormat`은 `string.Format`처럼 박싱이 생길 수 있음.
- 조각이 2~4개뿐인 한 줄 연결은 `+`가 더 단순하고 비용도 비슷함. `StringBuilder`는 반복 연결에 쓰는 도구.
1. TextMeshPro의 `SetText` (Unity UI에서 추천)
- TextMeshPro는 숫자를 문자열로 만들지 않고 내부 버퍼에 바로 써 주는 오버로드를 제공.

```csharp
tmp.SetText("점수: {0}", score);          // 할당 없음
tmp.SetText("시간 {0:1}초", time);        // {0:1} = 소수점 1자리
tmp.SetText(sb);                          // StringBuilder 내용을 직접 전달
```

- `tmp.text = ...`에 문자열을 넣는 것보다 할당이 훨씬 적음.
1. 자주 쓰는 문자열 캐싱

```csharp
// 0~999 숫자 문자열을 미리 만들어 두기
static readonly string[] numberStrings = Enumerable.Range(0, 1000)
    .Select(n => n.ToString()).ToArray();

ammoText.text = numberStrings[ammo];      // 할당 없음
```

- `"점수: "` 같은 고정 문자열이나 애니메이터 파라미터 이름도 필드·상수로 두고, 애니메이터는 `Animator.StringToHash`로 미리 해시를 만들어 씀.
1. `Span<char>`와 `TryFormat` 
- .NET Core 2.1 이상, Unity 2021.2 이상(.NET Standard 2.1)에서는 숫자를 문자열 객체 없이 `char` 버퍼에 쓸 수 있음.

```csharp
Span<char> buf = stackalloc char[16];
if (score.TryFormat(buf, out int written))
{
    ReadOnlySpan<char> digits = buf.Slice(0, written);  // 아직 할당 없음
}
```

- 최종적으로 UI에 넣으려면 문자열이 필요하지만, 중간 가공을 할당 없이 처리할 수 있음. 더 편하게 쓰고 싶다면 ZString(Cysharp) 같은 무할당 문자열 라이브러리도 Unity에서 많이 씀.
1. 비교는 새 문자열 없이

```csharp
if (other.tag == "Enemy")                 // ❌ tag 문자열 할당
if (other.CompareTag("Enemy"))            // ✅ 할당 없음

if (a.ToLower() == b.ToLower())           // ❌ 문자열 2개 할당
if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase))  // ✅ 할당 없음
```

1. `Debug.Log` 정리
- 빌드에서 로그가 필요 없다면 조건부 래퍼를 만들어 호출 자체를 제거함.

```csharp
public static class Log
{
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public static void Info(string msg) => Debug.Log(msg);
}
Log.Info("적 생성: " + enemy.name);   // 에디터가 아닌 빌드에서는 문자열 연결까지 통째로 제거됨
```

- `[Conditional]`은 인수 계산까지 제거하므로, `"적 생성: " + enemy.name` 연결 비용도 사라짐.
- `Debug.unityLogger.logEnabled = false`는 로그 출력만 끄고 문자열은 여전히 만들어지므로 효과가 다름.