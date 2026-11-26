using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Scenario = EnemyMovementTestRunner.Scenario;

/// <summary>
/// 적 이동 테스트의 적과 시나리오 선택 및 이동 상태 표시
/// </summary>
[DisallowMultipleComponent]
public class EnemyMovementTestHud : MonoBehaviour
{
    const float PathSampleInterval = 0.15f;
    const float LineWidth = 2f;
    const float EnemyListHeight = 154f;
    const string ContentSuffix = "_EnemyContent";
    static readonly Vector3 OverlayOffset = Vector3.up * 0.15f;
    static readonly Color PathColor = new Color(1f, 0.82f, 0.24f);
    static readonly Color FacingColor = new Color(0.40f, 0.92f, 1f);
    static readonly Color VelocityColor = new Color(0.62f, 1f, 0.48f);
    static readonly Color TargetColor = new Color(1f, 0.62f, 0.94f);

    [Header("----- 테스트 표시 연결 -----")]
    [SerializeField] EnemyMovementTestRunner _runner;
    [SerializeField] Camera _camera;

    readonly Vector3[] _pathCorners = new Vector3[32];
    string[] _enemyNames;
    Vector2 _enemyListScroll;
    int _pathCornerCount;
    float _nextPathSampleTime;
    bool _showEnemyList;
    bool _showOverlay = true;

    void Awake()
    {
        if (_runner == null || _camera == null)
            throw new MissingReferenceException($"{name}: 이동 테스트 실행기와 카메라 연결 필요");
    }

    void OnGUI()
    {
        bool ready = _runner.IsReady;
        if (ready)
        {
            HandleShortcut(Event.current);
            if (Event.current.type == EventType.Repaint && _showOverlay)
                DrawOverlay(_runner.Agent);
        }

        bool showEnemyList = ready && _showEnemyList;
        float panelHeight = showEnemyList ? 250f + EnemyListHeight : 250f;
        GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Min(404f, Screen.width - 24f), panelHeight), GUI.skin.box);
        GUILayout.Label("적 이동 테스트");
        if (ready)
            DrawEnemySelector(showEnemyList);
        DrawScenarioButtons(ready);

        if (ready)
            DrawTelemetry(_runner.AI, _runner.Agent);
        else
            GUILayout.Label("테스트 준비 중");

        _showOverlay = GUILayout.Toggle(_showOverlay, "경로와 방향 표시");
        DrawLegend();

        GUILayout.Space(4f);
        GUILayout.Label("재생 중 Inspector에서 이동 설정을 조정할 수 있습니다.");
        GUILayout.Label("Unity 상단의 일시정지와 프레임 전진으로 자세를 확인하세요.");
        GUILayout.EndArea();
    }

    void DrawEnemySelector(bool showEnemyList)
    {
        if (_enemyNames == null)
            CacheEnemyNames();

        int selectedIndex = _runner.SelectedEnemyIndex;
        int nextIndex = selectedIndex;
        int count = _enemyNames.Length;

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("〈", GUILayout.Width(28f)))
            nextIndex = (selectedIndex + count - 1) % count;
        if (GUILayout.Button($"{_enemyNames[selectedIndex]}  {selectedIndex + 1}/{count} ▾"))
            _showEnemyList = !_showEnemyList;
        if (GUILayout.Button("〉", GUILayout.Width(28f)))
            nextIndex = (selectedIndex + 1) % count;
        GUILayout.EndHorizontal();

        if (showEnemyList)
        {
            _enemyListScroll = GUILayout.BeginScrollView(_enemyListScroll, GUILayout.Height(EnemyListHeight));
            int listIndex = GUILayout.SelectionGrid(selectedIndex, _enemyNames, 1);
            GUILayout.EndScrollView();

            if (listIndex != selectedIndex)
                nextIndex = listIndex;
        }

        if (nextIndex == selectedIndex) return;

        _runner.SelectEnemy(nextIndex);
        _showEnemyList = false;
        ResetPathOverlay();
    }

    void CacheEnemyNames()
    {
        IReadOnlyList<EnemyDefinition> definitions = _runner.EnemyDefinitions;
        _enemyNames = new string[definitions.Count];
        for (int index = 0; index < definitions.Count; index++)
        {
            string contentName = definitions[index].Prefab.name;
            _enemyNames[index] = contentName.EndsWith(ContentSuffix, StringComparison.Ordinal)
                ? contentName.Substring(0, contentName.Length - ContentSuffix.Length)
                : contentName;
        }
    }

    void DrawScenarioButtons(bool ready)
    {
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && ready;
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("1 직진")) RunScenario(Scenario.Straight);
        if (GUILayout.Button("2 90도")) RunScenario(Scenario.Turn90);
        if (GUILayout.Button("3 180도")) RunScenario(Scenario.Turn180);
        if (GUILayout.Button("4 대치")) RunScenario(Scenario.Confrontation);
