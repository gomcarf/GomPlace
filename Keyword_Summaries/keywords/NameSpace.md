# [네임스페이스](../KeywordsList.md)

<img src="../Images/image194.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **정의** | 타입들을 묶는 이름 공간 |
| **목적** | 이름 충돌 방지, 코드 구조화, 소속 표현 |
| **선언** | `namespace A.B { }`, `namespace A.B;` (C# 10) |
| **전체 이름** | `네임스페이스.타입` (예: `MyGame.Combat.Weapon`) |
| **포함 가능** | class, struct, interface, enum, delegate, record, 하위 namespace |
| **포함 불가** | 메서드, 필드, 속성 (직접은 불가) |
| **접근 제한자** | 없음 (타입의 `public`/`internal`이 결정) |
| **여러 파일** | 같은 이름으로 선언하면 하나로 합쳐짐 |
| **어셈블리와 관계** | 별개 (논리 vs 물리) |
| **생략하면** | 전역 네임스페이스에 속함 |
| **사용** | `using`, `using static`, 별칭, `global using`, `global::` |
| **이름 규칙** | `회사.제품.기능`, PascalCase, 폴더 구조와 일치 |

## 정의

- 클래스, 구조체, 인터페이스, enum, 델리게이트 같은 타입들을 묶어 두는 이름 공간
- 파일을 정리하는 폴더와 비슷한 역할
- 서로 다른 네임스페이스에 있으면 같은 이름의 타입도 함께 존재할 수 있음
- 코드가 커져도 관련된 타입끼리 논리적으로 정리할 수 있음

```csharp
namespace MyGame.Combat
{
    public class Weapon { }
}
```

## 특징

#### 이름 충돌 방지

```csharp
MyGame.Combat.Item   ≠   MyGame.Shop.Item
UnityEngine.Random   ≠   System.Random
```

- 이름이 같아도 소속 네임스페이스가 다르면 완전히 다른 타입. 내 코드의 `Item`이 외부 라이브러리의 `Item`과 부딪히지 않음.

#### 점(.)으로 계층 표현

```csharp
namespace MyGame.Combat.Skills { }
// MyGame → Combat → Skills 의 계층
```

- 보통 폴더 구조와 맞춤. 예: Scripts/Combat/Skills/Fireball.cs → `namespace MyGame.Combat.Skills`

#### 두 가지 선언 형태

```csharp
// ① 블록 형태 (모든 버전)
namespace MyGame.Combat
{
    public class Weapon { }
}

// ② 파일 범위 네임스페이스 (C# 10+) — 파일 전체에 적용, 들여쓰기 한 단계 절약
namespace MyGame.Combat;

public class Weapon { }
```

- 파일 범위 형태는 파일당 하나만 쓸 수 있고, 블록 형태와 섞을 수 없음. Unity(C# 9)에서는 블록 형태만 쓸 수 있음.

#### 담을 수 있는 것은 타입과 하위 네임스페이스뿐

```csharp
namespace MyGame
{
    public class Player { }        // ✓ 타입
    namespace Combat { }           // ✓ 하위 네임스페이스
    int score;                     // ✗ 필드는 직접 못 둠
    void Log() { }                 // ✗ 메서드도 직접 못 둠
}
```

#### 접근 제한자가 없음

- 네임스페이스 자체에는 `public`/`private`을 붙일 수 없음.
- 외부에서 쓸 수 있는지는 그 안의 타입에 붙인 접근 제한자(`public`, `internal`)가 결정함.

#### 여러 파일에 나눠 선언 가능

- `Weapon.cs`와 `Armor.cs`에서 각각 `namespace MyGame.Combat`을 선언하면 하나의 네임스페이스로 합쳐짐.

#### 어셈블리(DLL)와는 별개

- 네임스페이스 : 코드의 논리적 묶음 (이름 정리용)
- 어셈블리 : 빌드 결과물의 물리적 묶음 (DLL, EXE)
- 한 DLL 안에 여러 네임스페이스가 있을 수 있고, 한 네임스페이스가 여러 DLL에 나뉘어 있을 수도 있음.

## 기능 : using 지시문

- 파일 맨 위에 `using`을 적으면, 그 파일에서 해당 네임스페이스의 타입을 짧은 이름으로 쓸 수 있음.

```csharp
using System.Collections.Generic;
using MyGame.Combat;

var list = new List<int>();                // System.Collections.Generic.List<int>
var w1 = new Weapon();                     // using 덕분에 짧게
var w2 = new MyGame.Combat.Weapon();       // using 없이 쓰려면 전체 이름
```

| 형태 | 예 | 의미 |
| --- | --- | --- |
| **using** | `using UnityEngine;` | 네임스페이스의 타입을 이름만으로 사용 |
| **using static** (C# 6) | `using static UnityEngine.Mathf;` | 정적 멤버를 클래스 이름 없이: `Clamp01(v)` |
| **별칭(alias)** | `using Random = UnityEngine.Random;` | 타입이나 네임스페이스에 다른 이름 붙이기 |
| **global using** (C# 10) | `global using System.Linq;` | 프로젝트의 모든 파일에 적용 |
| **global::** | `global::System.Math.Max(1, 2)` | 전역 네임스페이스부터 찾기 (이름이 가려질 때) |
- using 지시문과 별칭은 파일 맨 위(또는 네임스페이스 블록 맨 앞)에 둬야 함.