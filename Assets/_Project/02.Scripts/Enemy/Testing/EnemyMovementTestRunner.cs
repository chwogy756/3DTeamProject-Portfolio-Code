using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>
/// 이동 테스트 씬의 NavMesh 생성과 적 초기화 및 더미 이동
/// </summary>
[DisallowMultipleComponent]
public class EnemyMovementTestRunner : MonoBehaviour
{
    /// <summary>
    /// 적 이동 관찰에 사용할 더미 경로
    /// </summary>
    public enum Scenario
    {
        Straight,
        Turn90,
        Turn180,
        Confrontation,
#if UNITY_EDITOR
        ConfrontationPreview,
#endif
        RandomMovement
    }

    const string DefaultEnemyId = "Troll_Epic";
    const float TargetMoveSpeed = 2.5f;
    const float TurnCueDistance = 1f;
    const float NavigationSampleDistance = 0.5f;
    const float RandomMovementRadius = 6f;
    const float MinimumRandomMoveDistance = 2f;
    const float MaximumRandomMoveDistance = 5f;
    const float MinimumRandomPause = 0.5f;
    const float MaximumRandomPause = 1.2f;
    const int RandomDestinationAttempts = 12;
    static readonly Vector3 _pursuitTargetStart = new Vector3(0f, 0f, 8.5f);

    [Header("----- 테스트 씬 연결 -----")]
    [SerializeField] BoxCollider _floor;
    [SerializeField] Enemy _enemy;
    [SerializeField] EnemyAI _ai;
    [SerializeField] NavMeshAgent _agent;
    [SerializeField] EnemyPool _enemyPool;
    [SerializeField] CombatTarget _target;
    [SerializeField] CombatEffect _effects;

    readonly List<EnemyDefinition> _enemyDefinitions = new List<EnemyDefinition>();
    NavMeshData _floorNavigation;
    NavMeshDataInstance _floorNavigationInstance;
    Vector3 _enemyStart;
    Vector3 _targetDestination;
    float _randomPauseRemaining;
    bool _turnPending;
    bool _initialized;

    public Scenario CurrentScenario { get; private set; }
    public IReadOnlyList<EnemyDefinition> EnemyDefinitions => _enemyDefinitions;
    public int SelectedEnemyIndex { get; private set; }
    public EnemyAI AI => _ai;
    public NavMeshAgent Agent => _agent;
    public CombatTarget Target => _target;
    public bool IsReady => _initialized && isActiveAndEnabled;
    public bool IsConfrontationScenario => CurrentScenario switch
    {
        Scenario.Confrontation => true,
#if UNITY_EDITOR
        Scenario.ConfrontationPreview => true,
#endif
        _ => false
    };

    void Start()
    {
        ValidateReferences();
        LoadEnemyDefinitions();

        int defaultIndex = _enemyDefinitions.FindIndex(definition => definition.EnemyId == DefaultEnemyId);
        if (defaultIndex < 0)
            throw new InvalidOperationException($"{name}: 적 목록에 기본 적 {DefaultEnemyId} 등록 필요");

        BuildFloorNavigation();
        ResetScenario(Scenario.RandomMovement, defaultIndex);
        _initialized = true;
    }

    void Update()
    {
        if (!_initialized || Time.deltaTime <= 0f)
            return;

        if (CurrentScenario == Scenario.RandomMovement)
        {
            TickRandomMovement(Time.deltaTime);
            return;
        }

        if (CurrentScenario == Scenario.Straight)
        {
            _target.ActorTransform.position = Vector3.MoveTowards(
                _target.Position, _targetDestination, TargetMoveSpeed * Time.deltaTime);
        }

        // 추적이 시작된 뒤 더미 위치를 바꾸어 진행 방향 전환 유도
        if (_turnPending && _ai.IsMoving && _enemy.transform.position.z - _enemyStart.z >= TurnCueDistance)
        {
            _target.ActorTransform.position = _targetDestination;
            _turnPending = false;
        }
    }

    void TickRandomMovement(float deltaTime)
    {
        if (_randomPauseRemaining > 0f)
        {
            _randomPauseRemaining -= deltaTime;
            if (_randomPauseRemaining > 0f) return;
        }

        Vector3 position = _target.Position;
        if (position.Equals(_targetDestination))
        {
            if (!TryChooseRandomDestination(position, out Vector3 destination))
            {
                _randomPauseRemaining = MinimumRandomPause;
                return;
            }

            _targetDestination = destination;
        }

        Vector3 next = Vector3.MoveTowards(position, _targetDestination, TargetMoveSpeed * deltaTime);
        _target.ActorTransform.position = next;
        if (next.Equals(_targetDestination))
            _randomPauseRemaining = Random.Range(MinimumRandomPause, MaximumRandomPause);
    }

