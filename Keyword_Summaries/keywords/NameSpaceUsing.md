# [네임스페이스 - using 지시](../KeywordsList.md)

<img src="../Images/image196.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 네임스페이스를 가져와 타입을 짧은 이름으로 쓰게 하는 선언 |
| **위치** | 파일 맨 위, 또는 namespace 블록 맨 앞 |
| **적용 범위** | 해당 파일 (namespace 블록 안이면 그 블록) |
| **실체** | 이름 검색 경로 추가 (컴파일 시점에만 사용) |
| **하위 네임스페이스** | 자동으로 포함되지 않음 → 각각 using |
| **DLL 참조** | 별개 (패키지·asmdef 참조가 먼저 필요) |
| **확장 메서드** | 해당 네임스페이스를 using해야 보임 |
| **성능 영향** | 없음 |
| **변형** | `using static`, 별칭, `global using`(C# 10), 모든 타입 별칭(C# 12) |
| **관련 에러** | CS0246 (못 찾음), CS0104 (모호함), CS0105 (중복 경고) |

## 정의

- 파일 맨 위에 적어서 특정 네임스페이스를 가져오는 선언
- 가져온 네임스페이스 안의 타입은 전체 이름 없이 짧은 이름만으로 쓸 수 있음

```csharp
using System.Collections.Generic;

var list = new List<int>();
// using이 없으면 → new System.Collections.Generic.List<int>();
```

- 컴파일러에게 "이름을 찾을 때 이 네임스페이스도 살펴봐"라고 검색 경로를 추가하는 것

## 특징

#### 위치: 파일 맨 위

```csharp
using System;              // ✓ 파일 맨 위
using UnityEngine;

namespace MyGame
{
    using MyGame.Combat;   // ✓ namespace 블록의 맨 앞도 가능 (그 블록에만 적용)

    public class Player : MonoBehaviour { }
}
```

- 클래스나 메서드 안에는 둘 수 없음.
- 다른 선언보다 앞에 와야 함.

#### 적용 범위: 그 파일 안에서만

- `A.cs`에 적은 using은 `B.cs`에 영향을 주지 않음.
- 그래서 파일마다 필요한 using을 각각 적음. 예외는 C# 10의 `global using`.

#### 하위 네임스페이스는 따로 가져와야 함

```csharp
using System;
var list = new List<int>();   // ❌ CS0246: 'List<>'를 찾을 수 없음
// List는 System이 아니라 System.Collections.Generic에 있음
```

- `using System;`이 `System.Collections.Generic`, `System.IO`, `System.Linq`까지 가져오지는 않음. 점으로 이어진 이름은 각각 별개의 네임스페이스.

#### using은 "이름"만, 참조(DLL)는 별개

```csharp
using Newtonsoft.Json;   // 패키지(DLL)가 프로젝트에 없으면 → CS0246
```

- using은 이미 참조된 어셈블리 안에서 이름을 찾는 방법을 정할 뿐.
- 라이브러리를 쓰려면 먼저 NuGet/패키지 설치, Unity의 asmdef 참조 추가가 필요.

#### 확장 메서드는 using이 있어야 보임

```csharp
using System.Linq;
int max = scores.Max();   // Max는 System.Linq의 확장 메서드
```

- using이 없으면 `'int[]'에 'Max'에 대한 정의가 없습니다`라는 에러가 남. 확장 메서드를 담은 static 클래스의 네임스페이스를 가져와야 그 메서드가 보임.

#### 실행 성능과 무관

- using 지시문은 컴파일할 때 이름을 해석하는 데만 쓰임. 쓰지 않는 using이 많아도 실행 속도나 빌드 결과에는 영향이 없음. 다만 코드가 지저분해지므로 IDE의 "사용하지 않는 using 제거" 기능으로 정리하는 것이 좋음.

## 기능

| 형태 | 예 | 하는 일 | 버전 |
| --- | --- | --- | --- |
| **기본 using** | `using System.IO;` | 네임스페이스의 타입을 이름만으로 | C# 1 |
| **using static** | `using static UnityEngine.Mathf;` | 클래스의 정적 멤버를 클래스 이름 없이: `Clamp01(x)` | C# 6 |
| **별칭(alias)** | `using Random = UnityEngine.Random;` | 타입이나 네임스페이스에 다른 이름 부여 | C# 1 |
| **global using** | `global using System.Linq;` | 프로젝트의 모든 파일에 적용 | C# 10 |
| **모든 타입 별칭** | `using Point = (int X, int Y);` | 튜플, 배열 등 어떤 타입이든 별칭 가능 | C# 12 |

```csharp
// using static: 정적 멤버를 짧게
using static UnityEngine.Mathf;
float t = Clamp01(SmoothStep(0, 1, x));   // Mathf.Clamp01(Mathf.SmoothStep(...))

// 별칭: 오른쪽은 전체 이름으로 써야 함 (같은 파일의 다른 using은 적용되지 않음)
using Vec = UnityEngine.Vector3;
using IntMap = System.Collections.Generic.Dictionary<int, int>;
```