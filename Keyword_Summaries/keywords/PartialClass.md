# [partial class](../KeywordsList.md)

<img src="../Images/image200.png" width=600></img>

| 항목 | 내용 |
| --- | --- |
| 정의 | 하나의 형식을 여러 파일로 나눠 작성하고, 컴파일할 때 하나로 합침 |
| 도입 버전 | C# 2.0 (partial 메서드 3.0, 확장 9, 속성 13, 생성자·이벤트 14) |
| 사용 대상 | class, struct, interface, record (enum, delegate 불가) |
| 필수 규칙 | 모든 조각에 `partial`, 같은 네임스페이스·프로젝트, 같은 접근 제한자 |
| 수식어 | `abstract` / `sealed`는 한 조각에만 있어도 전체에 적용 |
| 상속·인터페이스 | 부모는 같아야 함, 인터페이스·특성은 합집합 |
| 멤버 공유 | private을 포함한 모든 멤버를 조각끼리 공유 |
| 주 용도 | 자동 생성 코드 분리 (Designer.cs, XAML, 소스 생성기) |
| partial 메서드 | 선언과 구현 분리, void·접근 제한자 없음 → 구현이 없으면 호출 제거 |
| 성능 | 영향 없음 (컴파일 후 일반 클래스와 같음) |
| 주의 ① | 다른 프로젝트·DLL의 클래스는 확장 불가 → 확장 메서드·상속 |
| 주의 ② | 거대 클래스의 해결책이 아님 → 책임별로 클래스 분리 |
| Unity | 클래스명과 같은 파일 필요, C# 9까지만 지원 |

## 정의

- 하나의 클래스 정의를 여러 파일(또는 한 파일 안의 여러 블록)로 나눠 작성할 수 있음
- 컴파일러는 컴파일할 때 이 조각들을 하나의 형식으로 합침.

```csharp
// Player.Move.cs
public partial class Player
{
    private float speed = 5f;
    public void Move() { /* speed 사용 */ }
}

// Player.Combat.cs
public partial class Player
{
    private int hp = 100;
    public void Attack() { Move(); }   // 다른 파일의 메서드도 바로 호출 가능
}
```

- 컴파일이 끝나면 speed, hp, Move(), Attack()을 모두 가진 Player 클래스 하나가 됨. 실행할 때는 일반 클래스와 차이가 없고, 성능에도 영향이 없음.

## 사용 가능 대상

- 형식 : `class`, `struct`, `interface`, `record`
- 멤버 : 메서드(C# 3.0, 확장 C# 9), 속성·인덱서(C# 13), 이벤트·생성자(C# 14)
- `enum`과 `delegate`에는 쓸 수 없음.

## 특징

1. 모든 조각에 `partial`을 붙여야 함
    - 한 조각이라도 빠지면 "이미 정의된 형식"이라는 컴파일 오류 발생.
    - `partial`은 `class` / `struct` / `interface` / `record` 키워드 바로 앞에 써야 함.
2. 같은 네임스페이스, 같은 어셈블리(프로젝트)
    - 조각들은 같은 프로젝트 안에 있어야 함.
    - 다른 프로젝트나 DLL에 있는 클래스에 조각을 덧붙일 수는 없음.
3. 접근 제한자는 일치해야 함
    - 한 조각이 `public`이면 다른 조각도 `public`이어야 함(생략도 허용되지만 서로 충돌하면 오류).
4. 수식어는 전체에 적용
    - 한 조각에만 `abstract`나 `sealed`를 붙여도 클래스 전체가 abstract/sealed가 됨.
5. 상속·인터페이스·특성은 합쳐짐
    - 부모 클래스는 한 조각에만 써도 되고, 여러 조각에 쓰면 같은 부모여야 함.
    - 인터페이스와 특성(attribute)은 합집합이 됨.

```csharp
partial class Enemy : IDamageable { }
partial class Enemy : IMovable { }
// 결과: class Enemy : IDamageable, IMovable
```

1. **멤버는 모두 공유**
    - `private` 필드도 다른 파일에서 그대로 쓸 수 있음.
    - 어디까지나 하나의 클래스이기 때문입니다. 대신 같은 이름의 멤버를 두 조각에 선언하면 중복 정의 오류 발생.
2. **제네릭은 형식 매개변수 이름이 같아야 함**

```csharp
partial class Pool<T> where T : class { }
partial class Pool<T> { }   // 제약 조건은 한쪽에만 써도 됨
```

## 기능

1. 자동 생성 코드와 직접 작성한 코드 분리 (가장 대표적인 용도)
    - 도구가 만든 코드는 다시 생성될 때마다 덮어써짐. 그 파일에 직접 코드를 쓰면 사라지므로, `partial`로 파일을 나눠 서로 간섭하지 않게 함.
        - WinForms: `Form1.cs`(내 코드) + `Form1.Designer.cs`(디자이너가 생성)
        - WPF / MAUI: XAML에서 생성된 코드 + 코드 비하인드
        - Entity Framework: 데이터베이스에서 생성된 모델 클래스
        - 소스 생성기(Source Generator): CommunityToolkit.Mvvm의 `[ObservableProperty]`, `[GeneratedRegex]` 등은 클래스가 `partial`이어야 동작.
2. 큰 클래스를 역할별 파일로 정리
    - `Player.Move.cs`, `Player.Combat.cs`, `Player.Inventory.cs`처럼 기능별로 나누면 파일을 찾기 쉬움.
    - Visual Studio는 `Player.*.cs` 형식의 파일을 탐색기에서 묶어서 보여 주지 않으므로 이름 규칙을 일정하게 정하는 것이 좋음.
3. 중첩 클래스 분리
    - 바깥 클래스도 `partial`이면 안쪽 클래스를 다른 파일에 둘 수 있음.
4. 팀 작업 시 충돌 감소
    - 여러 사람이 같은 클래스의 다른 부분을 수정할 때 Git 병합 충돌이 줄어듦.