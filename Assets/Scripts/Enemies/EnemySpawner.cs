using System;
using System.Collections.Generic;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Data;
using LostInFolds.Eraser;
using UnityEngine;

namespace LostInFolds.Enemies
{
    [Serializable]
    public struct EnemySpawnEntry
    {
        public EnemyBase Prefab;
        public EnemyStatsConfig StatsConfig;
        public Transform SpawnPoint;
    }

    /// <summary>
    /// Spawns and cleans up room enemies from a configured list when a room is entered or reset.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private List<EnemySpawnEntry> _entries = new List<EnemySpawnEntry>();
        [SerializeField] private AccessibilitySettings _accessibilitySettings;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private EraserController _eraserController;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private PaperDrop _paperDropPrefab;
        [SerializeField] private Transform _targetPlayer;
        [SerializeField] private bool _spawnOnStart = true;

        private RunStateMachine _runStateMachine;
        private readonly List<EnemyBase> _activeEnemies = new List<EnemyBase>();

        public int ActiveEnemyCount
        {
            get
            {
                PruneDeadEnemies();
                return _activeEnemies.Count;
            }
        }

        public void SetRunStateMachine(RunStateMachine runStateMachine)
        {
            _runStateMachine = runStateMachine;
        }

        private void Start()
        {
            if (_spawnOnStart)
            {
                SpawnAll();
            }
        }

        public void SpawnAll()
        {
            ClearSpawned();

            for (int i = 0; i < _entries.Count; i++)
            {
                EnemySpawnEntry entry = _entries[i];
                if (entry.Prefab == null)
                {
                    continue;
                }

                Transform anchor = entry.SpawnPoint != null ? entry.SpawnPoint : transform;
                EnemyBase enemy = Instantiate(entry.Prefab, anchor.position, anchor.rotation, transform);
                RunStateMachine stateMachine = _runStateMachine != null
                    ? _runStateMachine
                    : (_gameManager != null ? _gameManager.RunStateMachine : null);
                enemy.BindServices(
                    entry.StatsConfig,
                    _accessibilitySettings,
                    _pauseController,
                    _eraserController,
                    stateMachine,
                    _paperDropPrefab);

                if (_targetPlayer != null)
                {
                    if (enemy is InkBlobEnemy inkBlob)
                    {
                        inkBlob.SetTargetPlayer(_targetPlayer);
                    }
                    else if (enemy is ScrapSkitterEnemy scrapSkitter)
                    {
                        scrapSkitter.SetTargetPlayer(_targetPlayer);
                    }
                    else if (enemy is StapleHoundEnemy stapleHound)
                    {
                        stapleHound.SetTargetPlayer(_targetPlayer);
                    }
                }

                _activeEnemies.Add(enemy);
            }
        }

        public void ClearSpawned()
        {
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                if (_activeEnemies[i] != null)
                {
                    Destroy(_activeEnemies[i].gameObject);
                }
            }

            _activeEnemies.Clear();
        }

        private void PruneDeadEnemies()
        {
            for (int i = _activeEnemies.Count - 1; i >= 0; i--)
            {
                if (_activeEnemies[i] == null || !_activeEnemies[i].IsAlive)
                {
                    _activeEnemies.RemoveAt(i);
                }
            }
        }
    }
}