    bool TryChooseRandomDestination(Vector3 position, out Vector3 destination)
    {
        Bounds bounds = _floor.bounds;
        Vector3 center = bounds.center;
        float radius = Mathf.Clamp(Mathf.Min(bounds.extents.x, bounds.extents.z) - 1f, 0f, RandomMovementRadius);
        NavMeshQueryFilter filter = CreateNavigationFilter();

        for (int attempt = 0; attempt < RandomDestinationAttempts; attempt++)
        {
            float angle = Random.Range(0f, 2f * Mathf.PI);
            float distance = Random.Range(MinimumRandomMoveDistance, MaximumRandomMoveDistance);
            Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            if (!NavMesh.SamplePosition(position + offset, out NavMeshHit hit, NavigationSampleDistance, filter))
                continue;

            // 적의 추적을 관찰할 수 있는 평지 중앙 범위와 이동 거리 검사
            Vector2 fromCenter = new Vector2(hit.position.x - center.x, hit.position.z - center.z);
            Vector2 move = new Vector2(hit.position.x - position.x, hit.position.z - position.z);
            if (fromCenter.sqrMagnitude > radius * radius ||
                move.sqrMagnitude < MinimumRandomMoveDistance * MinimumRandomMoveDistance ||
                move.sqrMagnitude > MaximumRandomMoveDistance * MaximumRandomMoveDistance ||
                NavMesh.Raycast(position, hit.position, out _, filter))
            {
                continue;
            }

            destination = hit.position;
            return true;
        }

        destination = default;
        return false;
    }

    void OnDestroy()
    {
        if (_floorNavigationInstance.valid)
            _floorNavigationInstance.Remove();

        if (_floorNavigation != null)
            Destroy(_floorNavigation);
    }

    void ValidateReferences()
    {
        List<string> missing = new List<string>();
        AddMissingReference(missing, _floor, nameof(_floor));
        AddMissingReference(missing, _enemy, nameof(_enemy));
        AddMissingReference(missing, _ai, nameof(_ai));
        AddMissingReference(missing, _agent, nameof(_agent));
        AddMissingReference(missing, _enemyPool, nameof(_enemyPool));
        AddMissingReference(missing, _target, nameof(_target));
        AddMissingReference(missing, _effects, nameof(_effects));
        if (missing.Count > 0)
        {
            throw new MissingReferenceException($"{name}: 씬에 연결되지 않은 필드 {string.Join(", ", missing)}");
        }

        if (_enemy.gameObject.activeSelf || !_ai.transform.IsChildOf(_enemy.transform) ||
            _agent.transform != _enemy.transform)
        {
            throw new InvalidOperationException($"{name}: 비활성 적과 같은 적의 AI 및 NavMeshAgent 연결 필요");
        }

        if (!_floor.enabled || !_floor.gameObject.activeInHierarchy || !_effects.isActiveAndEnabled ||
            _target.ActorTransform == null || _target.Status == null || !_target.IsAlive || _target.Team != CombatTeam.Player)
        {
            throw new InvalidOperationException($"{name}: 활성 바닥, 이펙트 재생기, 초기화된 플레이어 더미 필요");
        }
    }

    static void AddMissingReference(List<string> missing, UnityEngine.Object reference, string fieldName)
    {
        if (reference == null)
            missing.Add(fieldName);
    }

    void LoadEnemyDefinitions()
    {
        HashSet<string> enemyIds = new HashSet<string>(StringComparer.Ordinal);
        EnemyWorldType[] worlds = { EnemyWorldType.World1, EnemyWorldType.World2 };
        foreach (EnemyWorldType world in worlds)
        {
            foreach (EnemyRankType rank in Enum.GetValues(typeof(EnemyRankType)))
            {
                foreach (EnemyDefinition definition in _enemyPool.GetEnemyDefinitions(world, rank))
                {
                    if (definition.Prefab == null || string.IsNullOrWhiteSpace(definition.EnemyId))
                        throw new InvalidOperationException($"{definition.name}: 적 Content 프리팹과 EnemyId 필요");

                    if (!enemyIds.Add(definition.EnemyId))
                        throw new InvalidOperationException($"{name}: EnemyId {definition.EnemyId} 중복 등록");

                    _enemyDefinitions.Add(definition);
                }
            }
        }

        _enemyDefinitions.Sort((left, right) => StringComparer.Ordinal.Compare(left.Prefab.name, right.Prefab.name));
    }

    void BuildFloorNavigation()
    {
        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(_agent.agentTypeID);
        if (settings.agentTypeID == -1)
            throw new InvalidOperationException($"{name}: 적 NavMeshAgent 유형에 맞는 빌드 설정 필요");

        Transform floorTransform = _floor.transform;
        Vector3 scale = floorTransform.lossyScale;
        Vector3 absoluteScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        NavMeshBuildSource floorSource = new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Box,
            transform = Matrix4x4.TRS(floorTransform.TransformPoint(_floor.center), floorTransform.rotation, Vector3.one),
            size = Vector3.Scale(_floor.size, absoluteScale),
            area = 0
        };

        Bounds bounds = _floor.bounds;
        bounds.Expand(settings.agentHeight + 1f);
        List<NavMeshBuildSource> sources = new List<NavMeshBuildSource> { floorSource };
        _floorNavigation = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
        if (_floorNavigation == null)
            throw new InvalidOperationException($"{name}: 테스트 바닥 NavMesh 생성 실패");

