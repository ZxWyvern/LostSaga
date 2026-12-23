using System.Collections.Generic;
using LostInFolds.Combat;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Enemies;
using LostInFolds.Eraser;
using LostInFolds.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LostInFolds.Core
{
    /// <summary>
    /// Runtime sandbox controller for the Movement &amp; Combat Gym scene.
    /// Allows testing slopes, stairs, dodge corridors, and summoning enemy waves to inspect combat feedback.
    /// WebGL-safe (uses Unity Input System Keyboard.current and uGUI).
    /// </summary>
    public sealed class GymSandboxController : MonoBehaviour
    {
        [Header("Core Services")]
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private EraserController _eraserController;
        [SerializeField] private AccessibilitySettings _accessibilitySettings;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private Transform _playerResetAnchor;

        [Header("Enemy Prefabs & Stats")]
        [SerializeField] private InkBlobEnemy _inkBlobPrefab;
        [SerializeField] private EnemyStatsConfig _inkBlobStats;
        [SerializeField] private ScrapSkitterEnemy _scrapSkitterPrefab;
        [SerializeField] private EnemyStatsConfig _scrapSkitterStats;
        [SerializeField] private StapleHoundEnemy _stapleHoundPrefab;
        [SerializeField] private EnemyStatsConfig _stapleHoundStats;
        [SerializeField] private PaperDrop _paperDropPrefab;

        [Header("Spawn Anchors")]
        [SerializeField] private Transform[] _spawnAnchors;
        [SerializeField] private float _fallbackSpawnRadius = 7.5f;

        [Header("Gym UI (Optional)")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Text _statusText;

        private readonly List<EnemyBase> _activeEnemies = new List<EnemyBase>();
        private bool _godMode = true;
        private bool _eraserActive;
        private float _respawnTimer = -1f;
        private int _totalSpawned;

        public int ActiveEnemyCount
        {
            get
            {
                PruneDeadEnemies();
                return _activeEnemies.Count;
            }
        }

        private void Start()
        {
            ResolveMissingReferences();

            if (_gameManager != null)
            {
                _gameManager.StartNewRun();
                _gameManager.RunStateMachine.EnterRoom(0);
            }

            if (_eraserController != null)
            {
                _eraserController.ResetEraser();
            }

            if (_playerHealth != null)
            {
                _playerHealth.ApplyUpgradesAndReset();
                _playerHealth.OnDied += HandlePlayerDied;
            }

            RefreshStatusText();
        }

        private void OnDestroy()
        {
            if (_playerHealth != null)
            {
                _playerHealth.OnDied -= HandlePlayerDied;
            }
        }

        private void Update()
        {
            PruneDeadEnemies();

            if (_godMode && _playerHealth != null && _playerHealth.IsAlive && _playerHealth.NormalizedHealth < 0.75f)
            {
                _playerHealth.ApplyUpgradesAndReset();
            }

            if (_respawnTimer > 0f)
            {
                _respawnTimer -= Time.unscaledDeltaTime;
                if (_respawnTimer <= 0f)
                {
                    ResetPlayer();
                }
            }

            HandleHotkeys();
            RefreshStatusText();
        }

        public void SummonInkBlobsDefault() => SummonInkBlobs(3);
        public void SummonScrapSkittersDefault() => SummonScrapSkitters(5);
        public void SummonStapleHoundsDefault() => SummonStapleHounds(3);
        public void SummonFiringRingDefault() => SummonFiringRing(8);

        public void SummonInkBlobs(int count = 3)
        {
            SummonBatch(_inkBlobPrefab, _inkBlobStats, count, false);
        }

        public void SummonScrapSkitters(int count = 5)
        {
            SummonBatch(_scrapSkitterPrefab, _scrapSkitterStats, count, false);
        }

        public void SummonStapleHounds(int count = 3)
        {
            SummonBatch(_stapleHoundPrefab, _stapleHoundStats, count, false);
        }

        public void SummonMixedHorde()
        {
            SummonBatch(_inkBlobPrefab, _inkBlobStats, 5, false);
            SummonBatch(_scrapSkitterPrefab, _scrapSkitterStats, 4, false);
            SummonBatch(_stapleHoundPrefab, _stapleHoundStats, 3, false);
        }

        public void SummonFiringRing(int count = 8)
        {
            SummonBatch(_inkBlobPrefab, _inkBlobStats, count, true);
        }

        public void ClearAllEnemies()
        {
            for (int i = 0; i < _activeEnemies.Count; i++)
            {
                if (_activeEnemies[i] != null)
                {
                    Destroy(_activeEnemies[i].gameObject);
                }
            }

            _activeEnemies.Clear();

            PaperDrop[] drops = FindObjectsByType<PaperDrop>(FindObjectsSortMode.None);
            for (int i = 0; i < drops.Length; i++)
            {
                if (drops[i] != null)
                {
                    Destroy(drops[i].gameObject);
                }
            }

            RefreshStatusText();
        }

        public void ResetPlayer()
        {
            _respawnTimer = -1f;
            Vector3 spawnPos = _playerResetAnchor != null ? _playerResetAnchor.position : new Vector3(0f, 1f, 0f);
            if (_playerController != null)
            {
                _playerController.ResetState(spawnPos);
            }

            if (_playerHealth != null)
            {
                _playerHealth.ApplyUpgradesAndReset();
            }

            RefreshStatusText();
        }

        public void ToggleGodMode()
        {
            _godMode = !_godMode;
            if (_godMode && _playerHealth != null)
            {
                _playerHealth.ApplyUpgradesAndReset();
            }

            RefreshStatusText();
        }

        public void ToggleEraserChase()
        {
            _eraserActive = !_eraserActive;
            if (_gameManager != null)
            {
                if (_eraserActive)
                {
                    _gameManager.RunStateMachine.PickupComponent();
                    if (_eraserController != null)
                    {
                        _eraserController.Activate(4, 5);
                    }
                }
                else
                {
                    _gameManager.StartNewRun();
                    if (_eraserController != null)
                    {
                        _eraserController.ResetEraser();
                    }
                }
            }

            RefreshStatusText();
        }

        public void ToggleWhiteFlash()
        {
            if (_accessibilitySettings != null)
            {
                _accessibilitySettings.SetDisableWhiteFlash(!_accessibilitySettings.DisableWhiteFlash);
            }

            RefreshStatusText();
        }

        public void ToggleScreenShake()
        {
            if (_accessibilitySettings != null)
            {
                _accessibilitySettings.SetDisableScreenShake(!_accessibilitySettings.DisableScreenShake);
            }

            RefreshStatusText();
        }

        public void TogglePanel()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(!_panelRoot.activeSelf);
            }
        }

        private void HandleHotkeys()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.digit1Key.wasPressedThisFrame) SummonInkBlobs(3);
            if (kb.digit2Key.wasPressedThisFrame) SummonScrapSkitters(5);
            if (kb.digit3Key.wasPressedThisFrame) SummonStapleHounds(3);
            if (kb.digit4Key.wasPressedThisFrame) SummonMixedHorde();
            if (kb.digit5Key.wasPressedThisFrame) SummonFiringRing(8);
            if (kb.cKey.wasPressedThisFrame) ClearAllEnemies();
            if (kb.rKey.wasPressedThisFrame) ResetPlayer();
            if (kb.gKey.wasPressedThisFrame) ToggleGodMode();
            if (kb.tKey.wasPressedThisFrame) ToggleEraserChase();
            if (kb.f1Key.wasPressedThisFrame) TogglePanel();
        }

        private void SummonBatch(EnemyBase prefab, EnemyStatsConfig stats, int count, bool ringAroundPlayer)
        {
            if (prefab == null || count <= 0)
            {
                return;
            }

            Vector3 playerPos = _playerController != null ? _playerController.transform.position : Vector3.zero;
            RunStateMachine stateMachine = _gameManager != null ? _gameManager.RunStateMachine : null;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = ResolveSpawnPosition(i, count, playerPos, ringAroundPlayer);
                EnemyBase enemy = Instantiate(prefab, pos, Quaternion.identity, transform);
                enemy.BindServices(
                    stats,
                    _accessibilitySettings,
                    _pauseController,
                    _eraserController,
                    stateMachine,
                    _paperDropPrefab);

                if (_playerController != null)
                {
                    Transform target = _playerController.transform;
                    if (enemy is InkBlobEnemy inkBlob) inkBlob.SetTargetPlayer(target);
                    else if (enemy is ScrapSkitterEnemy scrapSkitter) scrapSkitter.SetTargetPlayer(target);
                    else if (enemy is StapleHoundEnemy stapleHound) stapleHound.SetTargetPlayer(target);
                }

                _activeEnemies.Add(enemy);
                _totalSpawned++;
            }

            RefreshStatusText();
        }

        private Vector3 ResolveSpawnPosition(int index, int count, Vector3 playerPos, bool ringAroundPlayer)
        {
            if (!ringAroundPlayer && _spawnAnchors != null && _spawnAnchors.Length > 0)
            {
                Transform anchor = _spawnAnchors[(_totalSpawned + index) % _spawnAnchors.Length];
                if (anchor != null)
                {
                    Vector2 jitter = Random.insideUnitCircle * 1.1f;
                    return anchor.position + new Vector3(jitter.x, 0f, jitter.y);
                }
            }

            float angle = (index / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
            float radius = ringAroundPlayer ? _fallbackSpawnRadius : Random.Range(4.5f, _fallbackSpawnRadius);
            return new Vector3(
                playerPos.x + Mathf.Cos(angle) * radius,
                1f,
                playerPos.z + Mathf.Sin(angle) * radius);
        }

        private void HandlePlayerDied()
        {
            if (_godMode)
            {
                ResetPlayer();
                return;
            }

            _respawnTimer = 1.2f;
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

        private void RefreshStatusText()
        {
            if (_statusText == null)
            {
                return;
            }

            bool noFlash = _accessibilitySettings != null && _accessibilitySettings.DisableWhiteFlash;
            bool noShake = _accessibilitySettings != null && _accessibilitySettings.DisableScreenShake;
            _statusText.text =
                $"GYM SANDBOX  [F1] Hide\n" +
                $"Enemies: {ActiveEnemyCount}  |  God[G]: {(_godMode ? "ON" : "OFF")}\n" +
                $"Eraser[T]: {(_eraserActive ? "CHASE" : "OFF")}  |  Flash: {(noFlash ? "OFF" : "ON")}  |  Shake: {(noShake ? "OFF" : "ON")}\n" +
                $"[1] 3x InkBlob  [2] 5x Skitter  [3] 3x Hound\n" +
                $"[4] 12x Horde   [5] 8x Ring     [C] Clear  [R] Reset";
        }

        private void ResolveMissingReferences()
        {
            if (_gameManager == null) _gameManager = FindFirstObjectByType<GameManager>();
            if (_pauseController == null) _pauseController = FindFirstObjectByType<PauseController>();
            if (_eraserController == null) _eraserController = FindFirstObjectByType<EraserController>();
            if (_playerController == null) _playerController = FindFirstObjectByType<PlayerController>();
            if (_playerHealth == null) _playerHealth = FindFirstObjectByType<PlayerHealth>();
            if (_accessibilitySettings == null && _gameManager != null) _accessibilitySettings = _gameManager.AccessibilitySettings;
        }
    }
}
