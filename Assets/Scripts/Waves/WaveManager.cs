using System;
using System.Collections;
using System.Collections.Generic;
using SpartaDefense.Core;
using SpartaDefense.Enemies;
using SpartaDefense.Grid;
using UnityEngine;

namespace SpartaDefense.Waves
{
    /// <summary>
    /// Master controller for game progression. Coordinates wave timelines, instantiates enemies,
    /// tracks enemy lifetimes, and broadcasts game-state events (win, lose, progress).
    /// Decoupled from presentation using events.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WaveManager : MonoBehaviour
    {
        public static WaveManager Instance { get; private set; }

        [Header("Grid Reference")]
        [SerializeField] private GridManager grid;

        [Header("Wave Progression")]
        [Tooltip("Ordered sequence of waves for this level.")]
        [SerializeField] private List<WaveData> waves = new List<WaveData>();
        [Tooltip("Seconds to wait between clearing one wave and starting the next.")]
        [SerializeField, Min(1f)] private float timeBetweenWaves = 5f;
        [Tooltip("World X coordinate where enemies are spawned. Should be just off-screen to the right.")]
        [SerializeField] private float spawnXPosition = 7.5f;

        // --- State events ---
        public event Action<int, int> OnWaveChanged; // (currentWaveIndex, totalWavesCount)
        public event Action<float> OnWaveProgressChanged; // (percentage: 0f to 1f)
        public event Action OnLevelCompleted;
        public event Action OnLevelFailed;

        private int _currentWaveIndex = -1;
        private int _totalSpawnsInCurrentWave;
        private int _spawnedCountInCurrentWave;
        private int _killedCountInCurrentWave;
        private bool _isLevelEnded;

        private readonly List<Enemy> _activeEnemies = new List<Enemy>();
        private Coroutine _waveCoroutine;

        public int CurrentWaveIndex => _currentWaveIndex;
        public int TotalWavesCount => waves.Count;
        public bool IsLevelEnded => _isLevelEnded;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (grid == null)
            {
                grid = FindAnyObjectByType<GridManager>();
            }

            StartLevel();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Starts the level, resetting parameters and booting the first wave.</summary>
        public void StartLevel()
        {
            _isLevelEnded = false;
            _currentWaveIndex = 0;
            _activeEnemies.Clear();

            if (waves.Count > 0)
            {
                StartWave(_currentWaveIndex);
            }
            else
            {
                Debug.LogWarning("No wave data configured in WaveManager.");
            }
        }

        private void StartWave(int waveIndex)
        {
            if (waveIndex < 0 || waveIndex >= waves.Count)
            {
                return;
            }

            _currentWaveIndex = waveIndex;
            OnWaveChanged?.Invoke(_currentWaveIndex + 1, waves.Count);
            OnWaveProgressChanged?.Invoke(0f);

            _totalSpawnsInCurrentWave = waves[waveIndex].Spawns.Count;
            _spawnedCountInCurrentWave = 0;
            _killedCountInCurrentWave = 0;

            if (_waveCoroutine != null)
            {
                StopCoroutine(_waveCoroutine);
            }
            _waveCoroutine = StartCoroutine(RunWaveSpawning(waves[waveIndex]));
        }

        private IEnumerator RunWaveSpawning(WaveData wave)
        {
            foreach (EnemySpawnEntry spawn in wave.Spawns)
            {
                if (spawn.SpawnDelay > 0f)
                {
                    yield return new WaitForSeconds(spawn.SpawnDelay);
                }

                if (_isLevelEnded)
                {
                    yield break;
                }

                SpawnEnemy(spawn);
            }
        }

        private void SpawnEnemy(EnemySpawnEntry spawn)
        {
            if (spawn.EnemyData == null || spawn.EnemyData.Prefab == null || grid == null)
            {
                return;
            }

            // Resolve target lane. Use random lane if set to -1.
            int lane = spawn.Lane;
            if (lane < 0 || lane >= grid.Rows)
            {
                lane = UnityEngine.Random.Range(0, grid.Rows);
            }

            // Calculate spawn position
            float laneY = grid.GetWorldPosition(lane, 0).y;
            Vector2 spawnPos = new Vector2(spawnXPosition, laneY);

            GameObject enemyObject = Instantiate(spawn.EnemyData.Prefab, spawnPos, Quaternion.identity);
            Enemy enemy = enemyObject.GetComponent<Enemy>();

            if (enemy == null)
            {
                Destroy(enemyObject);
                return;
            }

            enemy.Setup(spawn.EnemyData, lane);
            enemy.OnEnemyDied += HandleEnemyDied;
            enemy.OnReachedBase += HandleEnemyReachedBase;

            _activeEnemies.Add(enemy);
            _spawnedCountInCurrentWave++;
            UpdateProgress();
        }

        private void HandleEnemyDied(Enemy enemy)
        {
            enemy.OnEnemyDied -= HandleEnemyDied;
            enemy.OnReachedBase -= HandleEnemyReachedBase;

            _activeEnemies.Remove(enemy);
            _killedCountInCurrentWave++;
            UpdateProgress();

            // Check if the current wave is fully cleared.
            if (_spawnedCountInCurrentWave >= _totalSpawnsInCurrentWave && _activeEnemies.Count == 0)
            {
                StartNextWaveFlow();
            }
        }

        private void HandleEnemyReachedBase(Enemy enemy)
        {
            if (_isLevelEnded)
            {
                return;
            }

            _isLevelEnded = true;
            OnLevelFailed?.Invoke();
            Debug.Log("LEVEL FAILED: An enemy has penetrated the Spartan defenses!");

            if (_waveCoroutine != null)
            {
                StopCoroutine(_waveCoroutine);
            }

            // Cleanup active enemies
            foreach (Enemy activeEnemy in _activeEnemies)
            {
                if (activeEnemy != null)
                {
                    activeEnemy.OnEnemyDied -= HandleEnemyDied;
                    activeEnemy.OnReachedBase -= HandleEnemyReachedBase;
                }
            }
        }

        private void UpdateProgress()
        {
            if (_totalSpawnsInCurrentWave == 0) return;

            // Progress formula: weight spawns as 50% and kills as 50% for a smooth progress bar.
            float spawnProgress = (float)_spawnedCountInCurrentWave / _totalSpawnsInCurrentWave;
            float killProgress = (float)_killedCountInCurrentWave / _totalSpawnsInCurrentWave;
            float totalProgress = (spawnProgress + killProgress) * 0.5f;

            OnWaveProgressChanged?.Invoke(totalProgress);
        }

        private void StartNextWaveFlow()
        {
            if (_currentWaveIndex + 1 < waves.Count)
            {
                StartCoroutine(TransitionToNextWave());
            }
            else
            {
                _isLevelEnded = true;
                OnLevelCompleted?.Invoke();
                Debug.Log("LEVEL COMPLETED: All Spartan waves have been victoriously repelled!");
            }
        }

        private IEnumerator TransitionToNextWave()
        {
            yield return new WaitForSeconds(timeBetweenWaves);
            if (!_isLevelEnded)
            {
                StartWave(_currentWaveIndex + 1);
            }
        }
    }
}