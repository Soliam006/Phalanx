using System;
using System.Collections.Generic;
using ScriptableObjects;
using UnityEngine;

namespace SpartaDefense.Waves
{
    /// <summary>
    /// Immutable, data-driven definition of a single battle wave.
    /// Specifies a sequence of enemy spawns, their timing, and lane placement.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveData", menuName = "Sparta Defense/Wave Data")]
    public sealed class WaveData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string waveName = "Wave 1";
        [Tooltip("Is this wave a boss wave? (Affects UI / music)")]
        [SerializeField] private bool isBossWave = false;

        [Header("Spawns")]
        [Tooltip("Ordered list of enemy spawns in this wave. Spawns execute sequentially based on their relative delay.")]
        [SerializeField] private List<EnemySpawnEntry> spawns = new List<EnemySpawnEntry>();

        public string WaveName => waveName;
        public bool IsBossWave => isBossWave;
        public IReadOnlyList<EnemySpawnEntry> Spawns => spawns;
    }

    /// <summary>
    /// Defines a single enemy spawn event inside a wave.
    /// </summary>
    [Serializable]
    public struct EnemySpawnEntry
    {
        [Tooltip("The enemy data definition asset.")]
        [SerializeField] private EnemyData enemyData;

        [Tooltip("Lane index to spawn this enemy (0 to 4). Set to -1 for a random lane.")]
        [SerializeField] private int lane;

        [Tooltip("Seconds to wait AFTER the previous spawn event before executing this spawn.")]
        [SerializeField, Min(0f)] private float spawnDelay;

        public EnemyData EnemyData => enemyData;
        public int Lane => lane;
        public float SpawnDelay => spawnDelay;
    }
}