using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using ReorderableList = UnityEditorInternal.ReorderableList; // UnityEditorInternal 전체를 using 하면 AnimatorController 등이 모호해짐
using UnityEngine;

[CustomEditor(typeof(AnimatorStateTransition))]
[CanEditMultipleObjects]
public class AnimTransitionInspector : Editor
{
    // Unity 내장 트랜지션 인스펙터 (internal 클래스라 리플렉션으로 찾음)
    const string kInternalInspectorTypeName = "UnityEditor.Graphs.AnimationStateMachine.AnimatorStateTransitionInspector";

    // 타입별 조건 모드 (배열의 0번이 기본값)
    static readonly AnimatorConditionMode[] sIntModes = { AnimatorConditionMode.Equals, AnimatorConditionMode.NotEqual, AnimatorConditionMode.Greater, AnimatorConditionMode.Less };
    static readonly AnimatorConditionMode[] sFloatModes = { AnimatorConditionMode.Greater, AnimatorConditionMode.Less };
    static readonly AnimatorConditionMode[] sBoolModes = { AnimatorConditionMode.If, AnimatorConditionMode.IfNot };
    static readonly AnimatorConditionMode[] sTriggerModes = { AnimatorConditionMode.If };

    static readonly string[] sIntModeLabels = { "Equals", "NotEqual", "Greater", "Less" };
    static readonly string[] sFloatModeLabels = { "Greater", "Less" };
    static readonly string[] sBoolModeLabels = { "true", "false" };

    // 타임라인 색상
    static readonly Color sTimelineBgColor = new Color(0.16f, 0.16f, 0.16f, 1f);
    static readonly Color sTickColor = new Color(1f, 1f, 1f, 0.25f);
    static readonly Color sClipAColor = new Color(0.30f, 0.55f, 0.90f, 1f);
    static readonly Color sClipALoopColor = new Color(0.30f, 0.55f, 0.90f, 0.45f);
    static readonly Color sClipBColor = new Color(0.95f, 0.60f, 0.25f, 1f);
    static readonly Color sTransitionColor = new Color(1f, 1f, 1f, 0.15f);
    static readonly Color sMarkerColor = new Color(1f, 0.90f, 0.20f, 1f);

    static MethodInfo sOnHeaderGUIMethod;
    static GUIStyle sTimelineLabelStyle;
    static GUIStyle sMarkerLabelStyle;

    Editor m_DefaultEditor;
    AnimatorController m_Controller;
    AnimatorState m_SourceState;
    bool m_bFromAnyState;

    SerializedProperty m_HasExitTime;
    SerializedProperty m_ExitTime;
    SerializedProperty m_HasFixedDuration;
    SerializedProperty m_TransitionDuration;
    SerializedProperty m_Conditions;

    ReorderableList m_ConditionList;

    // 타임라인 한 개를 그리기 위한 계산 결과
    // 가로축은 항상 "A 클립의 프레임" 기준입니다.
    struct TimelineData
    {
        public float speedA;
        public float speedB;
        public float realDuration;   // 전환에 걸리는 실제 시간(초)

        public int framesA;          // A 클립 총 프레임
        public int aEndFrame;        // A 바 끝 (Exit Time > 1 이면 루프 포함)
        public int startFrame;       // 전환 시작 (A 축)
        public int endFrame;         // 전환 끝 (A 축)
        public int bStartFrame;      // B 바 시작 (A 축)
        public int bEndFrame;        // B 바 끝 (A 축)

        public int aLocalStart;      // 전환 시작 시 A 클립 로컬 프레임
        public int aLoopIndex;       // 전환 시작 시 A 루프 회차(0부터)
        public int bLocalStart;      // 전환 시작 시 B 클립 로컬 프레임 (Offset)
        public int bLocalEnd;        // 전환 끝날 때 B 클립 로컬 프레임
    }

