using LostInFolds.Core.Events;
using LostInFolds.Dungeon;
using LostInFolds.Enemies;
using LostInFolds.Player;
using LostInFolds.UI;
using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Core
{
    /// <summary>
    /// Scene-level orchestrator driving the full MVP flow:
    /// Menu -> OpeningStory -> Village -> Forward -> Chase -> Extracted/Failed -> ClosingStory/Village.
    /// </summary>
    public sealed class MvpFlowCoordinator : MonoBehaviour
    {
        [Header("Systems")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private VillageManager villageManager;
        [SerializeField] private DungeonFlowController dungeonFlow;

        [Header("Player & Enemies")]
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private EnemySpawner[] enemySpawners;
        [SerializeField] private Transform spawnPoint;

        [Header("Views")]
        [SerializeField] private MainMenuView mainMenuView;
        [SerializeField] private StoryPanelView storyPanelView;
        [SerializeField] private PauseMenuView pauseMenuView;
        [SerializeField] private VillageUpgradeView villageUpgradeView;
        [SerializeField] private DiegeticHudView diegeticHudView;

        [Header("Tier A Flow")]
        [SerializeField, Min(1)] private int closingStoryVillagerTarget = 1;

        public static bool StartInVillageOnLoad { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            StartInVillageOnLoad = false;
        }

        private bool _closingStoryShown;
        private bool _isResolvingRun;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (villageManager == null)
            {
                villageManager = FindFirstObjectByType<VillageManager>();
            }

            if (dungeonFlow == null)
            {
                dungeonFlow = FindFirstObjectByType<DungeonFlowController>();
            }
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void Start()
        {
            if (StartInVillageOnLoad)
            {
                StartInVillageOnLoad = false;
                EnterVillage();
                return;
            }

            EnterMainMenu();
        }

        public void EnterMainMenu()
        {
            _isResolvingRun = false;

            if (gameManager != null && gameManager.PauseController != null && gameManager.PauseController.IsPaused)
            {
                gameManager.PauseController.SetPaused(false);
            }

            if (dungeonFlow != null)
            {
                dungeonFlow.ResetDungeon();
            }

            ClearEnemies();

            if (gameManager != null)
            {
                gameManager.ReturnToMenu();
            }

            HideAllViews();
            if (mainMenuView != null)
            {
                mainMenuView.Show();
            }
        }

        public void EnterOpeningStory()
        {
            HideAllViews();
            if (gameManager != null)
            {
                gameManager.RunStateMachine.SetPhase(RunPhase.OpeningStory);
            }

            if (storyPanelView != null)
            {
                storyPanelView.ShowOpeningStory();
            }
            else
            {
                EnterVillage();
            }
        }

        public void EnterVillage()
        {
            _isResolvingRun = false;

            if (gameManager != null && gameManager.PauseController != null && gameManager.PauseController.IsPaused)
            {
                gameManager.PauseController.SetPaused(false);
            }

            if (gameManager != null)
            {
                gameManager.ReturnToVillage();
            }

            HideAllViews();
            if (villageUpgradeView != null)
            {
                villageUpgradeView.Show();
            }
        }

        public void StartRun()
        {
            _isResolvingRun = false;

            if (gameManager != null && gameManager.PauseController != null && gameManager.PauseController.IsPaused)
            {
                gameManager.PauseController.SetPaused(false);
            }

            HideAllViews();
            if (diegeticHudView != null)
            {
                diegeticHudView.Show();
            }

            if (gameManager != null)
            {
                gameManager.StartNewRun();
            }

            if (dungeonFlow != null)
            {
                dungeonFlow.StartNewRun();
            }

            RespawnEnemies();
            ResetPlayer();
        }

        private void HandlePlayRequested()
        {
            EnterOpeningStory();
        }

        private void HandleOpeningStoryFinished()
        {
            if (gameManager != null)
            {
                gameManager.RunStateMachine.CompleteStory();
            }

            EnterVillage();
        }

        private void HandleClosingStoryFinished()
        {
            EnterVillage();
        }

        private void HandleStartRunRequested()
        {
            StartRun();
        }

        private void HandleReturnToMenuRequested()
        {
            EnterMainMenu();
        }

        private void HandleComponentPickedUp()
        {
            if (gameManager != null)
            {
                gameManager.RunStateMachine.PickupComponent();
            }
        }

        private void HandleRunExtracted()
        {
            if (_isResolvingRun)
            {
                return;
            }

            _isResolvingRun = true;

            if (gameManager != null)
            {
                gameManager.RunStateMachine.Extract();
                gameManager.EventBus.Publish(new RunExtractedEvent(gameManager.RunStateMachine.BankedPaper));
            }

            ClearEnemies();
            HideAllViews();

            bool shouldShowClosing = !_closingStoryShown
                && villageManager != null
                && villageManager.RestoredVillagers >= closingStoryVillagerTarget;

            if (shouldShowClosing && storyPanelView != null)
            {
                _closingStoryShown = true;
                if (gameManager != null)
                {
                    gameManager.RunStateMachine.SetPhase(RunPhase.ClosingStory);
                }

                storyPanelView.ShowClosingStory();
            }
            else
            {
                EnterVillage();
            }
        }

        private void HandleRunFailed()
        {
            ResolveFailure();
        }

        private void HandlePlayerDied()
        {
            ResolveFailure();
        }

        private void ResolveFailure()
        {
            if (_isResolvingRun)
            {
                return;
            }

            _isResolvingRun = true;

            if (dungeonFlow != null && dungeonFlow.IsRunActive)
            {
                dungeonFlow.NotifyPlayerFailed();
            }

            int lostCarriedPaper = 0;
            if (gameManager != null)
            {
                lostCarriedPaper = gameManager.RunStateMachine.CarriedPaper;
                gameManager.RunStateMachine.Fail();
                gameManager.EventBus.Publish(new RunFailedEvent(lostCarriedPaper));
            }

            ClearEnemies();
            EnterVillage();
        }

        private void ResetPlayer()
        {
            if (playerHealth != null)
            {
                playerHealth.ApplyUpgradesAndReset();
            }

            if (playerController == null)
            {
                return;
            }

            Transform targetSpawn = spawnPoint != null
                ? spawnPoint
                : (dungeonFlow != null ? dungeonFlow.PlayerSpawnPoint : null);

            if (targetSpawn == null)
            {
                return;
            }

            CharacterController cc = playerController.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
            }

            playerController.transform.SetPositionAndRotation(targetSpawn.position, targetSpawn.rotation);

            if (cc != null)
            {
                cc.enabled = true;
            }
        }

        private void RespawnEnemies()
        {
            if (enemySpawners == null)
            {
                return;
            }

            RunStateMachine sm = gameManager != null ? gameManager.RunStateMachine : null;
            for (int i = 0; i < enemySpawners.Length; i++)
            {
                if (enemySpawners[i] == null)
                {
                    continue;
                }

                if (sm != null)
                {
                    enemySpawners[i].SetRunStateMachine(sm);
                }

                enemySpawners[i].SpawnAll();
            }
        }

        private void ClearEnemies()
        {
            if (enemySpawners == null)
            {
                return;
            }

            for (int i = 0; i < enemySpawners.Length; i++)
            {
                if (enemySpawners[i] != null)
                {
                    enemySpawners[i].ClearSpawned();
                }
            }
        }

        private void HideAllViews()
        {
            if (mainMenuView != null)
            {
                mainMenuView.Hide();
            }

            if (storyPanelView != null)
            {
                storyPanelView.Hide();
            }

            if (pauseMenuView != null)
            {
                pauseMenuView.Hide();
            }

            if (villageUpgradeView != null)
            {
                villageUpgradeView.Hide();
            }

            if (diegeticHudView != null)
            {
                diegeticHudView.Hide();
            }
        }

        private void SubscribeEvents()
        {
            if (mainMenuView != null)
            {
                mainMenuView.OnPlayRequested += HandlePlayRequested;
            }

            if (storyPanelView != null)
            {
                storyPanelView.OnOpeningStoryFinished += HandleOpeningStoryFinished;
                storyPanelView.OnClosingStoryFinished += HandleClosingStoryFinished;
            }

            if (pauseMenuView != null)
            {
                pauseMenuView.OnReturnToMenuRequested += HandleReturnToMenuRequested;
            }

            if (villageUpgradeView != null)
            {
                villageUpgradeView.OnStartRunRequested += HandleStartRunRequested;
            }

            if (dungeonFlow != null)
            {
                dungeonFlow.OnComponentPickedUp += HandleComponentPickedUp;
                dungeonFlow.OnRunExtracted += HandleRunExtracted;
                dungeonFlow.OnRunFailed += HandleRunFailed;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDied += HandlePlayerDied;
            }
        }

        private void UnsubscribeEvents()
        {
            if (mainMenuView != null)
            {
                mainMenuView.OnPlayRequested -= HandlePlayRequested;
            }

            if (storyPanelView != null)
            {
                storyPanelView.OnOpeningStoryFinished -= HandleOpeningStoryFinished;
                storyPanelView.OnClosingStoryFinished -= HandleClosingStoryFinished;
            }

            if (pauseMenuView != null)
            {
                pauseMenuView.OnReturnToMenuRequested -= HandleReturnToMenuRequested;
            }

            if (villageUpgradeView != null)
            {
                villageUpgradeView.OnStartRunRequested -= HandleStartRunRequested;
            }

            if (dungeonFlow != null)
            {
                dungeonFlow.OnComponentPickedUp -= HandleComponentPickedUp;
                dungeonFlow.OnRunExtracted -= HandleRunExtracted;
                dungeonFlow.OnRunFailed -= HandleRunFailed;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDied -= HandlePlayerDied;
            }
        }
    }
}
