// Assets/Editor/SpriteAnimationEventWindow.cs
// 메뉴: Jobs > Sprite Animation Event Window  (단축키 Ctrl+Shift+F10, 도킹되지 않는 독립 창)
//
// 2D 스프라이트 애니메이션 클립(.anim)의 애니메이션 이벤트를 별도 창에서 편집합니다.
//  - 클립 지정: Project 창에서 애니메이션 클립(.anim)을 선택하면 자동 로드
//    (FBX 안의 읽기 전용 클립은 제외 — FBX용 Animation Event Window를 사용)
//  - 상단: 클립 이름(클릭 = Project에서 위치 표시), Apply / Revert
//  - 중앙: 스프라이트 프리뷰 (드래그 = 이동, 휠 = 확대/축소, 더블클릭 = 화면 맞춤)
//  - 타임라인: 눈금자 클릭·드래그 = 스크럽, 빈 곳 클릭 = 재생 헤드 이동 + 선택 해제,
//              빈 곳 드래그 = 박스 선택, 마커 드래그 = 선택된 이벤트 함께 이동,
//              더블클릭 = 이벤트 추가, 우클릭 = 컨텍스트 메뉴, 초록 점 = 스프라이트가 바뀌는 지점
//  - 하단: 이벤트 목록 + 선택한 이벤트의 값 입력 (여러 개 선택 시 한꺼번에 수정)
//
// 선택: 클릭 = 단일 선택, Ctrl(맥 Cmd)+클릭 = 추가/해제, Shift+클릭 = 범위 선택,
//       Ctrl+A = 모두 선택, Esc = 선택 해제
// 편집: Ctrl+C 복사, Ctrl+X 잘라내기, Ctrl+V 재생 헤드 위치에 붙여넣기, Ctrl+D 복제,
//       Delete 선택 삭제, Ctrl+Z 되돌리기, Ctrl+S Apply (이 창에 포커스가 있을 때만)
// 기타: Space 재생/정지, ←/→ 한 프레임 이동, K 재생 헤드 위치에 이벤트 추가,
//       Alt+드래그 = 프레임 스냅 해제
// 새 이벤트는 직전에 추가한 이벤트의 값(Function, Object, Float, Int, String)으로 채워짐
//
// Unity 2021.3 이상 기준 (EditorWindow.hasUnsavedChanges 사용)

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public class SpriteAnimationEventWindow : EditorWindow
{
    // ───────────────────────── 데이터 ─────────────────────────

    [Serializable]
    private class EventData
    {
        // 편집기 안에서는 0~1 정규화 시간으로 다룸 (저장할 때 클립 길이를 곱해 초로 변환)
        public float time;
        public string functionName = "";
        public float floatParameter;
        public int intParameter;
        public string stringParameter = "";
        public Object objectReferenceParameter;
        public bool bSelected; // 편집기 선택 상태 (클립에는 저장되지 않음)

        // 클립의 AnimationEvent(초 단위) → 편집용 EventData(정규화)
        public static EventData From(AnimationEvent e, float length) => new EventData
        {
            time = length > 0f ? Mathf.Clamp01(e.time / length) : 0f,
            functionName = e.functionName ?? "",
            floatParameter = e.floatParameter,
            intParameter = e.intParameter,
            stringParameter = e.stringParameter ?? "",
            objectReferenceParameter = e.objectReferenceParameter
        };

        // 편집용 EventData(정규화) → 클립에 저장할 AnimationEvent(초 단위)
        public AnimationEvent ToEvent(float length) => new AnimationEvent
        {
            time = time * length,
            functionName = functionName,
            floatParameter = floatParameter,
            intParameter = intParameter,
            stringParameter = stringParameter,
            objectReferenceParameter = objectReferenceParameter
        };

        public EventData Clone() => (EventData)MemberwiseClone();
    }

    // 스프라이트 키프레임 하나 (time은 초)
    private struct SpriteKey
    {
        public float time;
        public Sprite sprite;
    }

    // 복사한 이벤트: 첫 이벤트 기준 시간 간격(초)과 함께 보관
    // static이므로 다른 클립으로 바꿔도 붙여넣을 수 있음 (스크립트 재컴파일 시 초기화)
    private static readonly List<(EventData data, float offsetSec)> clipboard = new List<(EventData, float)>();

    private const float RulerHeight = 18f;
    private const float TimelineHeight = 70f;
    private const float TimelinePad = 12f;

    // 하단 이벤트 설정 패널 높이: 제목 + 입력 7줄(Time, 정보, Function, Object, Float, Int, String)
    // + 버튼 1줄 = 9줄 분량과 helpBox 여백을 더해 스크롤 없이 모두 보이도록 계산
    private const int InspectorRows = 9;
    private static float BottomHeight =>
        (EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing) * InspectorRows + 34f;

    // %=Ctrl(맥은 Cmd), #=Shift, F9 → Ctrl+Shift+F9
    [MenuItem("Jobs/Sprite Animation Event Window %#F9", priority = 1)]
    private static void Open()
    {
        // 이미 열린 창이 있으면 그 창을 앞으로 가져옴 (중복 생성 방지)
        SpriteAnimationEventWindow[] existing = Resources.FindObjectsOfTypeAll<SpriteAnimationEventWindow>();
        SpriteAnimationEventWindow w;
        if (existing.Length > 0)
        {
            w = existing[0];
            w.Focus();
        }
        else
        {
            w = CreateInstance<SpriteAnimationEventWindow>();
            w.titleContent = new GUIContent("Sprite Animation Event Window");
            w.minSize = new Vector2(520, 560);

            // 화면 중앙 부근에 배치
            Rect main = EditorGUIUtility.GetMainWindowPosition();
            Vector2 size = new Vector2(900, 720);
            w.position = new Rect(main.center - size * 0.5f, size);

            // ShowUtility: 탭으로 도킹되지 않는 독립(플로팅) 창으로 띄움
            w.ShowUtility();
        }

        w.TryLoadFromSelection();
    }

    // 직렬화 상태 (도메인 리로드 / Undo 대상)
    [SerializeField] private AnimationClip editClip;   // 편집 중인 클립
    [SerializeField] private List<EventData> events = new List<EventData>();
    [SerializeField] private int selected = -1; // 기준(주) 선택 이벤트 — 인스펙터에 값이 표시됨
    [SerializeField] private bool bDirty;
    [SerializeField] private float normTime;
    [SerializeField] private bool bSnapToFrame = true;
    [SerializeField] private bool bLoop = true;
    [SerializeField] private float speed = 1f;

    // 프리뷰
    private SpriteKey[] spriteKeys = Array.Empty<SpriteKey>(); // 현재 클립의 스프라이트 키 (시간순)
    private Rect spriteBounds;                                // 모든 프레임을 감싸는 영역 (월드 단위, 피벗 기준)
    private int spriteTrackCount;                             // 클립에 있는 스프라이트 트랙 수
    private string spriteTrackPath;                           // 프리뷰에 표시 중인 트랙의 경로
    private Vector2 pan;
    private float zoom = 1f;

    // 재생
    private bool bPlaying;
    private double lastUpdate;

    // 타임라인 입력
    private enum DragMode { None, Scrub, Event, Box }
    private DragMode drag;
    private bool bDragMoved;
    private float dragStartTime;                                               // 드래그 시작 지점 (정규화, 스냅 전)
    private readonly Dictionary<EventData, float> dragOrigin = new Dictionary<EventData, float>(); // 이동 전 시간
    private int pendingSelectOnly = -1;                                        // 이미 선택된 마커를 클릭만 하고 놓으면 단독 선택
    private Vector2 boxStart, boxEnd;
    private readonly HashSet<EventData> boxBase = new HashSet<EventData>();    // 박스 선택 전에 유지할 선택 (Ctrl/Shift)

    private Vector2 listScroll, inspectorScroll;
    private GUIStyle listItemStyle;
    private GUIStyle rightMiniLabelStyle; // 오른쪽 정렬 라벨 (프리뷰 오른쪽 위 클립 정보·트랙 안내용)

    // 새 이벤트 기본값: 가장 최근에 '추가'한 이벤트 (그 이벤트에 나중에 입력한 값까지 그대로 따라옴)
    private EventData lastAddedEvent;
    // 재컴파일(도메인 리로드) 후에도 기본값이 남도록 OnDisable에서 복사해 두는 값
    [SerializeField] private EventData lastAddedSnapshot;
    [SerializeField] private bool bHasLastAdded;

    // ───────────────────────── 라이프사이클 ─────────────────────────

    private void OnEnable()
    {
        saveChangesMessage = "적용되지 않은 애니메이션 이벤트 변경사항이 있습니다. 저장할까요?";
        EditorApplication.update += OnEditorUpdate;
        Undo.undoRedoPerformed += OnUndoRedo;

        // 재컴파일 후: 현재 클립을 다시 읽음 (적용 전 편집 내용은 유지)
        if (editClip != null)
            LoadCurrentClip(bKeepEvents: bDirty);

        SetDirtyFlag(bDirty);
        if (bHasLastAdded && lastAddedEvent == null)
            lastAddedEvent = lastAddedSnapshot;
    }

    private void OnDisable()
    {
        EditorApplication.update -= OnEditorUpdate;
        Undo.undoRedoPerformed -= OnUndoRedo;
        Undo.ClearUndo(this); // 창(DontSave 오브젝트)이 사라진 뒤 Undo 기록에 남아 있지 않도록
        if (lastAddedEvent != null) { lastAddedSnapshot = lastAddedEvent.Clone(); bHasLastAdded = true; }
    }

    public override void SaveChanges()
    {
        Apply(bReload: false); // 창이 닫히는 중이므로 다시 읽지 않음
        base.SaveChanges();
    }

    private void OnProjectChange()
    {
        // Animation 창 등 외부에서 클립이 바뀌면 다시 읽음 (편집 중이면 유지)
        if (bDirty || drag != DragMode.None)
            return;

        if (editClip == null)
        {
            // 편집하던 클립이 삭제된 경우 화면 비우기
            if (events.Count > 0 || spriteKeys.Length > 0)
            {
                events.Clear();
                spriteKeys = Array.Empty<SpriteKey>();
                selected = -1;
                Repaint();
            }
            return;
        }
        LoadCurrentClip(bKeepSelection: true);
    }

    // Project 창에서 선택이 바뀌면 클립을 자동으로 불러옴
    private void OnSelectionChange()
    {
        if (TryLoadFromSelection())
            Repaint();
    }

    // 선택 항목이 편집 가능한 애니메이션 클립이면 불러옴
    private bool TryLoadFromSelection()
    {
        AnimationClip clip = Selection.activeObject as AnimationClip;
        if (clip == null || AssetDatabase.Contains(clip) == false || IsEditable(clip) == false)
            return false; // 클립이 아니면 무시
        if (clip == editClip)
            return false; // 이미 편집 중인 클립
        if (ConfirmDiscard() == false)
            return false;

        bPlaying = false;
        normTime = 0;
        editClip = clip;
        LoadCurrentClip();
        return true;
    }

    // FBX 안의 클립이나 읽기 전용 클립은 이벤트를 직접 쓸 수 없음
    private static bool IsEditable(AnimationClip clip)
    {
        if ((clip.hideFlags & HideFlags.NotEditable) != 0)
            return false;
        string path = AssetDatabase.GetAssetPath(clip);
        return string.IsNullOrEmpty(path) == false && (AssetImporter.GetAtPath(path) is ModelImporter) == false;
    }

    private void OnUndoRedo()
    {
        FixPrimary();
        hasUnsavedChanges = bDirty;
        Sample();
        Repaint();
    }

    private void OnEditorUpdate()
    {
        double now = EditorApplication.timeSinceStartup;
        float dt = (float)(now - lastUpdate);
        lastUpdate = now;

        AnimationClip clip = CurrentClip;
        if (bPlaying == false || clip == null)
            return;

        normTime += dt * speed / ClipLength(clip);
        if (normTime >= 1f)
        {
            if (bLoop)
                normTime %= 1f;
            else { normTime = 1f; bPlaying = false; }
        }
        Sample();
        Repaint();
    }

    // ───────────────────────── 로드 / 저장 ─────────────────────────

    // 현재 클립의 스프라이트 키와 이벤트를 읽음
    private void LoadCurrentClip(bool bKeepEvents = false, bool bKeepSelection = false)
    {
        LoadSpriteKeys();
        if (bKeepEvents == false)
            LoadEvents(bKeepSelection);
        Repaint();
    }

    private void LoadEvents(bool bKeepSelection = false)
    {
        // 다시 읽어도 같은 위치의 이벤트 선택은 유지 (Apply / Revert 후)
        HashSet<int> keep = bKeepSelection
            ? new HashSet<int>(Enumerable.Range(0, events.Count).Where(i => events[i].bSelected))
            : new HashSet<int>();

        AnimationClip clip = CurrentClip;
        float length = ClipLength(clip);
        AnimationEvent[] src = clip != null ? AnimationUtility.GetAnimationEvents(clip) : Array.Empty<AnimationEvent>();
        events = src.Select(e => EventData.From(e, length)).OrderBy(e => e.time).ToList();

        for (int i = 0; i < events.Count; i++) events[i].bSelected = keep.Contains(i);
        if (bKeepSelection == false)
            selected = -1;
        FixPrimary();
        SetDirtyFlag(false);
    }

    // 편집한 이벤트를 클립 에셋에 저장
    // bReload: 저장 후 다시 읽을지 여부 (창을 닫을 때는 false)
    private void Apply(bool bReload = true)
    {
        AnimationClip clip = CurrentClip;
        if (clip == null)
            return;
        if (IsEditable(clip) == false)
        {
            EditorUtility.DisplayDialog("Sprite Animation Event Window", "이 클립은 읽기 전용이라 저장할 수 없습니다.", "확인");
            return;
        }

        SortEvents();
        float length = ClipLength(clip);
        AnimationUtility.SetAnimationEvents(clip, events.Select(e => e.ToEvent(length)).ToArray());
        EditorUtility.SetDirty(clip);
        AssetDatabase.SaveAssetIfDirty(clip);   // .anim 파일에 바로 저장
        SetDirtyFlag(false);
        if (bReload)
            LoadEvents(bKeepSelection: true);
    }

    private void SetDirtyFlag(bool bValue)
    {
        bDirty = bValue;
        hasUnsavedChanges = bValue;
    }

    private bool ConfirmDiscard()
    {
        if (bDirty == false)
            return true;
        int r = EditorUtility.DisplayDialogComplex("적용되지 않은 변경사항",
            "현재 클립의 이벤트 변경사항을 저장할까요?", "적용", "취소", "버리기");
        if (r == 0) { Apply(); return true; }
        if (r == 2) { SetDirtyFlag(false); return true; }
        return false;
    }

    private AnimationClip CurrentClip => editClip;

    // 클립 길이(초). 스프라이트가 하나뿐인 클립은 길이가 0이므로 최소 한 프레임 길이로 계산
    private static float ClipLength(AnimationClip clip) =>
        clip == null ? 1f : Mathf.Max(clip.length, 1f / Mathf.Max(clip.frameRate, 1f));

    private static int TotalFrames(AnimationClip clip) =>
        clip == null ? 1 : Mathf.Max(1, Mathf.RoundToInt(ClipLength(clip) * clip.frameRate));

    // ───────────────────────── 선택 ─────────────────────────

    private int SelectedCount => events.Count(e => e.bSelected);

    private List<EventData> SelectedEvents => events.Where(e => e.bSelected).ToList();

    private bool HasPrimary => selected >= 0 && selected < events.Count && events[selected].bSelected;

    // 기준 이벤트가 선택에서 빠졌으면 남은 선택 중 첫 번째로 옮김
    private void FixPrimary()
    {
        if (HasPrimary == false)
            selected = events.FindIndex(e => e.bSelected);
    }

    private void ClearSelection()
    {
        foreach (EventData e in events) e.bSelected = false;
        selected = -1;
    }

    private void SelectOnly(int index)
    {
        ClearSelection();
        if (index < 0 || index >= events.Count)
            return;
        events[index].bSelected = true;
        selected = index;
    }

    private void ToggleSelect(int index)
    {
        EventData ev = events[index];
        ev.bSelected = ev.bSelected == false;
        if (ev.bSelected)
            selected = index;
        else
            FixPrimary();
    }

    // 기준 이벤트부터 index까지 범위 선택
    private void SelectRange(int index)
    {
        int anchor = HasPrimary ? selected : index;
        int from = Mathf.Min(anchor, index), to = Mathf.Max(anchor, index);
        for (int i = from; i <= to; i++) events[i].bSelected = true;
        selected = index;
    }

    // 클릭 한 번에 대한 공통 선택 규칙 (목록에서 사용)
    private void ClickSelect(int index, Event e)
    {
        if (e.shift)
            SelectRange(index);
        else if (EditorGUI.actionKey)
            ToggleSelect(index);
        else
            SelectOnly(index);
    }

    private void SelectAll()
    {
        foreach (EventData e in events) e.bSelected = true;
        FixPrimary();
    }

    // 선택된 이벤트 전체를 delta만큼 이동 (0~1 범위를 벗어나지 않도록 전체 이동량을 제한)
    private void MoveSelectionBy(float delta, IDictionary<EventData, float> origin = null)
    {
        List<EventData> targets = origin != null ? origin.Keys.ToList() : SelectedEvents;
        if (targets.Count == 0)
            return;

        float TimeOf(EventData e) => origin != null ? origin[e] : e.time;
        float min = targets.Min(TimeOf), max = targets.Max(TimeOf);
        delta = Mathf.Clamp(delta, -min, 1f - max);

        foreach (EventData e in targets) e.time = Mathf.Clamp01(TimeOf(e) + delta);
    }

    // ───────────────────────── 스프라이트 프리뷰 ─────────────────────────

    // 클립에서 SpriteRenderer 또는 UI Image의 Sprite 키프레임을 읽음
    // 트랙이 여러 개면(자식 오브젝트 등) 경로가 가장 짧은(루트에 가까운) 트랙을 표시
    private void LoadSpriteKeys()
    {
        spriteKeys = Array.Empty<SpriteKey>();
        spriteTrackCount = 0;
        spriteTrackPath = null;
        spriteBounds = new Rect(-0.5f, -0.5f, 1f, 1f);

        AnimationClip clip = CurrentClip;
        if (clip == null)
            return;

        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip)
            .Where(b => b.propertyName == "m_Sprite" &&
                        (b.type == typeof(SpriteRenderer) || b.type.Name == "Image"))   // UI 패키지 없이도 컴파일되도록 이름으로 비교
            .OrderBy(b => b.path.Length)
            .ToArray();
        spriteTrackCount = bindings.Length;
        if (bindings.Length == 0)
            return;

        spriteTrackPath = bindings[0].path;
        spriteKeys = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0])
            .Where(k => k.value is Sprite)
            .Select(k => new SpriteKey { time = k.time, sprite = (Sprite)k.value })
            .OrderBy(k => k.time)
            .ToArray();

        // 크기·피벗이 다른 프레임이 있어도 화면이 흔들리지 않도록 모든 프레임을 감싸는 영역 기준으로 맞춤
        bool bFirst = true;
        foreach (SpriteKey k in spriteKeys)
        {
            Rect r = SpriteLocalRect(k.sprite);
            if (bFirst) { spriteBounds = r; bFirst = false; }
            else
                spriteBounds = Rect.MinMaxRect(
                    Mathf.Min(spriteBounds.xMin, r.xMin), Mathf.Min(spriteBounds.yMin, r.yMin),
                    Mathf.Max(spriteBounds.xMax, r.xMax), Mathf.Max(spriteBounds.yMax, r.yMax));
        }
    }

    // 스프라이트 사각형 (월드 단위, 피벗 = 원점, y는 위쪽이 +)
    private static Rect SpriteLocalRect(Sprite sprite)
    {
        float ppu = Mathf.Max(sprite.pixelsPerUnit, 0.0001f);
        return new Rect(-sprite.pivot.x / ppu, -sprite.pivot.y / ppu, sprite.rect.width / ppu, sprite.rect.height / ppu);
    }

    // 주어진 시간(초)에 보이는 스프라이트 = 그 시간 이전의 마지막 키
    private Sprite SpriteAt(float timeSec)
    {
        if (spriteKeys.Length == 0)
            return null;
        Sprite result = spriteKeys[0].sprite;
        foreach (SpriteKey k in spriteKeys)
        {
            if (k.time > timeSec + 0.00001f)
                break;
            result = k.sprite;
        }
        return result;
    }

    // 3D용 창과 같은 흐름을 유지하기 위한 함수 — 스프라이트 프리뷰는 다시 그리기만 하면 됨
    private void Sample() => Repaint();

    private void DrawPreview(Rect r)
    {
        Event e = Event.current;

        // 프리뷰 이동·확대/축소
        int id = GUIUtility.GetControlID(FocusType.Passive);
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown when r.Contains(e.mousePosition) && (e.button == 0 || e.button == 2):
            if (e.clickCount == 2) { zoom = 1f; pan = Vector2.zero; }   // 더블클릭 = 화면 맞춤
            else
                GUIUtility.hotControl = id;
            GUIUtility.keyboardControl = 0;
            e.Use();
            Repaint();
            break;
            case EventType.MouseDrag when GUIUtility.hotControl == id:
            pan += e.delta;
            e.Use();
            Repaint();
            break;
            case EventType.MouseUp when GUIUtility.hotControl == id:
            GUIUtility.hotControl = 0;
            e.Use();
            break;
            case EventType.ScrollWheel when r.Contains(e.mousePosition):
            {
                // 마우스 아래 지점이 고정되도록 확대/축소
                float old = zoom;
                zoom = Mathf.Clamp(zoom * (1f - e.delta.y * 0.05f), 0.1f, 20f);
                Vector2 center = r.center + pan;
                pan += (e.mousePosition - center) * (1f - zoom / old);
                e.Use();
                Repaint();
                break;
            }
        }

        AnimationClip clip = CurrentClip;
        if (e.type == EventType.Repaint && clip != null)
            DrawSpriteFrame(r, clip);
    }

    // 현재 재생 헤드 위치의 스프라이트 그리기 (Repaint 전용)
    private void DrawSpriteFrame(Rect r, AnimationClip clip)
    {
        EditorGUI.DrawRect(r, new Color(0.19f, 0.19f, 0.19f));

        float timeSec = normTime * ClipLength(clip);
        Sprite sprite = SpriteAt(timeSec);

        if (spriteKeys.Length == 0)
        {
            GUI.Label(r, "이 클립에는 SpriteRenderer / Image의 Sprite 키가 없습니다.\n이벤트 편집은 그대로 할 수 있습니다.",
                EditorStyles.centeredGreyMiniLabel);
        }
        else
        {
            // 월드 단위 → 화면 픽셀 배율 (전체 프레임 영역이 프리뷰의 85%를 채우도록)
            float scale = Mathf.Min(r.width * 0.85f / Mathf.Max(spriteBounds.width, 0.0001f),
                                    r.height * 0.85f / Mathf.Max(spriteBounds.height, 0.0001f)) * zoom;

            GUI.BeginClip(r);   // 확대해도 프리뷰 영역 밖으로 그려지지 않도록 (안쪽 좌표는 r의 왼쪽 위가 0,0)
            // 피벗(월드 원점)의 화면 위치. 화면 y는 아래쪽이 +이므로 월드 y를 뒤집음
            Vector2 origin = r.size * 0.5f + pan - new Vector2(spriteBounds.center.x, -spriteBounds.center.y) * scale;

            // 피벗 십자선
            Color axis = new Color(1, 1, 1, 0.12f);
            EditorGUI.DrawRect(new Rect(0, origin.y, r.width, 1), axis);
            EditorGUI.DrawRect(new Rect(origin.x, 0, 1, r.height), axis);

            if (sprite != null && sprite.texture != null)
            {
                Rect local = SpriteLocalRect(sprite);
                Rect screen = Rect.MinMaxRect(origin.x + local.xMin * scale, origin.y - local.yMax * scale,
                                             origin.x + local.xMax * scale, origin.y - local.yMin * scale);
                // 텍스처 안의 스프라이트 영역만 잘라서 그림 (UV는 왼쪽 아래가 0,0)
                Texture2D tex = sprite.texture;
                Rect tr = sprite.rect;
                Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
                GUI.DrawTextureWithTexCoords(screen, tex, uv, true);
            }
            GUI.EndClip();
        }

        if (rightMiniLabelStyle == null)
            rightMiniLabelStyle = new GUIStyle(EditorStyles.whiteMiniLabel) { alignment = TextAnchor.UpperRight };

        // 오른쪽 위: 클립 정보 (클립 이름, 현재 프레임, fps, 현재 스프라이트 이름)
        int total = TotalFrames(clip);
        GUI.Label(new Rect(r.x + 6, r.y + 4, r.width - 12, 18),
            $"{clip.name}   {Mathf.RoundToInt(normTime * total)} / {total}f   {clip.frameRate:0.#}fps   {(sprite != null ? sprite.name : "")}",
            rightMiniLabelStyle);

        // 그 아래 줄: 트랙이 여러 개일 때 어떤 트랙을 표시 중인지 안내
        if (spriteTrackCount > 1)
            GUI.Label(new Rect(r.x + 6, r.y + 20, r.width - 12, 18),
                $"트랙 {spriteTrackCount}개 중 '{(string.IsNullOrEmpty(spriteTrackPath) ? "(루트)" : spriteTrackPath)}' 표시",
                rightMiniLabelStyle);
    }

    // ───────────────────────── GUI ─────────────────────────

    private void OnGUI()
    {
        HandleShortcuts();
        DrawHeader();

        if (CurrentClip == null)
        {
            EditorGUILayout.HelpBox("Project 창에서 스프라이트 애니메이션 클립(.anim)을 선택하세요.", MessageType.Info);
            return;
        }

        Rect previewRect = GUILayoutUtility.GetRect(10, 10000, 120, 10000,
            GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        DrawPreview(previewRect);

        DrawTransport();

        Rect timelineRect = GUILayoutUtility.GetRect(10, 10000, TimelineHeight, TimelineHeight,
            GUILayout.ExpandWidth(true));
        DrawTimeline(timelineRect);

        DrawBottom();
    }

    private void DrawHeader()
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        {
            // 편집 중인 클립 이름 (클릭하면 Project 창에서 위치 표시)
            GUIContent clipLabel = new GUIContent(editClip != null ? editClip.name : "(Project에서 클립 선택)",
                editClip != null ? AssetDatabase.GetAssetPath(editClip) : null);
            if (GUILayout.Button(clipLabel, EditorStyles.toolbarButton, GUILayout.MinWidth(120), GUILayout.MaxWidth(260))
                && editClip != null)
                EditorGUIUtility.PingObject(editClip);

            GUILayout.FlexibleSpace();

            using (new EditorGUI.DisabledScope(bDirty == false))
            {
                if (GUILayout.Button("Revert", EditorStyles.toolbarButton, GUILayout.Width(55)))
                {
                    LoadEvents(bKeepSelection: true);
                    Sample();
                }
                if (GUILayout.Button(new GUIContent(bDirty ? "Apply *" : "Apply", "클립에 저장 (Ctrl+S)"),
                        EditorStyles.toolbarButton, GUILayout.Width(60)))
                    Apply();
            }
        }
    }

    private void DrawTransport()
    {
        AnimationClip clip = CurrentClip;
        using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
        using (new EditorGUI.DisabledScope(clip == null))
        {
            if (GUILayout.Button("|◀", EditorStyles.toolbarButton, GUILayout.Width(28))) { bPlaying = false; normTime = 0; Sample(); }
            if (GUILayout.Button("◀", EditorStyles.toolbarButton, GUILayout.Width(24)))
                StepFrame(-1);
            if (GUILayout.Button(bPlaying ? "❚❚" : "▶", EditorStyles.toolbarButton, GUILayout.Width(30)))
                TogglePlay();
            if (GUILayout.Button("▶", EditorStyles.toolbarButton, GUILayout.Width(24)))
                StepFrame(1);
            if (GUILayout.Button("▶|", EditorStyles.toolbarButton, GUILayout.Width(28))) { bPlaying = false; normTime = 1; Sample(); }

            GUILayout.Space(6);
            bLoop = GUILayout.Toggle(bLoop, "Loop", EditorStyles.toolbarButton, GUILayout.Width(40));
            bSnapToFrame = GUILayout.Toggle(bSnapToFrame, "Snap", EditorStyles.toolbarButton, GUILayout.Width(40));

            GUILayout.Space(6);
            GUILayout.Label($"x{speed:0.00}", EditorStyles.miniLabel, GUILayout.Width(36));
            speed = GUILayout.HorizontalSlider(speed, 0.05f, 2f, GUILayout.Width(70));

            GUILayout.FlexibleSpace();

            if (clip != null)
            {
                int total = TotalFrames(clip);
                EditorGUI.BeginChangeCheck();
                int frame = EditorGUILayout.IntField(Mathf.RoundToInt(normTime * total), EditorStyles.toolbarTextField, GUILayout.Width(44));
                if (EditorGUI.EndChangeCheck())
                {
                    bPlaying = false;
                    normTime = Mathf.Clamp01((float)frame / total);
                    Sample();
                }
                GUILayout.Label($"/ {total}   {normTime * ClipLength(clip):0.000}s   ({normTime:0.000})", EditorStyles.miniLabel);
            }

            if (GUILayout.Button("+ 이벤트", EditorStyles.toolbarButton, GUILayout.Width(60)))
                AddEvent(normTime);
        }
    }

    private void DrawTimeline(Rect rect)
    {
        AnimationClip clip = CurrentClip;
        EditorGUI.DrawRect(rect, new Color(0.15f, 0.15f, 0.15f));
        if (clip == null)
            return;

        int total = TotalFrames(clip);
        Rect inner = new Rect(rect.x + TimelinePad, rect.y, rect.width - TimelinePad * 2, rect.height);
        Rect ruler = new Rect(rect.x, rect.y, rect.width, RulerHeight);
        Rect track = new Rect(rect.x, ruler.yMax, rect.width, rect.height - RulerHeight);

        if (Event.current.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(ruler, new Color(0.22f, 0.22f, 0.22f));

            // 눈금
            float pxPerFrame = inner.width / total;
            int[] steps = { 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 5000 };
            int tickStep = steps.FirstOrDefault(s => s * pxPerFrame >= 7f);
            if (tickStep == 0)
                tickStep = steps[steps.Length - 1];
            int labelStep = steps.FirstOrDefault(s => s * pxPerFrame >= 45f && s % tickStep == 0);
            if (labelStep == 0)
                labelStep = tickStep * 10;

            for (int f = 0; f <= total; f += tickStep)
            {
                float x = inner.x + f * pxPerFrame;
                bool bMajor = f % labelStep == 0;
                float h = bMajor ? 10f : 5f;
                EditorGUI.DrawRect(new Rect(x, ruler.yMax - h, 1, h), new Color(0.55f, 0.55f, 0.55f));
                if (bMajor)
                {
                    EditorGUI.DrawRect(new Rect(x, track.y, 1, track.height), new Color(1, 1, 1, 0.05f));
                    GUI.Label(new Rect(x + 2, ruler.y, 50, 14), f.ToString(), EditorStyles.miniLabel);
                }
            }

            // 스프라이트가 바뀌는 지점 (트랙 아래쪽 초록 점)
            float length = ClipLength(clip);
            foreach (SpriteKey k in spriteKeys)
            {
                float x = inner.x + Mathf.Clamp01(k.time / length) * inner.width;
                EditorGUI.DrawRect(new Rect(x - 1, track.yMax - 5, 3, 4), new Color(0.45f, 0.8f, 0.45f, 0.8f));
            }

            // 이벤트 마커: 파랑 = 미선택, 주황 = 선택, 노랑 = 기준(인스펙터에 표시되는) 이벤트
            for (int i = 0; i < events.Count; i++)
            {
                float x = inner.x + events[i].time * inner.width;
                bool bSel = events[i].bSelected;
                bool bPrimary = i == selected && bSel;
                Color col = bPrimary ? new Color(1f, 0.9f, 0.3f)
                        : bSel ? new Color(1f, 0.6f, 0.15f)
                        : new Color(0.4f, 0.7f, 1f);
                EditorGUI.DrawRect(new Rect(x, track.y, 1, track.height), col * new Color(1, 1, 1, 0.6f));
                EditorGUI.DrawRect(MarkerRect(x, track), col);
                if (bSel || events.Count < 12)
                    GUI.Label(new Rect(x + 7, track.y + 3, 140, 14),
                        string.IsNullOrEmpty(events[i].functionName) ? "(이름 없음)" : events[i].functionName,
                        EditorStyles.miniLabel);
            }

            // 박스 선택 영역
            if (drag == DragMode.Box && bDragMoved)
            {
                Rect box = BoxRect(track);
                EditorGUI.DrawRect(box, new Color(0.3f, 0.6f, 1f, 0.15f));
                EditorGUI.DrawRect(new Rect(box.x, box.y, box.width, 1), new Color(0.3f, 0.6f, 1f, 0.8f));
                EditorGUI.DrawRect(new Rect(box.x, box.yMax - 1, box.width, 1), new Color(0.3f, 0.6f, 1f, 0.8f));
                EditorGUI.DrawRect(new Rect(box.x, box.y, 1, box.height), new Color(0.3f, 0.6f, 1f, 0.8f));
                EditorGUI.DrawRect(new Rect(box.xMax - 1, box.y, 1, box.height), new Color(0.3f, 0.6f, 1f, 0.8f));
            }

            // 재생 헤드
            float px = inner.x + normTime * inner.width;
            EditorGUI.DrawRect(new Rect(px - 1, rect.y, 2, rect.height), new Color(1f, 0.25f, 0.25f));
        }

        HandleTimelineInput(rect, inner, ruler, track, total);
    }

    private static Rect MarkerRect(float x, Rect track) => new Rect(x - 5, track.y + 4, 10, 14);

    private Rect BoxRect(Rect track)
    {
        float xMin = Mathf.Min(boxStart.x, boxEnd.x), xMax = Mathf.Max(boxStart.x, boxEnd.x);
        float yMin = Mathf.Clamp(Mathf.Min(boxStart.y, boxEnd.y), track.y, track.yMax);
        float yMax = Mathf.Clamp(Mathf.Max(boxStart.y, boxEnd.y), track.y, track.yMax);
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    private int HitEvent(Vector2 mouse, Rect inner, Rect track)
    {
        for (int i = events.Count - 1; i >= 0; i--)
        {
            float x = inner.x + events[i].time * inner.width;
            Rect hit = MarkerRect(x, track);
            hit.xMin -= 2; hit.xMax += 2;
            if (hit.Contains(mouse))
                return i;
            if (track.Contains(mouse) && Mathf.Abs(mouse.x - x) <= 3f)
                return i;
        }
        return -1;
    }

    private void HandleTimelineInput(Rect rect, Rect inner, Rect ruler, Rect track, int total)
    {
        Event e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);

        float RawTime(float mouseX) => Mathf.Clamp01((mouseX - inner.x) / inner.width);

        float ToTime(float mouseX)
        {
            float t = RawTime(mouseX);
            if (bSnapToFrame && e.alt == false)
                t = Mathf.Round(t * total) / total;
            return t;
        }

        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
            {
                if (rect.Contains(e.mousePosition) == false)
                    break;
                GUIUtility.keyboardControl = 0;
                int hit = HitEvent(e.mousePosition, inner, track);

                if (e.button == 1)
                {
                    // 선택되지 않은 마커를 우클릭하면 그 마커만 선택
                    if (hit >= 0 && events[hit].bSelected == false)
                        SelectOnly(hit);
                    ShowContextMenu(hit, ToTime(e.mousePosition.x));
                    e.Use();
                    break;
                }
                if (e.button != 0)
                    break;

                bDragMoved = false;
                pendingSelectOnly = -1;

                if (hit >= 0)
                {
                    if (e.shift)
                        SelectRange(hit);
                    else if (EditorGUI.actionKey)
                        ToggleSelect(hit);
                    else if (events[hit].bSelected == false)
                        SelectOnly(hit);
                    else { selected = hit; pendingSelectOnly = hit; } // 여러 개 선택 상태 유지 → 함께 드래그 가능

                    if (events[hit].bSelected)
                    {
                        Undo.RecordObject(this, "Move Animation Events");
                        drag = DragMode.Event;
                        dragStartTime = RawTime(e.mousePosition.x);
                        dragOrigin.Clear();
                        foreach (EventData ev in SelectedEvents) dragOrigin[ev] = ev.time;
                        bPlaying = false;
                        normTime = events[hit].time;
                        Sample();
                    }
                    else
                        drag = DragMode.None;
                }
                else if (e.clickCount == 2 && track.Contains(e.mousePosition))
                {
                    AddEvent(ToTime(e.mousePosition.x));
                    drag = DragMode.None;
                }
                else if (ruler.Contains(e.mousePosition))
                {
                    bPlaying = false;
                    drag = DragMode.Scrub;
                    normTime = ToTime(e.mousePosition.x);
                    Sample();
                }
                else
                {
                    // 트랙 빈 곳: 드래그하면 박스 선택, 그냥 클릭하면 재생 헤드 이동 + 선택 해제
                    drag = DragMode.Box;
                    boxStart = boxEnd = e.mousePosition;
                    boxBase.Clear();
                    if (e.shift || EditorGUI.actionKey)
                        foreach (EventData ev in SelectedEvents) boxBase.Add(ev);
                }
                GUIUtility.hotControl = id;
                e.Use();
                Repaint();
                break;
            }

            case EventType.MouseDrag when GUIUtility.hotControl == id:
            if (drag == DragMode.Event && dragOrigin.Count > 0)
            {
                float delta = RawTime(e.mousePosition.x) - dragStartTime;
                if (bSnapToFrame && e.alt == false)
                    delta = Mathf.Round(delta * total) / total; // 간격 유지한 채 프레임 단위 이동
                MoveSelectionBy(delta, dragOrigin);
                if (Mathf.Approximately(delta, 0f) == false)
                    bDragMoved = true;
                SetDirtyFlag(true);
                if (HasPrimary)
                    normTime = events[selected].time;
                Sample();
            }
            else if (drag == DragMode.Scrub)
            {
                normTime = ToTime(e.mousePosition.x);
                Sample();
            }
            else if (drag == DragMode.Box)
            {
                boxEnd = e.mousePosition;
                if (Mathf.Abs(boxEnd.x - boxStart.x) > 3f)
                    bDragMoved = true;
                if (bDragMoved)
                {
                    float xMin = Mathf.Min(boxStart.x, boxEnd.x), xMax = Mathf.Max(boxStart.x, boxEnd.x);
                    int lastInBox = -1;
                    for (int i = 0; i < events.Count; i++)
                    {
                        float x = inner.x + events[i].time * inner.width;
                        bool bInBox = x >= xMin && x <= xMax;
                        events[i].bSelected = boxBase.Contains(events[i]) || bInBox;
                        if (bInBox)
                            lastInBox = i;
                    }
                    if (lastInBox >= 0)
                        selected = lastInBox;
                    FixPrimary();
                }
            }
            e.Use();
            Repaint();
            break;

            case EventType.MouseUp when GUIUtility.hotControl == id:
            GUIUtility.hotControl = 0;
            if (drag == DragMode.Event)
            {
                if (bDragMoved == false && pendingSelectOnly >= 0)
                    SelectOnly(pendingSelectOnly);
                if (bDragMoved)
                    SortEvents();
            }
            else if (drag == DragMode.Box && bDragMoved == false)
            {
                if (e.shift == false && EditorGUI.actionKey == false)
                    ClearSelection();
                bPlaying = false;
                normTime = ToTime(boxStart.x);
                Sample();
            }
            drag = DragMode.None;
            dragOrigin.Clear();
            boxBase.Clear();
            pendingSelectOnly = -1;
            e.Use();
            Repaint();
            break;
        }
    }

    private void ShowContextMenu(int hit, float time)
    {
        int count = SelectedCount;
        GenericMenu menu = new GenericMenu();
        menu.AddItem(new GUIContent("여기에 이벤트 추가"), false, () => AddEvent(time));
        menu.AddItem(new GUIContent("재생 헤드 위치에 이벤트 추가"), false, () => AddEvent(normTime));
        menu.AddSeparator("");

        if (count > 0)
        {
            menu.AddItem(new GUIContent($"복사 ({count}개)  Ctrl+C"), false, CopySelected);
            menu.AddItem(new GUIContent($"잘라내기 ({count}개)  Ctrl+X"), false, CutSelected);
            menu.AddItem(new GUIContent($"복제 - 재생 헤드 위치 ({count}개)  Ctrl+D"), false, DuplicateSelected);
        }
        else
        {
            menu.AddDisabledItem(new GUIContent("복사  Ctrl+C"));
            menu.AddDisabledItem(new GUIContent("잘라내기  Ctrl+X"));
            menu.AddDisabledItem(new GUIContent("복제  Ctrl+D"));
        }

        if (clipboard.Count > 0)
        {
            menu.AddItem(new GUIContent($"여기에 붙여넣기 ({clipboard.Count}개)"), false, () => Paste(time));
            menu.AddItem(new GUIContent($"재생 헤드 위치에 붙여넣기 ({clipboard.Count}개)  Ctrl+V"), false, () => Paste(normTime));
        }
        else
        {
            menu.AddDisabledItem(new GUIContent("여기에 붙여넣기"));
            menu.AddDisabledItem(new GUIContent("재생 헤드 위치에 붙여넣기  Ctrl+V"));
        }

        menu.AddSeparator("");
        if (count > 0)
            menu.AddItem(new GUIContent($"삭제 ({count}개)  Delete"), false, DeleteSelected);
        else
            menu.AddDisabledItem(new GUIContent("삭제  Delete"));

        menu.AddSeparator("");
        if (events.Count > 0)
            menu.AddItem(new GUIContent("모두 선택  Ctrl+A"), false, () => { SelectAll(); Repaint(); });
        else
            menu.AddDisabledItem(new GUIContent("모두 선택  Ctrl+A"));
        if (count > 0)
            menu.AddItem(new GUIContent("선택 해제  Esc"), false, () => { ClearSelection(); Repaint(); });
        else
            menu.AddDisabledItem(new GUIContent("선택 해제  Esc"));

        menu.ShowAsContext();
    }

    private void DrawBottom()
    {
        if (listItemStyle == null)
            listItemStyle = new GUIStyle(EditorStyles.miniButton) { alignment = TextAnchor.MiddleLeft };

        AnimationClip clip = CurrentClip;
        int total = TotalFrames(clip);

        using (new EditorGUILayout.HorizontalScope(GUILayout.Height(BottomHeight)))
        {
            // 이벤트 목록 (클릭 / Ctrl+클릭 / Shift+클릭으로 여러 개 선택)
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(220)))
            {
                int count = SelectedCount;
                GUILayout.Label(count > 1 ? $"이벤트 ({events.Count}) · {count}개 선택" : $"이벤트 ({events.Count})",
                    EditorStyles.boldLabel);
                listScroll = EditorGUILayout.BeginScrollView(listScroll);
                for (int i = 0; i < events.Count; i++)
                {
                    EventData ev = events[i];
                    string mark = i == selected && ev.bSelected ? "▶" : " ";
                    string label = $"{mark}{Mathf.RoundToInt(ev.time * total),4}f   {(string.IsNullOrEmpty(ev.functionName) ? "(이름 없음)" : ev.functionName)}";
                    bool bSel = ev.bSelected;
                    if (GUILayout.Toggle(bSel, label, listItemStyle) != bSel)
                    {
                        ClickSelect(i, Event.current);
                        bPlaying = false;
                        if (HasPrimary)
                            normTime = events[selected].time;
                        GUIUtility.keyboardControl = 0;
                        Sample();
                    }
                }
                EditorGUILayout.EndScrollView();
            }

            // 선택 이벤트 설정
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawInspector(clip, total);
            }
        }
    }

    private void DrawInspector(AnimationClip clip, int total)
    {
        FixPrimary();
        if (HasPrimary == false || clip == null)
        {
            EditorGUILayout.HelpBox(
                "타임라인을 더블클릭하거나 우클릭해 이벤트를 추가하세요.\n" +
                "Ctrl/Shift+클릭 또는 빈 곳을 드래그해 여러 개를 선택할 수 있습니다.\n" +
                "마커를 드래그하면 선택된 이벤트가 함께 이동합니다. (Alt: 스냅 해제)", MessageType.Info);
            return;
        }

        EventData ev = events[selected];
        List<EventData> targets = SelectedEvents;
        bool bMulti = targets.Count > 1;
        float length = ClipLength(clip);

        inspectorScroll = EditorGUILayout.BeginScrollView(inspectorScroll);
        GUILayout.Label(bMulti
                ? $"이벤트 설정 — {targets.Count}개 선택 (기준 {Mathf.RoundToInt(ev.time * total)}f, 변경 시 모두 적용)"
                : "이벤트 설정",
            EditorStyles.boldLabel);

        // 여러 개 선택 시 값이 서로 다르면 '—'(혼합 값)으로 표시
        bool Mixed<T>(Func<EventData, T> get) => bMulti && targets.Any(t => Equals(get(t), get(ev)) == false);

        EditorGUI.BeginChangeCheck();
        float t = EditorGUILayout.Slider("Time (normalized)", ev.time, 0f, 1f);
        bool bTimeChanged = EditorGUI.EndChangeCheck() && Mathf.Approximately(t, ev.time) == false;

        // 이벤트 시점에 보이는 스프라이트
        Sprite spriteAtEvent = SpriteAt(t * length);
        EditorGUILayout.LabelField(" ", $"{t * length:0.000}s  ·  스프라이트 {(spriteAtEvent != null ? spriteAtEvent.name : "-")}",
            EditorStyles.miniLabel);

        // 입력 순서: Time → Function → Object → Float → Int → String
        EditorGUI.BeginChangeCheck();
        EditorGUI.showMixedValue = Mixed(x => x.functionName);
        string fn = EditorGUILayout.TextField("Function", ev.functionName);
        EditorGUI.showMixedValue = false;
        bool bFnChanged = EditorGUI.EndChangeCheck();

        EditorGUI.showMixedValue = Mixed(x => x.objectReferenceParameter);
        EditorGUI.BeginChangeCheck();
        Object op = EditorGUILayout.ObjectField("Object", ev.objectReferenceParameter, typeof(Object), false);
        bool bOpChanged = EditorGUI.EndChangeCheck();

        EditorGUI.showMixedValue = Mixed(x => x.floatParameter);
        EditorGUI.BeginChangeCheck();
        float fp = EditorGUILayout.FloatField("Float", ev.floatParameter);
        bool bFpChanged = EditorGUI.EndChangeCheck();

        EditorGUI.showMixedValue = Mixed(x => x.intParameter);
        EditorGUI.BeginChangeCheck();
        int ip = EditorGUILayout.IntField("Int", ev.intParameter);
        bool bIpChanged = EditorGUI.EndChangeCheck();

        EditorGUI.showMixedValue = Mixed(x => x.stringParameter);
        EditorGUI.BeginChangeCheck();
        string sp = EditorGUILayout.TextField("String", ev.stringParameter);
        bool bSpChanged = EditorGUI.EndChangeCheck();
        EditorGUI.showMixedValue = false;

        if (bFnChanged || bTimeChanged || bFpChanged || bIpChanged || bSpChanged || bOpChanged)
        {
            Undo.RecordObject(this, bMulti ? "Edit Animation Events" : "Edit Animation Event");
            foreach (EventData target in targets)
            {
                if (bFnChanged)
                    target.functionName = fn;
                if (bFpChanged)
                    target.floatParameter = fp;
                if (bIpChanged)
                    target.intParameter = ip;
                if (bSpChanged)
                    target.stringParameter = sp;
                if (bOpChanged)
                    target.objectReferenceParameter = op;
            }
            if (bTimeChanged)
            {
                // 여러 개 선택 시 간격을 유지한 채 기준 이벤트 이동량만큼 함께 이동
                MoveSelectionBy(t - ev.time);
                SortEvents();
                normTime = ev.time;
                Sample();
            }
            SetDirtyFlag(true);
        }

        GUILayout.Space(4);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("재생 헤드로 이동"))
            {
                Undo.RecordObject(this, "Move Animation Events");
                MoveSelectionBy(normTime - ev.time);
                SetDirtyFlag(true);
                SortEvents();
            }
            if (GUILayout.Button(bMulti ? $"복사 ({targets.Count})" : "복사"))
                CopySelected();
            using (new EditorGUI.DisabledScope(clipboard.Count == 0))
            {
                if (GUILayout.Button(clipboard.Count > 1 ? $"붙여넣기 ({clipboard.Count})" : "붙여넣기"))
                    Paste(normTime);
            }
            if (GUILayout.Button(bMulti ? $"삭제 ({targets.Count})" : "삭제"))
                DeleteSelected();
        }

        EditorGUILayout.EndScrollView();
    }

    // ───────────────────────── 조작 ─────────────────────────

    // Ctrl+S (맥은 Cmd+S) = Apply
    // Ctrl+S는 Unity 전역 단축키(씬 저장)라서 OnGUI의 KeyDown으로는 받을 수 없음
    // → 이 창 타입을 컨텍스트로 지정한 단축키로 등록. 이 창에 포커스가 있을 때만 동작하고,
    //   그때는 전역 단축키보다 우선함. 다른 창에서는 원래대로 씬 저장이 동작
    //   (Edit > Shortcuts 의 'Sprite Animation Event Window' 항목에서 키를 바꿀 수 있음)
    [Shortcut("Sprite Animation Event Window/Apply", typeof(SpriteAnimationEventWindow), KeyCode.S, ShortcutModifiers.Action)]
    private static void ApplyShortcut(ShortcutArguments args)
    {
        SpriteAnimationEventWindow window = args.context as SpriteAnimationEventWindow;
        if (window == null)
            return;
        window.ApplyByShortcut();
    }

    private void ApplyByShortcut()
    {
        if (bDirty == false)
        {
            ShowNotification(new GUIContent("적용할 변경사항이 없습니다"), 1f);
            return;
        }

        // 입력 칸 편집 중이면 포커스를 풀어 입력 중인 값까지 반영된 상태로 적용
        GUIUtility.keyboardControl = 0;
        EditorGUIUtility.editingTextField = false;

        Apply();
        if (bDirty == false)
            ShowNotification(new GUIContent("클립에 저장했습니다"), 1f);
        Repaint();
    }

    private void HandleShortcuts()
    {
        Event e = Event.current;
        if (EditorGUIUtility.editingTextField || CurrentClip == null)
            return; // 텍스트 입력 중에는 일반 복사/붙여넣기 동작

        // Ctrl+C / X / V / D / A 는 Unity가 Command 이벤트로 전달
        if (e.type == EventType.ValidateCommand || e.type == EventType.ExecuteCommand)
        {
            bool bExecute = e.type == EventType.ExecuteCommand;
            bool bHandled = true;
            switch (e.commandName)
            {
                case "Copy" when SelectedCount > 0:
                if (bExecute)
                    CopySelected();
                break;
                case "Cut" when SelectedCount > 0:
                if (bExecute)
                    CutSelected();
                break;
                case "Paste" when clipboard.Count > 0:
                if (bExecute)
                    Paste(normTime);
                break;
                case "Duplicate" when SelectedCount > 0:
                if (bExecute)
                    DuplicateSelected();
                break;
                case "SelectAll" when events.Count > 0:
                if (bExecute)
                    SelectAll();
                break;
                default: bHandled = false; break;
            }
            if (bHandled)
            {
                e.Use();
                Repaint();
            }
            return;
        }

        if (e.type != EventType.KeyDown)
            return;

        switch (e.keyCode)
        {
            case KeyCode.Space: TogglePlay(); break;
            case KeyCode.LeftArrow: StepFrame(-1); break;
            case KeyCode.RightArrow: StepFrame(1); break;
            case KeyCode.K: AddEvent(normTime); break;
            case KeyCode.Escape: ClearSelection(); break;
            case KeyCode.Delete:
            case KeyCode.Backspace: DeleteSelected(); break;
            default: return;
        }
        e.Use();
        Repaint();
    }

    private void TogglePlay()
    {
        if (CurrentClip == null)
            return;
        if (bPlaying == false && normTime >= 1f && bLoop == false)
            normTime = 0f;
        bPlaying = bPlaying == false;
        lastUpdate = EditorApplication.timeSinceStartup;
    }

    private void StepFrame(int delta)
    {
        AnimationClip clip = CurrentClip;
        if (clip == null)
            return;
        bPlaying = false;
        int total = TotalFrames(clip);
        int f = Mathf.Clamp(Mathf.RoundToInt(normTime * total) + delta, 0, total);
        normTime = (float)f / total;
        Sample();
        Repaint();
    }

    // 이벤트 추가
    // 이전에 추가한 이벤트가 있으면 그 이벤트의 현재 값(Function, Object, Float, Int, String)을 그대로 채움
    // (다른 클립으로 바꿔도 유지). 처음 추가할 때는 선택 중인 이벤트의 함수 이름을 이어받음
    private void AddEvent(float time)
    {
        if (CurrentClip == null)
            return;
        Undo.RecordObject(this, "Add Animation Event");

        EventData ev;
        if (lastAddedEvent != null)
        {
            ev = lastAddedEvent.Clone();
            ev.bSelected = false;
        }
        else
        {
            ev = new EventData { functionName = HasPrimary ? events[selected].functionName : "OnAnimationEvent" };
        }
        ev.time = Mathf.Clamp01(time);

        events.Add(ev);
        lastAddedEvent = ev;   // 이 이벤트에 이어서 입력하는 값이 다음 추가의 기본값이 됨
        SortEvents();
        SelectOnly(events.IndexOf(ev));
        SetDirtyFlag(true);
        Repaint();
    }

    // 선택한 이벤트들을 첫 이벤트 기준 시간 간격(초)과 함께 목록으로 만듦
    private List<(EventData data, float offsetSec)> CaptureSelection()
    {
        List<(EventData data, float offsetSec)> result = new List<(EventData data, float offsetSec)>();
        AnimationClip clip = CurrentClip;
        List<EventData> sel = SelectedEvents.OrderBy(e => e.time).ToList();
        if (clip == null || sel.Count == 0)
            return result;

        float length = ClipLength(clip);
        float first = sel[0].time;
        foreach (EventData e in sel)
        {
            EventData copy = e.Clone();
            copy.bSelected = false;
            result.Add((copy, (e.time - first) * length));
        }
        return result;
    }

    private void CopySelected()
    {
        List<(EventData data, float offsetSec)> captured = CaptureSelection();
        if (captured.Count == 0)
            return;
        clipboard.Clear();
        clipboard.AddRange(captured);
        ShowNotification(new GUIContent($"{captured.Count}개 이벤트 복사"), 1f);
    }

    private void CutSelected()
    {
        CopySelected();
        DeleteSelected();
    }

    private void Paste(float at) => PasteEvents(clipboard, at, "Paste Animation Events");

    // 복사한 목록의 첫 이벤트를 at 위치에 놓고, 나머지는 원래 간격(초)을 유지해 붙여넣음
    // 다른 길이의 클립에 붙여넣어도 초 단위 간격이 유지되며, 클립 끝을 넘는 이벤트는 끝에 맞춰짐
    private void PasteEvents(List<(EventData data, float offsetSec)> source, float at, string undoName)
    {
        AnimationClip clip = CurrentClip;
        if (clip == null || source.Count == 0)
            return;

        int total = TotalFrames(clip);
        float length = ClipLength(clip);

        Undo.RecordObject(this, undoName);
        ClearSelection();

        EventData firstPasted = null;
        foreach ((EventData data, float offsetSec) in source)
        {
            EventData copy = data.Clone();
            float t = Mathf.Clamp01(at + offsetSec / length);
            if (bSnapToFrame)
                t = Mathf.Round(t * total) / total;
            copy.time = t;
            copy.bSelected = true;
            events.Add(copy);
            if (firstPasted == null)
                firstPasted = copy;
        }

        SortEvents();
        selected = events.IndexOf(firstPasted);
        SetDirtyFlag(true);
        Repaint();
    }

    // 선택한 이벤트를 재생 헤드 위치에 복제 (클립보드 내용은 바꾸지 않음)
    private void DuplicateSelected() => PasteEvents(CaptureSelection(), normTime, "Duplicate Animation Events");

    private void DeleteSelected()
    {
        if (SelectedCount == 0)
            return;
        Undo.RecordObject(this, "Delete Animation Events");
        events.RemoveAll(e => e.bSelected);
        selected = -1;
        SetDirtyFlag(true);
        Repaint();
    }

    private void SortEvents()
    {
        EventData primary = selected >= 0 && selected < events.Count ? events[selected] : null;
        events = events.OrderBy(e => e.time).ToList();
        selected = primary != null ? events.IndexOf(primary) : -1;
    }
}