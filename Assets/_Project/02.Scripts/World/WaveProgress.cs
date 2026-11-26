using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 전투 구역의 시간 간격 소환과 웨이브별 생존 적 추적
/// </summary>
public class WaveProgress : MonoBehaviour
{
    [Header("----- 소환 연결 -----")]
    [SerializeField] CombatAreaProgress _combatAreaProgress;
    [Header("----- 웨이브 간격 -----")]
    [SerializeField, Min(0f)] float _nextWaveThreshold = 3f;
    [Header("----- 소환 재시도 -----")]
    [SerializeField, Min(1)] int _maxSpawnRetries = 5;
    [SerializeField, Min(0.1f)] float _retryInterval = 1f;

    readonly Dictionary<Enemy, int> _alive = new Dictionary<Enemy, int>();
    MapBindings _map;
    WaveSpawnData[] _waves;
    EnemySpawnManager _manager;
    int _areaIndex;
    int _nextWave;
    int _requestingIndex = -1;
    double _nextWaveRequestAt;
    bool _subscribed;

    // 위치 확보 실패 이후의 재요청 상태
    int _retryCount;
    bool _retryable;

    public event Action OnAreaCleared;
    public event Action OnSpawnFailed;
    public event Action OnSpawnAbandoned;
    public bool IsRunning { get; private set; }
    public bool HasSpawnFailure { get; private set; }
    public CombatAreaProgress CombatArea => _combatAreaProgress;

    void Update()
    {
        if (!IsRunning || HasSpawnFailure || _requestingIndex >= 0 || _nextWave >= _waves.Length ||
            Time.timeAsDouble < _nextWaveRequestAt)
            return;

        EnemySpawner spawner = _manager != null ? _manager.Spawner : null;
        CombatTarget player = spawner != null ? spawner.PlayerTarget : null;
        CharacterStatus status = player != null ? player.Status : null;
        if (status != null && status.IsInitialized && !status.IsAlive)
            return;

        if (_retryable)
            TickRetry();
        else
            RequestNextWave();
    }

    void OnDisable()
    {
        Stop();
    }

    void HandleSpawned(WaveSpawnData wave, IReadOnlyList<Enemy> enemies)
    {
        if (_requestingIndex < 0 || !ReferenceEquals(wave, _waves[_requestingIndex]))
            return;

        foreach (Enemy enemy in enemies)
            _alive.Add(enemy, _requestingIndex);
    }

    void HandleDied(Enemy enemy)
    {
        if (_alive.Remove(enemy))
            TryComplete();
    }

    void TryComplete()
    {
        // 소환 콜백 도중 구역 완료에 따른 재진입 방지
        if (!IsRunning || HasSpawnFailure || _requestingIndex >= 0 ||
            _nextWave != _waves.Length || _alive.Count != 0)
            return;

        Stop();
        OnAreaCleared?.Invoke();
    }

    void TickRetry()
    {
        _retryCount++;

        // 재요청 성공 직후 구역 완료로 추적이 해제되기 전의 기록용 값 보관
        string mapName = _map.name;
        int areaIndex = _areaIndex;
        int retryCount = _retryCount;

        if (RequestNextWave())
        {
            Debug.Log($"[Wave] {mapName} 구역 {areaIndex} 소환 재시도 {retryCount}회째 성공");
            return;
        }

        if (IsRunning && _retryable && _retryCount >= _maxSpawnRetries)
            AbandonRemainingWaves();
    }

    void AbandonRemainingWaves()
    {
        Debug.LogError(
            $"[Wave] {_map.name} 구역 {_areaIndex} 웨이브 {_nextWave} 소환 {_maxSpawnRetries}회 재시도 실패, " +
            $"남은 웨이브 {_waves.Length - _nextWave}개 생략, 생존 적 {_alive.Count}");

        // 남은 웨이브를 소환 완료로 간주하여 생존 적 처치만으로 구역 완료
        _nextWave = _waves.Length;
        _retryable = false;
        _retryCount = 0;

        OnSpawnAbandoned?.Invoke();
        TryComplete();
    }

    bool RequestNextWave()
    {
        bool failed = false;
        _requestingIndex = _nextWave;
        try
        {
            if (!_combatAreaProgress.TrySpawnWave(_map, _areaIndex, _nextWave))
            {
                // 위치 확보 실패는 실패 통지 없이 재시도 대기
                _retryable = true;
                _nextWaveRequestAt = Time.timeAsDouble + _retryInterval;
                return false;
            }

            _nextWave++;
            _retryable = false;
            _retryCount = 0;
            _nextWaveRequestAt = Time.timeAsDouble + _nextWaveThreshold;
        }
        catch
        {
            // 하위 경로의 실패 회수와 함께 이번 요청의 추적 기록 제거
            List<Enemy> failedEnemies = new List<Enemy>();
            foreach (KeyValuePair<Enemy, int> entry in _alive)
            {
                if (entry.Value == _requestingIndex)
                    failedEnemies.Add(entry.Key);
            }
            foreach (Enemy enemy in failedEnemies)
                _alive.Remove(enemy);
            HasSpawnFailure = true;
            _retryable = false;
            failed = true;
            throw;
        }
        finally
        {
            _requestingIndex = -1;
            // 실패 통지 전 현재 소환 요청 상태 정리
            if (failed)
                OnSpawnFailed?.Invoke();
        }

        TryComplete();
        return true;
    }

    /// <summary>
    /// 구역 소환 결과 구독 후 첫 웨이브 요청
    /// </summary>
    /// <param name="map">현재 맵</param>
    /// <param name="areaIndex">진입한 전투 구역 순번</param>
    public void BeginArea(MapBindings map, int areaIndex)
    {
        if (IsRunning)
            throw new InvalidOperationException("이전 구역 완료 또는 중단 필요");
        if (_combatAreaProgress == null || _combatAreaProgress.SpawnManager == null ||
            map == null || !isActiveAndEnabled || float.IsNaN(_nextWaveThreshold) ||
            float.IsInfinity(_nextWaveThreshold) || _nextWaveThreshold < 0f)
            throw new InvalidOperationException("활성 진행 컴포넌트와 유효한 소환 설정 필요");

        _waves = map.GetCombatArea(areaIndex).SpawnData.WaveSpawnDatas;
        if (_waves == null || _waves.Length == 0)
            throw new InvalidOperationException("전투 구역의 웨이브 설정 필요");
        _map = map;
        _areaIndex = areaIndex;
        _nextWave = 0;
        HasSpawnFailure = false;
        _retryable = false;
        _retryCount = 0;
        _alive.Clear();
        _manager = _combatAreaProgress.SpawnManager;
        _manager.OnWaveSpawned += HandleSpawned;
        _manager.OnEnemyDied += HandleDied;
        _subscribed = true;
        IsRunning = true;
        RequestNextWave();
    }

    /// <summary>
    /// 처치나 완료를 발행하지 않는 구역 추적 중단
    /// </summary>
    public void Stop()
    {
        IsRunning = false;
        if (_subscribed && _manager != null)
        {
            _manager.OnWaveSpawned -= HandleSpawned;
            _manager.OnEnemyDied -= HandleDied;
        }
        _subscribed = false;
        _manager = null;
        _map = null;
        _waves = null;
        _alive.Clear();
        HasSpawnFailure = false;
        _retryable = false;
        _retryCount = 0;
        _requestingIndex = -1;
        _nextWaveRequestAt = 0d;
    }
}
