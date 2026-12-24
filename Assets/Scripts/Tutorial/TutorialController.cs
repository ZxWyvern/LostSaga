using System;
using System.Collections;
using System.Collections.Generic;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Dungeon;
using LostInFolds.Enemies;
using LostInFolds.Player;
using LostInFolds.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostInFolds.Tutorial
{
    /// <summary>
    /// Runs the tutorial after the opening cutscene: Kimi looks for a weapon, learns to use it on paper dummies and
    /// an Ink Blob, gets the staple pistol, and shoots open the fence to the next page.
    /// Order and texts are in <see cref="TutorialConfig"/>; the counting rules are in <see cref="TutorialProgress"/>.
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        [SerializeField] private TutorialConfig config;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private PauseController pauseController;
        [Tooltip("The tutorial waits for this cutscene. Empty = start at once.")]
        [SerializeField] private StrandedTrainIntroController intro;
        [SerializeField] private BookPageTurnController book;

        [Header("Kimi")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerHealth health;
        [SerializeField] private RulerSlash rulerSlash;
        [SerializeField] private StaplePistol staplePistol;
        [SerializeField] private KimiCombatView combatView;
        [SerializeField] private OverheadTextView overheadText;
        [Tooltip("The weapons on Kimi: the ruler on the back, the stapler in the right hand.")]
        [SerializeField] private GameObject rulerInHand;
        [SerializeField] private GameObject pistolInHand;

        [Header("World")]
        [SerializeField] private TutorialView view;
        [SerializeField] private WeaponPickup rulerPickup;
        [SerializeField] private PracticeTarget[] dummies;
        [SerializeField] private InkBlobEnemy blobPrefab;
        [SerializeField] private EnemyStatsConfig blobStats;
        [SerializeField] private Transform blobSpawn;
        [SerializeField] private WeaponPickup pistolPickup;
        [SerializeField] private PracticeTarget[] seals;
        [SerializeField] private PaperFoldAway gate;
        [SerializeField] private Transform pageExit;

        [Header("Arrow Heights")]
        [SerializeField] private float pickupArrowHeight = 2.1f;
        [SerializeField] private float targetArrowHeight = 2.4f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private TutorialProgress _progress;
        private InkBlobEnemy _blob;
        private Vector3 _checkpoint;
        private float _pauseLeft;
        private float _skipHeld;
        private bool _hasBegun;
        private bool _isRetrying;

        public bool IsRunning => _hasBegun && !_progress.IsFinished;
        public int StepIndex => _progress != null ? _progress.Index : 0;

        private void Awake()
        {
            if (config == null || gameManager == null || book == null || player == null || inputReader == null || health == null
                || rulerSlash == null || staplePistol == null || combatView == null || view == null || rulerPickup == null
                || blobPrefab == null || blobSpawn == null || pistolPickup == null || gate == null)
            {
                Debug.LogError("TutorialController is missing references.", this);
                enabled = false;
                return;
            }

            var steps = new List<KeyValuePair<TutorialStep, int>>();
            foreach (TutorialConfig.Step step in config.Steps)
            {
                steps.Add(new KeyValuePair<TutorialStep, int>(step.step, step.count));
            }

            _progress = new TutorialProgress(steps);

            // Kimi starts with empty hands.
            rulerSlash.enabled = staplePistol.enabled = combatView.enabled = false;
            rulerInHand.SetActive(false);
            pistolInHand.SetActive(false);
            pistolPickup.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_progress == null) return;
            health.OnDied += HandleDied;
            rulerPickup.Taken += HandleRulerTaken;
            pistolPickup.Taken += HandlePistolTaken;
            foreach (PracticeTarget dummy in dummies) dummy.Broken += HandleDummyBroken;
            foreach (PracticeTarget seal in seals) seal.Broken += HandleSealBroken;
            _subscriptions.Add(gameManager.EventBus.Subscribe<PlayerDodgedEvent>(_ => Report(TutorialStep.Dodge)));
            _subscriptions.Add(gameManager.EventBus.Subscribe<EnemyKilledEvent>(HandleEnemyKilled));
        }

        private void OnDisable()
        {
            if (_progress == null) return;
            health.OnDied -= HandleDied;
            rulerPickup.Taken -= HandleRulerTaken;
            pistolPickup.Taken -= HandlePistolTaken;
            foreach (PracticeTarget dummy in dummies) dummy.Broken -= HandleDummyBroken;
            foreach (PracticeTarget seal in seals) seal.Broken -= HandleSealBroken;
            foreach (IDisposable subscription in _subscriptions) subscription.Dispose();
            _subscriptions.Clear();
        }

        private void Update()
        {
            if (pauseController != null && pauseController.IsPaused) return;
            if (!_hasBegun)
            {
                if ((intro == null || intro.IsCompleted) && player.enabled && !book.IsTurning) Begin();
                return;
            }

            if (_progress.IsFinished || _isRetrying) return;
            if (UpdateSkip()) return;

            if (_progress.IsStepDone)
            {
                _pauseLeft -= Time.deltaTime;
                if (_pauseLeft <= 0f && _progress.Advance()) EnterStep();
                return;
            }

            UpdateStep();
        }

        private void Begin()
        {
            _hasBegun = true;
            combatView.enabled = true;
            EnterStep();
        }

        private void EnterStep()
        {
            _checkpoint = player.transform.position;
            if (_progress.IsFinished)
            {
                Finish(config.FinishedLines);
                return;
            }

            TutorialConfig.Step step = config.Steps[_progress.Index];
            view.Show(step.key, step.instruction, _progress.Done, _progress.Needed);
            overheadText.Say(step.kimiLines);

            switch (step.step)
            {
                case TutorialStep.Dodge:
                case TutorialStep.DefeatBlob:
                    SpawnBlobIfNeeded();
                    break;
                case TutorialStep.TakePistol:
                    pistolPickup.gameObject.SetActive(true);
                    break;
                case TutorialStep.TurnPage:
                    gate.Fold();
                    break;
            }

            PointArrow();
        }

        private void UpdateStep()
        {
            if (_progress.IsCurrent(TutorialStep.FindRuler) && IsNear(rulerPickup.transform, config.FindDistance))
            {
                Report(TutorialStep.FindRuler);
            }
            else if (_progress.IsCurrent(TutorialStep.PullRuler))
            {
                UpdatePull(rulerPickup, rulerInHand.transform);
            }
            else if (_progress.IsCurrent(TutorialStep.TakePistol))
            {
                UpdatePull(pistolPickup, pistolInHand.transform);
            }
            else if (_progress.IsCurrent(TutorialStep.TurnPage) && book.IsTurning)
            {
                ClearDrops();
                Report(TutorialStep.TurnPage);
            }
        }

        /// <summary>The last pull only counts once the weapon has landed in the hand.</summary>
        private void UpdatePull(WeaponPickup pickup, Transform hand)
        {
            if (pickup.IsFlying || !inputReader.InteractPressedThisFrame || !IsNear(pickup.transform, config.PickupReach)) return;
            pickup.Pull((_progress.Done + 1f) / _progress.Needed);
            if (_progress.Done + 1 >= _progress.Needed)
            {
                pickup.FlyTo(hand);
                return;
            }

            Report(_progress.IsCurrent(TutorialStep.PullRuler) ? TutorialStep.PullRuler : TutorialStep.TakePistol);
        }

        private void Report(TutorialStep step)
        {
            if (!_hasBegun || !_progress.Report(step)) return;
            view.SetCount(_progress.Done, _progress.Needed);
            if (_progress.IsStepDone) _pauseLeft = config.StepPauseSeconds;
            PointArrow();
        }

        private void HandleRulerTaken()
        {
            EquipRuler();
            combatView.SwingRuler();
            Report(TutorialStep.PullRuler);
        }

        private void HandlePistolTaken()
        {
            EquipPistol();
            Report(TutorialStep.TakePistol);
        }

        private void HandleDummyBroken(PracticeTarget dummy) => Report(TutorialStep.SlashTargets);
        private void HandleSealBroken(PracticeTarget seal) => Report(TutorialStep.ShootSeals);

        private void HandleEnemyKilled(EnemyKilledEvent evt)
        {
            _blob = null;
            Report(TutorialStep.DefeatBlob);
        }

        private void EquipRuler()
        {
            rulerSlash.enabled = true;
            rulerInHand.SetActive(true);
        }

        private void EquipPistol()
        {
            staplePistol.enabled = true;
            pistolInHand.SetActive(true);
        }

        private void SpawnBlobIfNeeded()
        {
            if (_blob != null && _blob.IsAlive) return;
            _blob = Instantiate(blobPrefab, blobSpawn.position + Vector3.up, blobSpawn.rotation);
            _blob.BindServices(blobStats, gameManager.AccessibilitySettings, pauseController, null, gameManager);
            _blob.SetTargetPlayer(player.transform);
        }

        private void PointArrow()
        {
            if (_progress.IsFinished || _progress.IsStepDone)
            {
                view.PointAt(null, 0f);
                return;
            }

            switch (config.Steps[_progress.Index].step)
            {
                case TutorialStep.FindRuler:
                case TutorialStep.PullRuler:
                    view.PointAt(rulerPickup.transform, pickupArrowHeight);
                    break;
                case TutorialStep.SlashTargets:
                    view.PointAt(FirstStanding(dummies), targetArrowHeight);
                    break;
                case TutorialStep.TakePistol:
                    view.PointAt(pistolPickup.transform, pickupArrowHeight);
                    break;
                case TutorialStep.ShootSeals:
                    view.PointAt(FirstStanding(seals), targetArrowHeight);
                    break;
                case TutorialStep.TurnPage:
                    view.PointAt(pageExit, pickupArrowHeight);
                    break;
                default:
                    view.PointAt(null, 0f);
                    break;
            }
        }

        private static Transform FirstStanding(PracticeTarget[] targets)
        {
            foreach (PracticeTarget target in targets)
            {
                if (target.IsAlive) return target.transform;
            }

            return null;
        }

        private bool IsNear(Transform place, float distance)
        {
            Vector3 offset = place.position - player.transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= distance * distance;
        }

        private bool UpdateSkip()
        {
            bool isHeld = Keyboard.current != null && Keyboard.current.tKey.isPressed;
            _skipHeld = isHeld ? _skipHeld + Time.deltaTime : 0f;
            view.SetSkip(Mathf.Clamp01(_skipHeld / config.SkipHoldSeconds));
            if (_skipHeld < config.SkipHoldSeconds) return false;
            Skip();
            return true;
        }

        /// <summary>Ends the tutorial with everything it would have given the player.</summary>
        public void Skip()
        {
            if (!IsRunning || _isRetrying) return;
            _progress.SkipAll();
            if (_blob != null) Destroy(_blob.gameObject);
            Finish(null);
        }

        private void Finish(string[] lines)
        {
            EquipRuler();
            EquipPistol();
            rulerPickup.Weapon.gameObject.SetActive(false);
            pistolPickup.gameObject.SetActive(false);
            gate.Fold();
            view.Hide();
            overheadText.Say(lines);
        }

        /// <summary>Paper left on the ground would float over the next page.</summary>
        private static void ClearDrops()
        {
            foreach (PaperDrop drop in FindObjectsByType<PaperDrop>(FindObjectsSortMode.None)) Destroy(drop.gameObject);
        }

        private void HandleDied()
        {
            if (!_isRetrying) StartCoroutine(Retry());
        }

        /// <summary>Kimi folds flat and pops up again where the step began, against a fresh Ink Blob.</summary>
        private IEnumerator Retry()
        {
            const float FlatScale = 0.001f;
            _isRetrying = true;
            player.enabled = combatView.enabled = false;
            bool hadBlob = _blob != null;
            if (hadBlob) Destroy(_blob.gameObject);
            _blob = null;

            Transform body = combatView.transform;
            for (float t = 0f; t < 1f; t += Time.deltaTime / config.RetryFoldSeconds)
            {
                body.localScale = new Vector3(1f, Mathf.Max(FlatScale, 1f - PageTurnEasing.Smoother(t)), 1f);
                yield return null;
            }

            player.ResetState(_checkpoint);
            health.ResetHealth();
            for (float t = 0f; t < 1f; t += Time.deltaTime / config.RetryFoldSeconds)
            {
                body.localScale = new Vector3(1f, Mathf.Max(FlatScale, PageTurnEasing.PopUp(t, 1.7f)), 1f);
                yield return null;
            }

            body.localScale = Vector3.one;
            player.enabled = combatView.enabled = true;
            overheadText.Say(config.RetryLines);
            if (hadBlob && IsRunning) SpawnBlobIfNeeded();
            _isRetrying = false;
        }
    }
}