    // ------------------------------------------------------------------
    // Lifecycle
    // ------------------------------------------------------------------
    void OnEnable()
    {
        m_HasExitTime = serializedObject.FindProperty("m_HasExitTime");
        m_ExitTime = serializedObject.FindProperty("m_ExitTime");
        m_HasFixedDuration = serializedObject.FindProperty("m_HasFixedDuration");
        m_TransitionDuration = serializedObject.FindProperty("m_TransitionDuration");
        m_Conditions = serializedObject.FindProperty("m_Conditions");

        string assetPath = AssetDatabase.GetAssetPath(target);
        m_Controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(assetPath);
        m_SourceState = FindSourceState((AnimatorStateTransition)target, out m_bFromAnyState);

        CreateDefaultEditor();
        BuildConditionList();
    }

    void OnDisable()
    {
        if (m_DefaultEditor != null)
        {
            DestroyImmediate(m_DefaultEditor);
            m_DefaultEditor = null;
        }
    }

    void CreateDefaultEditor()
    {
        Type internalType = FindInternalInspectorType();
        if (internalType != null)
        {
            m_DefaultEditor = CreateEditor(targets, internalType);
        }
    }

    static Type FindInternalInspectorType()
    {
        Type type = Type.GetType(kInternalInspectorTypeName + ", UnityEditor.Graphs");
        if (type != null)
            return type;

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            type = assembly.GetType(kInternalInspectorTypeName);
            if (type != null)
                return type;
        }
        return null;
    }

    // ------------------------------------------------------------------
    // Inspector GUI
    // ------------------------------------------------------------------
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawSettingsGroup();
        serializedObject.ApplyModifiedProperties();

        // 추가한 그룹과 원래 UI 사이 구분 (굵은 선 + 넉넉한 여백)
        EditorGUILayout.Space(10);
        Rect dividerRect = EditorGUILayout.GetControlRect(false, 3f);
        EditorGUI.DrawRect(dividerRect, new Color(0.1f, 0.1f, 0.1f, 1f));
        EditorGUI.DrawRect(new Rect(dividerRect.x, dividerRect.y + 1f, dividerRect.width, 1f), new Color(0.6f, 0.6f, 0.6f, 1f));
        EditorGUILayout.Space(10);

        // 원래 UI
        if (m_DefaultEditor != null)
        {
            m_DefaultEditor.OnInspectorGUI();
        }
        else
        {
            EditorGUILayout.HelpBox("Unity 내장 트랜지션 인스펙터를 찾지 못해 기본 인스펙터로 표시합니다.", MessageType.Warning);
            DrawDefaultInspector();
        }
    }

    void DrawSettingsGroup()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        DrawSeparator();
        EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);
        DrawSeparator();

        // Conditions
        if (m_ConditionList == null)
        {
            EditorGUILayout.HelpBox("Conditions 프로퍼티를 찾지 못했습니다.", MessageType.Warning);
        }
        else if (targets.Length > 1)
        {
            EditorGUILayout.HelpBox("여러 트랜지션을 동시에 선택한 경우 Conditions 는 아래 원래 UI에서 편집하세요.", MessageType.Info);
        }
        else
        {
            m_ConditionList.DoLayoutList();
        }

        DrawSeparator();

        // Has Exit Time
        EditorGUILayout.PropertyField(m_HasExitTime, new GUIContent("Has Exit Time"));

        // Transition Duration (Fixed Duration 여부에 따라 단위 표시)
        string durationLabel = "Transition Duration";
        if (m_HasFixedDuration != null && m_HasFixedDuration.hasMultipleDifferentValues == false)
        {
            durationLabel += m_HasFixedDuration.boolValue ? " (s)" : " (%)";
        }
        EditorGUILayout.PropertyField(m_TransitionDuration, new GUIContent(durationLabel));
        if (m_TransitionDuration.hasMultipleDifferentValues == false && m_TransitionDuration.floatValue < 0f)
        {
            m_TransitionDuration.floatValue = 0f;
        }

        // Fixed Duration
        EditorGUILayout.PropertyField(m_HasFixedDuration, new GUIContent("Fixed Duration"));

        // Exit Time
        using (new EditorGUI.DisabledScope(m_HasExitTime.hasMultipleDifferentValues == false && m_HasExitTime.boolValue == false))
        {
            EditorGUILayout.PropertyField(m_ExitTime, new GUIContent("Exit Time"));
        }
        if (m_ExitTime.hasMultipleDifferentValues == false && m_ExitTime.floatValue < 0f)
        {
            m_ExitTime.floatValue = 0f;
        }

        // 위에서 바뀐 값을 타임라인에 즉시 반영
        serializedObject.ApplyModifiedProperties();

        DrawSeparator();
        DrawTransitionTimelines();
        EditorGUILayout.Space(2);

        EditorGUILayout.EndVertical();
    }

    // ------------------------------------------------------------------
    // Transition timelines (실제 프레임 표시)
    // ------------------------------------------------------------------
    void DrawTransitionTimelines()
    {
        if (targets.Length > 1)
        {
            EditorGUILayout.HelpBox("여러 트랜지션을 동시에 선택하면 타임라인은 표시되지 않습니다.", MessageType.None);
            return;
        }

        AnimatorStateTransition transition = (AnimatorStateTransition)target;

        if (m_Controller == null)
        {
            EditorGUILayout.HelpBox("Animator Controller 를 찾지 못했습니다.", MessageType.None);
            return;
        }

        if (m_SourceState == null && m_bFromAnyState == false)
        {
            m_SourceState = FindSourceState(transition, out m_bFromAnyState);
        }

        if (m_bFromAnyState)
        {
            EditorGUILayout.HelpBox("Any State 에서 나가는 트랜지션은 원본 클립이 정해져 있지 않아 타임라인을 표시할 수 없습니다.", MessageType.None);
            return;
        }

        AnimatorState destState = transition.destinationState;
        if (m_SourceState == null || destState == null)
        {
            EditorGUILayout.HelpBox("원본/목적지가 State 가 아니라서(StateMachine, Exit 등) 타임라인을 표시할 수 없습니다.", MessageType.None);
            return;
        }

        bool bSourceIsBlendTree;
        bool bDestIsBlendTree;
        AnimationClip clipA = GetClip(m_SourceState.motion, out bSourceIsBlendTree);
        AnimationClip clipB = GetClip(destState.motion, out bDestIsBlendTree);
        if (clipA == null || clipB == null)
        {
            EditorGUILayout.HelpBox("두 State 중 Motion(클립)이 비어 있는 State 가 있습니다.", MessageType.None);
            return;
        }

        float fpsA = clipA.frameRate > 0f ? clipA.frameRate : 30f;
        float fpsB = clipB.frameRate > 0f ? clipB.frameRate : 30f;
        float lenA = Mathf.Max(clipA.length, 0.0001f);
        float lenB = Mathf.Max(clipB.length, 0.0001f);
        int framesB = Mathf.Max(1, Mathf.RoundToInt(lenB * fpsB));

        // State Speed (Multiplier 파라미터는 기본값 기준)
        bool bMultiplierA;
        bool bMultiplierB;
        float speedA = GetEffectiveSpeed(m_SourceState, out bMultiplierA);
        float speedB = GetEffectiveSpeed(destState, out bMultiplierB);
        bool bSpeedValid = speedA > 0.0001f && speedB > 0.0001f;

        string blendTreeNote = (bSourceIsBlendTree || bDestIsBlendTree) ? "  [BlendTree 는 첫 클립 기준]" : "";
        string speedText = $"A x{speedA:0.###}" + (bMultiplierA ? "*" : "") + $",  B x{speedB:0.###}" + (bMultiplierB ? "*" : "");
        EditorGUILayout.LabelField($"State Speed 반영 ({speedText})" + blendTreeNote, EditorStyles.miniBoldLabel);

        if (bSpeedValid == false)
        {
            EditorGUILayout.HelpBox("Speed 가 0 이하(정지/역재생)인 State 가 있어 타임라인을 표시할 수 없습니다.", MessageType.None);
            return;
        }

        TimelineData applied = ComputeTimeline(transition, lenA, fpsA, lenB, fpsB, speedA, speedB);

        int totalFrames = applied.framesA + framesB;
        totalFrames = Mathf.Max(totalFrames, Mathf.Max(applied.bEndFrame, applied.aEndFrame));

        DrawTimelineGraph(applied, totalFrames, clipA.name, clipB.name);
        DrawTimelineText(applied, clipA.name, clipB.name, fpsA, fpsB, framesB);

        // ---------- 안내 ----------
        if (bMultiplierA || bMultiplierB)
        {
            EditorGUILayout.Space(2);
            EditorGUILayout.LabelField("※ * 표시: Multiplier 파라미터를 기본값으로 계산했습니다. (실행 중 값이 바뀌면 달라짐)", EditorStyles.miniLabel);
        }
    }

    float GetEffectiveSpeed(AnimatorState state, out bool bUsesMultiplier)
    {
        bUsesMultiplier = false;
        float speed = state.speed;

        if (state.speedParameterActive && string.IsNullOrEmpty(state.speedParameter) == false)
        {
            AnimatorControllerParameter param = GetParameters().FirstOrDefault(p => p.name == state.speedParameter);
            if (param != null && param.type == AnimatorControllerParameterType.Float)
            {
                speed *= param.defaultFloat;
                bUsesMultiplier = true;
            }
        }
        return speed;
    }

    static TimelineData ComputeTimeline(AnimatorStateTransition transition, float lenA, float fpsA, float lenB, float fpsB, float speedA, float speedB)
    {
        TimelineData data = new TimelineData();
        data.speedA = speedA;
        data.speedB = speedB;
        data.framesA = Mathf.Max(1, Mathf.RoundToInt(lenA * fpsA));

        // 전환 시작 위치 (A 클립 시간) — Exit Time 은 비율이라 Speed 와 무관
        float startClipA = transition.exitTime * lenA;

        // 전환에 걸리는 실제 시간
        //   (s) 모드 : 그대로 초
        //   (%) 모드 : A 클립 길이 비율 → A 가 Speed 배로 재생되므로 실제 시간은 1/Speed
        data.realDuration = transition.hasFixedDuration ? transition.duration : transition.duration * lenA / speedA;

        // 그 실제 시간 동안 각 클립이 진행하는 클립 시간
        float durClipA = data.realDuration * speedA;
        float durClipB = data.realDuration * speedB;
        float offsetClipB = transition.offset * lenB;

        data.startFrame = Mathf.RoundToInt(startClipA * fpsA);
        data.endFrame = Mathf.RoundToInt((startClipA + durClipA) * fpsA);
        data.bStartFrame = data.startFrame;

        // B 의 남은 길이를 A 축으로 환산 (B 가 빠르면 짧아지고, 느리면 길어짐)
        float bRemainOnAxisA = (lenB - offsetClipB) * speedA / speedB;
        data.bEndFrame = data.startFrame + Mathf.Max(1, Mathf.RoundToInt(bRemainOnAxisA * fpsA));
        data.aEndFrame = Mathf.Max(data.framesA, data.endFrame); // Exit Time > 1 이면 A 가 루프하며 이어짐

        data.aLocalStart = data.startFrame <= data.framesA ? data.startFrame : data.startFrame % data.framesA;
        data.aLoopIndex = data.startFrame <= data.framesA ? 0 : data.startFrame / data.framesA;
        data.bLocalStart = Mathf.RoundToInt(offsetClipB * fpsB);
        data.bLocalEnd = Mathf.RoundToInt((offsetClipB + durClipB) * fpsB);
        return data;
    }

    void DrawTimelineGraph(TimelineData data, int totalFrames, string nameA, string nameB)
    {
        if (sTimelineLabelStyle == null)
        {
            sTimelineLabelStyle = new GUIStyle(EditorStyles.miniLabel) { clipping = TextClipping.Clip };
            sTimelineLabelStyle.normal.textColor = Color.white;
            sMarkerLabelStyle = new GUIStyle(EditorStyles.miniBoldLabel);
            sMarkerLabelStyle.normal.textColor = sMarkerColor;
        }

        const float rulerHeight = 16f;
        const float rowHeight = 18f;
        const float rowGap = 3f;
        const float markerLabelHeight = 16f;
        const float bottomPadding = 4f;
        float areaHeight = rulerHeight + rowGap + rowHeight + rowGap + rowHeight + rowGap + markerLabelHeight + bottomPadding;

        Rect area = GUILayoutUtility.GetRect(0f, areaHeight, GUILayout.ExpandWidth(true));
        Rect timeline = new Rect(area.x + 4f, area.y, area.width - 8f, area.height);

        Func<float, float> frameToX = f => timeline.x + (f / totalFrames) * timeline.width;

        float rulerY = timeline.y;
        float rowAY = rulerY + rulerHeight + rowGap;
        float rowBY = rowAY + rowHeight + rowGap;
        float markerLabelY = rowBY + rowHeight + rowGap;

        EditorGUI.DrawRect(new Rect(timeline.x, rulerY, timeline.width, markerLabelY - rulerY), sTimelineBgColor);

        // 눈금
        float pixelsPerFrame = timeline.width / totalFrames;
        int tickStep = GetTickStep(pixelsPerFrame, 34f);
        for (int f = 0; f < totalFrames; f += tickStep)
        {
            float x = frameToX(f);
            EditorGUI.DrawRect(new Rect(x, rulerY, 1f, markerLabelY - rulerY), sTickColor);
            GUI.Label(new Rect(x + 2f, rulerY, 40f, rulerHeight), f.ToString(), sTimelineLabelStyle);
        }
        // 마지막 프레임 번호(예: 74)
        int lastFrame = totalFrames - 1;
        float lastX = frameToX(lastFrame);
        if (lastFrame % tickStep != 0 && lastX - frameToX(lastFrame - lastFrame % tickStep) > 22f)
        {
            EditorGUI.DrawRect(new Rect(lastX, rulerY, 1f, markerLabelY - rulerY), sTickColor);
            GUI.Label(new Rect(lastX + 2f, rulerY, 40f, rulerHeight), lastFrame.ToString(), sTimelineLabelStyle);
        }

        // A 클립 바 (+ Exit Time > 1 일 때 루프 구간)
        Rect barA = new Rect(frameToX(0), rowAY, frameToX(data.framesA) - frameToX(0), rowHeight);
        EditorGUI.DrawRect(barA, sClipAColor);
        if (data.aEndFrame > data.framesA)
        {
            EditorGUI.DrawRect(new Rect(frameToX(data.framesA), rowAY, frameToX(data.aEndFrame) - frameToX(data.framesA), rowHeight), sClipALoopColor);
            for (int loop = data.framesA; loop < data.aEndFrame; loop += data.framesA)
            {
                EditorGUI.DrawRect(new Rect(frameToX(loop), rowAY, 1f, rowHeight), Color.white);
            }
        }
        GUI.Label(new Rect(barA.x + 3f, rowAY + 2f, Mathf.Max(barA.width - 6f, 0f), rowHeight), nameA, sTimelineLabelStyle);

        // B 클립 바
        Rect barB = new Rect(frameToX(data.bStartFrame), rowBY, frameToX(Mathf.Min(data.bEndFrame, totalFrames)) - frameToX(data.bStartFrame), rowHeight);
        EditorGUI.DrawRect(barB, sClipBColor);
        GUI.Label(new Rect(barB.x + 3f, rowBY + 2f, Mathf.Max(barB.width - 6f, 0f), rowHeight), nameB, sTimelineLabelStyle);

        // 전환 구간
        float startX = frameToX(data.startFrame);
        float endX = frameToX(data.endFrame);
        EditorGUI.DrawRect(new Rect(startX, rowAY, Mathf.Max(endX - startX, 1f), rowBY + rowHeight - rowAY), sTransitionColor);
        EditorGUI.DrawRect(new Rect(startX, rowAY, 1f, markerLabelY - rowAY + markerLabelHeight), sMarkerColor);
        EditorGUI.DrawRect(new Rect(endX, rowAY, 1f, markerLabelY - rowAY + markerLabelHeight), sMarkerColor);

        // 시작/끝 프레임 번호
        string startText = data.startFrame.ToString();
        string endText = data.endFrame.ToString();
        float startLabelWidth = sMarkerLabelStyle.CalcSize(new GUIContent(startText)).x;
        GUI.Label(new Rect(startX - startLabelWidth - 2f, markerLabelY, startLabelWidth + 2f, markerLabelHeight), startText, sMarkerLabelStyle);
        GUI.Label(new Rect(endX + 2f, markerLabelY, 40f, markerLabelHeight), endText, sMarkerLabelStyle);
    }

    static void DrawTimelineText(TimelineData data, string nameA, string nameB, float fpsA, float fpsB, int framesB)
    {
        EditorGUILayout.Space(2);
        EditorGUILayout.LabelField(
            $"A : 0 ~ {data.framesA - 1},  B : {data.bStartFrame} ~ {data.bEndFrame - 1}",
            EditorStyles.miniLabel);

        string aLocalText = data.aLoopIndex > 0 ? $"A {data.aLocalStart}f (루프 {data.aLoopIndex + 1}회차)" : $"A {data.aLocalStart}f";
        EditorGUILayout.LabelField(
            $"전환 :  {data.startFrame} → {data.endFrame}   ({data.endFrame - data.startFrame}f, 실제 {data.realDuration:0.###}s)     {aLocalText} → B {data.bLocalEnd}f",
            EditorStyles.miniBoldLabel);
    }

    static void DrawSeparator()
    {
        EditorGUILayout.Space(3);
        Rect rect = EditorGUILayout.GetControlRect(false, 1f);
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.6f));
        EditorGUILayout.Space(3);
    }

    static int GetTickStep(float pixelsPerFrame, float minPixels)
    {
        int[] bases = { 1, 2, 5 };
        for (int multiplier = 1; multiplier < 100000; multiplier *= 10)
        {
            foreach (int b in bases)
            {
                int step = b * multiplier;
                if (step * pixelsPerFrame >= minPixels)
                    return step;
            }
        }
        return 100000;
    }

    AnimatorState FindSourceState(AnimatorStateTransition transition, out bool bFromAnyState)
    {
        bFromAnyState = false;
        if (m_Controller == null || transition == null)
            return null;

        foreach (AnimatorControllerLayer layer in m_Controller.layers)
        {
            if (layer.stateMachine == null)
                continue;

            AnimatorState found = FindSourceStateRecursive(layer.stateMachine, transition, ref bFromAnyState);
            if (found != null || bFromAnyState)
                return found;
        }
        return null;
    }

    static AnimatorState FindSourceStateRecursive(AnimatorStateMachine stateMachine, AnimatorStateTransition transition, ref bool bFromAnyState)
    {
        if (stateMachine.anyStateTransitions.Contains(transition))
        {
            bFromAnyState = true;
            return null;
        }

        foreach (ChildAnimatorState child in stateMachine.states)
        {
            if (child.state != null && child.state.transitions.Contains(transition))
                return child.state;
        }

        foreach (ChildAnimatorStateMachine childMachine in stateMachine.stateMachines)
        {
            if (childMachine.stateMachine == null)
                continue;

            AnimatorState found = FindSourceStateRecursive(childMachine.stateMachine, transition, ref bFromAnyState);
            if (found != null || bFromAnyState)
                return found;
        }
        return null;
    }

    static AnimationClip GetClip(Motion motion, out bool bIsBlendTree)
    {
        bIsBlendTree = false;
        AnimationClip clip = motion as AnimationClip;
        if (clip != null)
            return clip;

        BlendTree tree = motion as BlendTree;
        if (tree == null)
            return null;

        bIsBlendTree = true;
        foreach (ChildMotion child in tree.children)
        {
            bool bChildIsTree;
            clip = GetClip(child.motion, out bChildIsTree);
            if (clip != null)
                return clip;
        }
        return null;
    }

    // ------------------------------------------------------------------
    // Conditions list
    // ------------------------------------------------------------------
    void BuildConditionList()
    {
        if (m_Conditions == null)
            return;

        m_ConditionList = new ReorderableList(serializedObject, m_Conditions, true, true, true, true);
        m_ConditionList.elementHeight = EditorGUIUtility.singleLineHeight + 4f;
        m_ConditionList.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Conditions");
        m_ConditionList.drawElementCallback = DrawConditionElement;
        m_ConditionList.onAddCallback = AddCondition;
    }

    AnimatorControllerParameter[] GetParameters()
    {
        if (m_Controller == null)
            return Array.Empty<AnimatorControllerParameter>();
        return m_Controller.parameters;
    }

    void DrawConditionElement(Rect rect, int index, bool bIsActive, bool bIsFocused)
    {
        SerializedProperty element = m_Conditions.GetArrayElementAtIndex(index);
        SerializedProperty eventProp = element.FindPropertyRelative("m_ConditionEvent");
        SerializedProperty modeProp = element.FindPropertyRelative("m_ConditionMode");
        SerializedProperty valueProp = element.FindPropertyRelative("m_EventTreshold"); // Unity 원본 철자 그대로

        rect.y += 2f;
        rect.height = EditorGUIUtility.singleLineHeight;

        const float spacing = 4f;
        float width = (rect.width - spacing * 2f) / 3f;
        Rect paramRect = new Rect(rect.x, rect.y, width, rect.height);
        Rect modeRect = new Rect(paramRect.xMax + spacing, rect.y, width, rect.height);
        Rect valueRect = new Rect(modeRect.xMax + spacing, rect.y, width, rect.height);

        AnimatorControllerParameter[] parameters = GetParameters();
        if (parameters.Length == 0)
        {
            EditorGUI.LabelField(rect, "Parameter does not exist in Controller");
            return;
        }

        // --- 파라미터 선택 ---
        int paramIndex = Array.FindIndex(parameters, p => p.name == eventProp.stringValue);
        string[] paramNames = parameters.Select(p => p.name).ToArray();
        int displayIndex = paramIndex;
        if (paramIndex < 0)
        {
            paramNames = paramNames.Concat(new[] { eventProp.stringValue + " (missing)" }).ToArray();
            displayIndex = paramNames.Length - 1;
        }

        EditorGUI.BeginChangeCheck();
        int newIndex = EditorGUI.Popup(paramRect, displayIndex, paramNames);
        if (EditorGUI.EndChangeCheck() && newIndex >= 0 && newIndex < parameters.Length)
        {
            AnimatorControllerParameter newParam = parameters[newIndex];
            bool bTypeChanged = paramIndex < 0 || parameters[paramIndex].type != newParam.type;

            eventProp.stringValue = newParam.name;

            AnimatorConditionMode[] newModes = GetModes(newParam.type);
            bool bModeValid = Array.IndexOf(newModes, (AnimatorConditionMode)modeProp.intValue) >= 0;
            if (bTypeChanged || bModeValid == false)
            {
                // 타입이 바뀌면 기본 모드로 (int → Equals)
                modeProp.intValue = (int)newModes[0];
            }
            paramIndex = newIndex;
        }

        if (paramIndex < 0)
            return;

        // --- 모드 / 값 ---
        AnimatorControllerParameterType type = parameters[paramIndex].type;
        AnimatorConditionMode[] modes = GetModes(type);
        int modeIndex = Array.IndexOf(modes, (AnimatorConditionMode)modeProp.intValue);
        if (modeIndex < 0)
        {
            modeIndex = 0;
            modeProp.intValue = (int)modes[0];
        }

        switch (type)
        {
            case AnimatorControllerParameterType.Int:
            modeIndex = EditorGUI.Popup(modeRect, modeIndex, sIntModeLabels);
            modeProp.intValue = (int)modes[modeIndex];
            valueProp.floatValue = EditorGUI.IntField(valueRect, Mathf.RoundToInt(valueProp.floatValue));
            break;

            case AnimatorControllerParameterType.Float:
            modeIndex = EditorGUI.Popup(modeRect, modeIndex, sFloatModeLabels);
            modeProp.intValue = (int)modes[modeIndex];
            valueProp.floatValue = EditorGUI.FloatField(valueRect, valueProp.floatValue);
            break;

            case AnimatorControllerParameterType.Bool:
            modeIndex = EditorGUI.Popup(modeRect, modeIndex, sBoolModeLabels);
            modeProp.intValue = (int)modes[modeIndex];
            break;

            case AnimatorControllerParameterType.Trigger:
            // Trigger 는 모드/값이 없음
            break;
        }
    }

    void AddCondition(ReorderableList list)
    {
        int index = m_Conditions.arraySize;
        m_Conditions.arraySize++;

        SerializedProperty element = m_Conditions.GetArrayElementAtIndex(index);
        AnimatorControllerParameter[] parameters = GetParameters();

        // 직전 조건의 파라미터를 이어서 쓰고, 없으면 첫 번째 파라미터
        AnimatorControllerParameter param = null;
        if (index > 0)
        {
            string prevName = m_Conditions.GetArrayElementAtIndex(index - 1).FindPropertyRelative("m_ConditionEvent").stringValue;
            param = parameters.FirstOrDefault(p => p.name == prevName);
        }
        if (param == null && parameters.Length > 0)
        {
            param = parameters[0];
        }

        element.FindPropertyRelative("m_ConditionEvent").stringValue = param != null ? param.name : string.Empty;
        element.FindPropertyRelative("m_ConditionMode").intValue = (int)(param != null ? GetModes(param.type)[0] : AnimatorConditionMode.If);
        element.FindPropertyRelative("m_EventTreshold").floatValue = 0f;

        list.index = index;
    }

    static AnimatorConditionMode[] GetModes(AnimatorControllerParameterType type)
    {
        switch (type)
        {
            case AnimatorControllerParameterType.Int: return sIntModes;
            case AnimatorControllerParameterType.Float: return sFloatModes;
            case AnimatorControllerParameterType.Bool: return sBoolModes;
            default: return sTriggerModes;
        }
    }

    // ------------------------------------------------------------------
    // 원래 인스펙터의 헤더 / 프리뷰 그대로 전달
    // ------------------------------------------------------------------
    protected override void OnHeaderGUI()
    {
        if (sOnHeaderGUIMethod == null)
        {
            sOnHeaderGUIMethod = typeof(Editor).GetMethod("OnHeaderGUI", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        if (m_DefaultEditor != null && sOnHeaderGUIMethod != null)
        {
            sOnHeaderGUIMethod.Invoke(m_DefaultEditor, null);
        }
        else
        {
            base.OnHeaderGUI();
        }
    }

    public override bool HasPreviewGUI()
    {
        return m_DefaultEditor != null && m_DefaultEditor.HasPreviewGUI();
    }

    public override void OnPreviewGUI(Rect r, GUIStyle background)
    {
        if (m_DefaultEditor != null) m_DefaultEditor.OnPreviewGUI(r, background);
    }

    public override void OnInteractivePreviewGUI(Rect r, GUIStyle background)
    {
        if (m_DefaultEditor != null) m_DefaultEditor.OnInteractivePreviewGUI(r, background);
    }

    public override void OnPreviewSettings()
    {
        if (m_DefaultEditor != null) m_DefaultEditor.OnPreviewSettings();
    }

    public override GUIContent GetPreviewTitle()
    {
        return m_DefaultEditor != null ? m_DefaultEditor.GetPreviewTitle() : base.GetPreviewTitle();
    }

    public override bool RequiresConstantRepaint()
    {
        return m_DefaultEditor != null && m_DefaultEditor.RequiresConstantRepaint();
    }

    public override bool UseDefaultMargins()
    {
        return m_DefaultEditor != null ? m_DefaultEditor.UseDefaultMargins() : base.UseDefaultMargins();
    }
}