        _floorNavigationInstance = NavMesh.AddNavMeshData(_floorNavigation);
        if (!_floorNavigationInstance.valid)
            throw new InvalidOperationException($"{name}: 테스트 바닥 NavMesh 등록 실패");
    }

    NavMeshQueryFilter CreateNavigationFilter()
    {
        return new NavMeshQueryFilter
        {
            agentTypeID = _agent.agentTypeID,
            areaMask = _agent.areaMask
        };
    }

    Vector3 GetScenarioPosition(Vector3 offset)
    {
        Bounds floorBounds = _floor.bounds;
        Vector3 center = floorBounds.center;
        center.y = floorBounds.max.y;
        NavMeshQueryFilter filter = CreateNavigationFilter();

        if (!NavMesh.SamplePosition(center + offset, out NavMeshHit hit, NavigationSampleDistance, filter))
            throw new InvalidOperationException($"{name}: 시나리오 위치 {offset}에 대응하는 바닥 NavMesh 필요");

        return hit.position;
    }

    void ResetScenario(Scenario scenario, int enemyIndex)
    {
        Vector3 enemyOffset = Vector3.zero;
        Vector3 targetOffset = _pursuitTargetStart;
        Vector3 destinationOffset;
        switch (scenario)
        {
            case Scenario.RandomMovement:
                targetOffset = new Vector3(0f, 0f, 4f);
                destinationOffset = targetOffset;
                break;
            case Scenario.Straight:
                destinationOffset = new Vector3(0f, 0f, 11.5f);
                break;
            case Scenario.Turn90:
                destinationOffset = new Vector3(8.5f, 0f, TurnCueDistance);
                break;
            case Scenario.Turn180:
                destinationOffset = new Vector3(0f, 0f, -7.5f);
                break;
            case Scenario.Confrontation:
#if UNITY_EDITOR
            case Scenario.ConfrontationPreview:
#endif
                enemyOffset = new Vector3(-2.3f, 0f, 0f);
                targetOffset = Vector3.zero;
                destinationOffset = targetOffset;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        Vector3 enemyStart = GetScenarioPosition(enemyOffset);
        Vector3 targetStart = GetScenarioPosition(targetOffset);
        Vector3 targetDestination = targetOffset.Equals(destinationOffset)
            ? targetStart
            : GetScenarioPosition(destinationOffset);
        EnemyDefinition definition = _enemyDefinitions[enemyIndex];
        CharacterStatValues stats = new CharacterStatValues(
            definition.MaxHealth, definition.AttackPower, definition.Defense,
            definition.SpellPower, definition.MoveSpeed, definition.BaseAttackSpeed,
            definition.CriticalChance, definition.CriticalDamageMultiplier);
        EnemyDifficultyDefinition difficulty = new EnemyDifficultyDefinition(definition.EnemyId, stats, 0f, 0f, 0f);

        // 적을 비활성화한 뒤 이전 공격과 외형을 정리하고 같은 초기화 경로로 재시작
        _enemy.gameObject.SetActive(false);
        if (_enemy.Definition != null)
            _enemy.Clear();

        _target.Status.InitializeActor(_target.Status.Definition);
        _target.ActorTransform.position = targetStart;
        Quaternion facing = Quaternion.LookRotation(targetOffset - enemyOffset, Vector3.up);
        _enemy.transform.SetPositionAndRotation(enemyStart, facing);
        _enemy.Init(definition, difficulty, _target, _effects);
#if UNITY_EDITOR
        _ai.SetConfrontationPreview(scenario == Scenario.ConfrontationPreview);
#endif
        _enemy.gameObject.SetActive(true);

        _enemyStart = enemyStart;
        _targetDestination = targetDestination;
        _randomPauseRemaining = 0f;
        _turnPending = scenario == Scenario.Turn90 || scenario == Scenario.Turn180;
        CurrentScenario = scenario;
        SelectedEnemyIndex = enemyIndex;
    }

    /// <summary>
    /// 적과 더미를 초기 위치로 옮겨 지정한 시나리오 시작
    /// </summary>
    /// <param name="scenario">실행할 더미 이동 시나리오</param>
    public void RunScenario(Scenario scenario)
    {
        if (!IsReady)
            throw new InvalidOperationException($"{name}: 테스트 씬 초기화 완료 필요");

        ResetScenario(scenario, SelectedEnemyIndex);
    }

    /// <summary>
    /// 선택한 적으로 현재 시나리오 재시작
    /// </summary>
    /// <param name="index">적 목록의 선택 위치</param>
    public void SelectEnemy(int index)
    {
        if (!IsReady)
            throw new InvalidOperationException($"{name}: 테스트 씬 초기화 완료 필요");

        if (index < 0 || index >= _enemyDefinitions.Count)
            throw new ArgumentOutOfRangeException(nameof(index));

        if (index != SelectedEnemyIndex)
            ResetScenario(CurrentScenario, index);
    }
}
