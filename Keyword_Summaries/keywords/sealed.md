# [sealed](../KeywordsList.md)

<img src="../Images/image198.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| **의미** | "여기서 끝": 상속 또는 재정의를 봉인 |
| **sealed 클래스** | 상속 불가 (CS0509), 자신은 상속·구현 가능 |
| **sealed override** | 해당 멤버의 추가 재정의 불가 (CS0239) |
| **사용 조건** | 메서드는 반드시 `override`와 함께 |
| **함께 못 씀** | `abstract sealed` (CS0418) |
| **암묵적 sealed** | struct, enum, (static class) |
| **목적** | 설계 의도 표현, 핵심 동작 보호, 약간의 성능 이점 |
| **성능** | 가상 호출 제거(devirtualization), 인라이닝, 빠른 타입 검사 |
| **변경 비용** | 풀기는 쉬움, 나중에 붙이기는 어려움 |
| **대표 예** | `string`, `StringBuilder`, sealed record |

## 정의

- 여기서 끝"이라는 뜻의 한정자. 붙이는 위치에 따라 두 가지로 쓰임.

| 위치 | 의미 |
| --- | --- |
| 클래스에 붙이면 | 그 클래스를 더 이상 상속할 수 없음 |
| override 메서드·속성에 붙이면 | 자식 클래스가 그 멤버를 더 이상 재정의할 수 없음 |

```csharp
public sealed class Boss : Enemy { }        // Boss를 상속하는 클래스는 만들 수 없음

public class Flyer : Enemy
{
    public sealed override void Move() { }  // Flyer의 자식은 Move를 다시 override할 수 없음
}
```

## 특징

#### **sealed 클래스: 상속 금지**

```csharp
public sealed class Boss : Enemy
{
    public override void Attack() { }   // Boss 자신은 부모 멤버를 override할 수 있음
}

class FinalBoss : Boss { }   // ❌ CS0509: 봉인된 형식 'Boss'에서 파생될 수 없음
```

- sealed 클래스도 다른 클래스를 상속하거나 인터페이스를 구현하는 것은 자유로움. "내 아래로 자식이 없다"는 뜻일 뿐.
- 클래스 계층의 마지막 잎(leaf)이 됨.

#### **sealed override: 재정의 사슬 끊기**

```csharp
class Enemy { public virtual void Move() { } public virtual void Attack() { } }

class Flyer : Enemy
{
    public sealed override void Move() { Fly(); }   // 여기서 Move의 재정의를 봉인
}

class Bat : Flyer
{
    public override void Move() { }     // ❌ CS0239: 봉인된 멤버는 재정의할 수 없음
    public override void Attack() { }   // ✓ 다른 virtual 멤버는 여전히 override 가능
}
```

- 클래스 상속은 허용하되, 특정 동작만 고정하고 싶을 때 사용.
- `sealed`는 `override`와 함께만 쓸 수 있음. 처음 선언하는 `virtual` 메서드에는 붙일 수 없음. 재정의를 막고 싶다면 처음부터 `virtual`을 붙이지 않으면 되기 때문.

#### **자동으로 sealed인 것들**

| **대상** | **설명** |
| --- | --- |
| `struct` | 항상 암묵적으로 sealed (구조체는 상속 불가) |
| `enum` | 항상 sealed |
| `static class` | IL에서는 `abstract sealed`로 표현됨 (상속도 생성도 불가) |
| `string`, `StringBuilder` | .NET 라이브러리에서 sealed로 선언된 대표 예 |

#### **abstract와 함께 쓸 수 없음**

```csharp
abstract sealed class A { }   // ❌ CS0418: abstract는 "상속해서 완성해라", sealed는 "상속 금지" → 모순
```

## 기능

#### 설계 의도를 코드로 표현

> "상속을 위해 설계하고 문서화하라. 그렇지 않다면 상속을 금지하라."
> 
- 상속을 고려하지 않고 만든 클래스를 누군가 상속해서 내부 동작에 의존하면, 부모를 조금만 고쳐도 자식이 깨질 수 있음(취약한 기반 클래스 문제).
- `sealed`는 "이 클래스는 확장용이 아니다"라는 의도를 컴파일러가 강제하게 함.

#### 핵심 동작 보장

검증, 보안 검사, 불변 객체처럼 자식이 바꿔치기하면 안 되는 로직을 보호.

- 예: `string`이 sealed가 아니라면 누군가 자식 클래스로 불변성을 깨뜨릴 수 있음.
- 예: 결제 금액 검증 메서드를 `sealed override`로 고정.

#### 성능 이점 (작지만 공짜)

- 가상 호출 → 직접 호출 : sealed 클래스의 메서드는 더 이상 재정의될 수 없으므로, JIT가 가상 호출을 직접 호출로 바꾸고(devirtualization) 인라이닝까지 할 수 있음.
- 타입 검사가 빨라짐 : `obj is Boss`나 `(Boss)obj`에서 자식 클래스 가능성을 확인할 필요가 없어 검사가 단순해짐.
- 효과는 대부분 작음. 자주 호출되는 경로에서만 의미가 있음.

#### 유지보수의 비대칭성

| 변경 | 영향 |
| --- | --- |
| sealed → 일반 클래스로 **풀기** | 기존 코드가 깨지지 않음 (안전) |
| 일반 클래스 → sealed로 **봉인하기** | 이미 상속한 코드가 전부 깨짐 (위험) |
- 그래서 라이브러리나 공용 코드에서는 처음에 sealed로 시작하고, 필요할 때 푸는 전략이 안전.