#if UNITY_EDITOR
        if (GUILayout.Button("5 대치 고정")) RunScenario(Scenario.ConfrontationPreview);
#endif
        if (GUILayout.Button("6 랜덤 이동")) RunScenario(Scenario.RandomMovement);
        GUILayout.EndHorizontal();
        GUI.enabled = wasEnabled;
    }

    void HandleShortcut(Event guiEvent)
    {
        if (guiEvent.type != EventType.KeyDown || guiEvent.alt || guiEvent.control || guiEvent.command)
            return;

        switch (guiEvent.keyCode)
        {
            case KeyCode.Alpha1:
            case KeyCode.Keypad1:
                RunScenario(Scenario.Straight);
                break;
            case KeyCode.Alpha2:
            case KeyCode.Keypad2:
                RunScenario(Scenario.Turn90);
                break;
            case KeyCode.Alpha3:
            case KeyCode.Keypad3:
                RunScenario(Scenario.Turn180);
                break;
            case KeyCode.Alpha4:
            case KeyCode.Keypad4:
                RunScenario(Scenario.Confrontation);
                break;
#if UNITY_EDITOR
            case KeyCode.Alpha5:
            case KeyCode.Keypad5:
                RunScenario(Scenario.ConfrontationPreview);
                break;
#endif
            case KeyCode.Alpha6:
            case KeyCode.Keypad6:
                RunScenario(Scenario.RandomMovement);
                break;
            default:
                return;
        }
        guiEvent.Use();
    }

    void RunScenario(Scenario scenario)
    {
        ResetPathOverlay();
        _runner.RunScenario(scenario);
    }

    void ResetPathOverlay()
    {
        _pathCornerCount = 0;
        _nextPathSampleTime = 0f;
    }

    void DrawTelemetry(EnemyAI ai, NavMeshAgent agent)
    {
        string scenarioName = _runner.CurrentScenario switch
        {
            Scenario.Straight => "직진",
            Scenario.Turn90 => "90도 회전",
            Scenario.Turn180 => "180도 방향 전환",
            Scenario.Confrontation => "대치",
#if UNITY_EDITOR
            Scenario.ConfrontationPreview => "대치 고정 (공격 보류)",
#endif
            Scenario.RandomMovement => "랜덤 이동",
            _ => "—"
        };
        GUILayout.Label($"시나리오 {scenarioName}  |  AI {ai.CurrentState}");

        if (agent.isActiveAndEnabled == false || agent.isOnNavMesh == false)
        {
            GUILayout.Label("NavMesh 연결 대기 중");
            return;
        }

        Vector3 velocity = agent.velocity;
        float speed = new Vector2(velocity.x, velocity.z).magnitude;
        float facing = agent.transform.eulerAngles.y;
        GUILayout.Label($"실제 속도 {speed:F2} / 제한 {agent.speed:F2} m/s  |  몸 방향 {facing:F0}°");

        if (agent.pathPending)
            GUILayout.Label("경로 계산 중");
        else if (agent.hasPath)
            GUILayout.Label($"남은 경로 {agent.remainingDistance:F2} m  |  {agent.pathStatus}");
        else
            GUILayout.Label("경로 없음");
    }

    void DrawLegend()
    {
        Color previousColor = GUI.contentColor;
        GUILayout.BeginHorizontal();
        GUI.contentColor = PathColor;
        GUILayout.Label("경로 / 목적지");
        GUI.contentColor = FacingColor;
        GUILayout.Label("몸 방향");
        GUI.contentColor = VelocityColor;
        GUILayout.Label("실제 이동");
        GUI.contentColor = TargetColor;
        GUILayout.Label("대치 대상");
        GUILayout.EndHorizontal();
        GUI.contentColor = previousColor;
    }

    void DrawOverlay(NavMeshAgent agent)
    {
        if (agent.isActiveAndEnabled == false || agent.isOnNavMesh == false)
            return;

        Vector3 origin = agent.transform.position + OverlayOffset;
        DrawPath(agent, origin);
        DrawArrow(origin, Vector3.ProjectOnPlane(agent.transform.forward, Vector3.up) * 1.5f, FacingColor);

        Vector3 velocity = Vector3.ProjectOnPlane(agent.velocity, Vector3.up);
        DrawArrow(origin, Vector3.ClampMagnitude(velocity * 0.6f, 2.5f), VelocityColor);

        CombatTarget target = _runner.Target;
        if (_runner.IsConfrontationScenario && target != null && target.IsAlive)
            DrawMarker(target.Position + OverlayOffset, TargetColor);
    }

    void DrawPath(NavMeshAgent agent, Vector3 origin)
    {
        if (agent.pathPending || agent.hasPath == false || agent.isPathStale)
        {
            _pathCornerCount = 0;
            _nextPathSampleTime = 0f;
            return;
        }

        // Agent 경로 사본은 제한된 주기로 조회하고 코너 버퍼는 재사용
        if (Time.unscaledTime >= _nextPathSampleTime)
        {
            _pathCornerCount = Mathf.Min(agent.path.GetCornersNonAlloc(_pathCorners), _pathCorners.Length);
            _nextPathSampleTime = Time.unscaledTime + PathSampleInterval;
        }

        Vector3 previous = origin;
        for (int i = 1; i < _pathCornerCount; i++)
        {
            Vector3 corner = _pathCorners[i] + OverlayOffset;
            DrawLine(previous, corner, PathColor);
            previous = corner;
        }

        DrawMarker(agent.destination + OverlayOffset, PathColor);
    }

    void DrawArrow(Vector3 origin, Vector3 displacement, Color color)
    {
        float length = displacement.magnitude;
        if (length < 0.05f) return;

        Vector3 direction = displacement / length;
        Vector3 end = origin + displacement;
        float headLength = Mathf.Min(length * 0.4f, 0.25f);
        Vector3 headBase = end - direction * headLength;
        Vector3 wing = Vector3.Cross(Vector3.up, direction) * (headLength * 0.6f);
        DrawLine(origin, end, color);
        DrawLine(end, headBase - wing, color);
        DrawLine(end, headBase + wing, color);
    }

    void DrawMarker(Vector3 center, Color color)
    {
        Vector3 offsetX = Vector3.right * 0.25f;
        Vector3 offsetZ = Vector3.forward * 0.25f;
        DrawLine(center - offsetX, center + offsetX, color);
        DrawLine(center - offsetZ, center + offsetZ, color);
    }

    void DrawLine(Vector3 from, Vector3 to, Color color)
    {
        Vector3 start = _camera.WorldToScreenPoint(from);
        Vector3 end = _camera.WorldToScreenPoint(to);
        if (start.z < _camera.nearClipPlane || end.z < _camera.nearClipPlane) return;

        Vector2 startGui = new Vector2(start.x, Screen.height - start.y);
        Vector2 delta = new Vector2(end.x, Screen.height - end.y) - startGui;
        if (delta.sqrMagnitude < 1f) return;

        Matrix4x4 originalMatrix = GUI.matrix;
        Color originalColor = GUI.color;
        GUI.color = color;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, startGui);
        GUI.DrawTexture(new Rect(startGui.x, startGui.y - LineWidth * 0.5f, delta.magnitude, LineWidth), Texture2D.whiteTexture);
        GUI.matrix = originalMatrix;
        GUI.color = originalColor;
    }
}
