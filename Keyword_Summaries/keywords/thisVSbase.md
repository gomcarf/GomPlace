# [this vs base](../KeywordsList.md)

<img src="../Images/image191.png" width=600></img>

| 항목 | `this` | `base` |
| --- | --- | --- |
| 정의 | 현재 인스턴스 자기 자신 | 바로 위 부모 클래스의 멤버 |
| 대표 용도 | 필드/매개변수 이름 구분 | override에서 부모 기능 재사용 |
| 생성자 연결 | `: this(...)` 같은 클래스의 다른 생성자 | `: base(...)` 부모 생성자 |
| 그 밖의 용도 | 자신 전달, 메서드 체이닝, 인덱서 선언, 확장 메서드 | 부모 속성·인덱서 접근, `new`로 숨긴 멤버 호출 |
| 호출 방식 | 가상 호출 (override 버전) | 비가상 호출 (항상 부모 버전) |
| static에서 사용 | 불가 | 불가 |
| 생성자 규칙 | `this(...)`와 `base(...)` 중 하나만 사용 가능 | 생략하면 `base()` 자동 호출 |
| 주의 | override 안에서 `this.F()` 호출 시 무한 재귀 | `base.base` 불가, 부모 생성자에서 virtual 호출 위험 |
| Unity 팁 | — | 부모 `Start`를 `protected virtual`로 만들고 자식에서 `base.Start()` 호출 |

## 정의

- 둘 다 인스턴스 멤버(생성자, 인스턴스 메서드, 속성, 인덱서) 안에서만 쓸 수 있음.
- `this`: 현재 인스턴스 자기 자신을 가리키는 키워드
- `base`: 현재 클래스가 상속받은 바로 위 부모 클래스의 멤버에 접근하는 키워드

```csharp
class Monster
{
    protected int hp;
    public virtual void Attack() => Console.WriteLine("기본 공격");
}

class Boss : Monster
{
    public override void Attack()
    {
        base.Attack();                 // 부모(Monster)의 Attack 실행
        Console.WriteLine("광역 공격"); // 그 뒤에 추가 동작
    }
}
```

## this의 기능

1. 필드와 매개변수 이름 구분
    - 이름이 같을 때 `this.`가 붙은 쪽이 필드.

```csharp
public Player(string name, int hp)
{
    this.name = name;
    this.hp = hp;
}
```

1. 생성자 연결 `: this(...)`
    - 같은 클래스의 다른 생성자를 먼저 호출해서 중복 코드를 줄임.

```csharp
public Player() : this("무명", 100) { }
public Player(string name) : this(name, 100) { }
public Player(string name, int hp) { this.name = name; this.hp = hp; }
```

1. 자기 자신을 인수로 전달

```csharp
GameManager.Instance.Register(this);
```

1. 메서드 체이닝 (Fluent 패턴)

```csharp
public Builder SetHp(int v) { hp = v; return this; }
new Builder().SetHp(100).SetName("A");
```

1. 인덱서 선언

```csharp
public Item this[int index] => items[index];
```

1. 확장 메서드의 첫 번째 매개변수
    - 여기서 `this`는 "현재 인스턴스"가 아니라 확장할 형식을 표시하는 한정자.

```csharp
public static bool IsEmpty(this string s) => s.Length == 0;
"abc".IsEmpty();
```

## base의 기능

1. 부모 메서드 호출
    - override한 메서드에서 부모의 동작을 유지하고 기능을 추가할 때 사용.
2. 부모 생성자 호출 `: base(...)`

```csharp
class Monster
{
    protected int hp;
    public Monster(int hp) { this.hp = hp; }
}
class Boss : Monster
{
    public Boss() : base(5000) { }   // 부모 생성자에 5000 전달
}
```

1. 부모의 속성·인덱서 접근
    - `base.Name`, `base[i]`처럼 쓸 수 있음.
2. 가상 호출이 아님
    - 일반 호출은 실제 객체의 override 버전을 찾아 실행(가상 호출). 하지만 `base.F()`는 항상 부모에 구현된 버전을 직접 호출함. 그래서 override 안에서 `base.F()`를 불러도 무한 재귀가 일어나지 않음.
    - 반대로 override 안에서 `this.F()`나 `F()`를 부르면 자기 자신을 다시 호출해 무한 재귀가 됨.

## 비교

| 구분 | `this` | `base` |
| --- | --- | --- |
| 가리키는 대상 | 현재 인스턴스 | 부모 클래스의 구현 |
| 생성자 연결 | 같은 클래스의 다른 생성자 | 부모 클래스의 생성자 |
| 단독으로 값처럼 사용 | 가능 (`Register(this)`, `return this`) | 불가 (`var x = base;` 오류) |
| 호출 방식 | 가상 호출 (override 버전 실행) | 비가상 호출 (부모 버전 고정) |