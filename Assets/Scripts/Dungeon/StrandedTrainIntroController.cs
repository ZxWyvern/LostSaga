using LostInFolds.Player;
using LostInFolds.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Subnautica-inspired First-Person opening inside Kereta patahan in PrototypeScene:
    /// 1) Groggy FPP wake-up inside the tilted sparking carriage,
    /// 2) Forcing open the jammed exit door (press [E]/[Space] 3x or auto-pry fallback),
    /// 3) Stepping out onto the PaperGrass while smoothly zooming out to FollowCameraController.
    /// </summary>
    public sealed class StrandedTrainIntroController : MonoBehaviour
    {
        private enum IntroPhase
        {
            WakeUp = 0,
            PryDoor = 1,
            StepOutAndPullback = 2,
            Done = 3
        }

        [Header("Scene References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform carriageRoot;
        [SerializeField] private BoxCollider carriageCollider;
        [SerializeField] private Transform jammedDoorLeaf;
        [SerializeField] private Light cabinEmergencyLight;

        [Header("Materials & Audio")]
        [SerializeField] private Material handMaterial;
        [SerializeField] private Material cuffMaterial;
        [SerializeField] private AudioClip pryBumpClip;
        [SerializeField] private AudioClip doorOpenBurstClip;

        [Header("Coordinates & Door Poses")]
        [SerializeField] private Vector3 doorwayPlayerStart = new Vector3(3.15f, 13.32f, -15.32f);
        [SerializeField] private Vector3 meadowPlayerStop = new Vector3(6.50f, 13.32f, -15.16f);
        [SerializeField] private Vector3 doorJammedLocalPos = new Vector3(2.16f, -0.34f, 1.78f);
        [SerializeField] private Vector3 doorJammedLocalEuler = new Vector3(-2f, 4f, 2f);
        [SerializeField] private Vector3 doorOpenLocalPos = new Vector3(2.26f, -0.34f, 3.55f);
        [SerializeField] private Vector3 doorOpenLocalEuler = new Vector3(4f, 14f, -4f);

        private static readonly Color WarmCreamColor = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Vector3 WakeLocalPos = new Vector3(-0.35f, -1.02f, 1.48f);
        private static readonly Vector3 StandLocalPos = new Vector3(0.45f, -0.22f, 1.72f);

        private IntroPhase _phase = IntroPhase.Done;
        private float _phaseElapsed;
        private float _totalElapsed;
        private bool _completed;

        private Vector3 _gameplayFollowOffset;
        private Quaternion _gameplayCamRot;
        private float _gameplayFov;
        private Renderer[] _kimiRenderers;
        private bool _kimiVisible = true;

        private Canvas _uiCanvas;
        private Image _fadeOverlay;
        private Text _promptText;
        private CanvasGroup _promptGroup;

        private GameObject _fppHandsRoot;
        private Transform _leftArmPivot;
        private Transform _rightArmPivot;
        private AudioSource _sfxSource;

        private int _pryCount;
        private float _pryCooldown;
        private float _autoPryTimer;
        private float _pryJoltRemaining;
        private float _doorSlideCurrent;
        private float _doorSlideTarget;
        private float _baseLightIntensity;

        private Vector3 _pullbackStartPos;
        private Quaternion _pullbackStartRot;
        private bool _pullbackStarted;

        private void Awake()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<PlayerController>();
            }

            if (inputReader == null && player != null)
            {
                inputReader = player.GetComponent<PlayerInputReader>();
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (followCamera == null && mainCamera != null)
            {
                followCamera = mainCamera.GetComponent<FollowCameraController>();
            }

            if (cabinEmergencyLight != null)
            {
                _baseLightIntensity = cabinEmergencyLight.intensity;
            }

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
        }

        private void Start()
        {
            if (_completed || player == null || mainCamera == null || carriageRoot == null)
            {
                FinishIntro();
                return;
            }

            _gameplayCamRot = mainCamera.transform.rotation;
            _gameplayFov = mainCamera.fieldOfView;
            _gameplayFollowOffset = mainCamera.transform.position - player.transform.position;

            if (followCamera != null)
            {
                followCamera.enabled = false;
            }

            CacheKimiRenderers();
            SetKimiVisible(false);

            if (carriageCollider != null)
            {
                carriageCollider.enabled = false;
            }

            if (inputReader != null)
            {
                inputReader.enabled = false;
            }

            player.ResetState(doorwayPlayerStart);
            SetDoorState(0f, 0f);
            BuildUi();
            BuildFppHands();
            SetFppHandsActive(false);

            _phase = IntroPhase.WakeUp;
            _phaseElapsed = 0f;
            _totalElapsed = 0f;
            ApplyWakeUpCamera(0f);
        }

        private void Update()
        {
            if (_completed || _phase == IntroPhase.Done)
            {
                return;
            }

            float dt = Time.deltaTime;
            _phaseElapsed += dt;
            _totalElapsed += dt;

            UpdateEmergencyLight(_totalElapsed);

            switch (_phase)
            {
                case IntroPhase.WakeUp:
                    UpdateWakeUpPhase();
                    break;
                case IntroPhase.PryDoor:
                    UpdatePryDoorPhase(dt);
                    break;
                case IntroPhase.StepOutAndPullback:
                    UpdateStepOutAndPullbackPhase(dt);
                    break;
            }
        }

        private void OnDisable()
        {
            RestoreSafetyState();
        }

        private void UpdateWakeUpPhase()
        {
            const float wakeDuration = 1.75f;
            float p = Mathf.Clamp01(_phaseElapsed / wakeDuration);

            // Blink / eyelid fade in from Warm Cream
            if (_fadeOverlay != null)
            {
                float alpha = 1f - Mathf.Clamp01(_phaseElapsed / 0.85f);
                Color c = WarmCreamColor;
                c.a = alpha;
                _fadeOverlay.color = c;
            }

            ApplyWakeUpCamera(p);

            if (p >= 1f)
            {
                _phase = IntroPhase.PryDoor;
                _phaseElapsed = 0f;
                _pryCount = 0;
                _pryCooldown = 0.25f;
                _autoPryTimer = 1.15f;
                SetFppHandsActive(true);
                UpdatePromptText();
            }
        }

        private void ApplyWakeUpCamera(float p)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, p);
            Vector3 localEye = Vector3.Lerp(WakeLocalPos, StandLocalPos, smooth);
            mainCamera.transform.position = carriageRoot.TransformPoint(localEye);

            Vector3 doorWorld = jammedDoorLeaf != null
                ? jammedDoorLeaf.position
                : carriageRoot.TransformPoint(new Vector3(2.16f, -0.30f, 1.70f));
            Vector3 glanceOffset = Vector3.Lerp(new Vector3(-0.3f, -0.45f, -0.8f), new Vector3(0f, 0.05f, -0.15f), smooth);
            Quaternion lookRot = Quaternion.LookRotation((doorWorld + glanceOffset - mainCamera.transform.position).normalized, Vector3.up);
            float groggyRoll = Mathf.Lerp(14f, 0f, smooth);
            mainCamera.transform.rotation = lookRot * Quaternion.Euler(0f, 0f, groggyRoll);
            mainCamera.fieldOfView = 64f;
        }

        private void UpdatePryDoorPhase(float dt)
        {
            if (_fadeOverlay != null)
            {
                Color c = WarmCreamColor;
                c.a = 0f;
                _fadeOverlay.color = c;
            }

            _pryCooldown = Mathf.Max(0f, _pryCooldown - dt);
            _autoPryTimer -= dt;
            _pryJoltRemaining = Mathf.Max(0f, _pryJoltRemaining - dt);

            bool pressed = Keyboard.current != null &&
                           (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);

            if ((pressed && _pryCooldown <= 0f) || _autoPryTimer <= 0f)
            {
                TriggerDoorPryImpulse();
            }

            _doorSlideCurrent = Mathf.MoveTowards(_doorSlideCurrent, _doorSlideTarget, dt * 1.85f);
            float rattle = _pryJoltRemaining > 0f ? Mathf.Sin(_totalElapsed * 55f) * (_pryJoltRemaining / 0.28f) * 3.5f : 0f;
            SetDoorState(_doorSlideCurrent, rattle);

            // Position FPP camera & animate prying paper hands
            Vector3 camBasePos = carriageRoot.TransformPoint(StandLocalPos);
            float joltNorm = _pryJoltRemaining / 0.28f;
            Vector3 shakeOffset = joltNorm > 0f
                ? new Vector3(Mathf.Sin(_totalElapsed * 48f) * 0.03f, Mathf.Cos(_totalElapsed * 62f) * 0.03f, 0f) * joltNorm
                : Vector3.zero;
            mainCamera.transform.position = camBasePos + shakeOffset;

            Vector3 doorAim = carriageRoot.TransformPoint(new Vector3(2.20f, -0.30f, Mathf.Lerp(1.65f, 1.85f, _doorSlideCurrent)));
            Quaternion baseLook = Quaternion.LookRotation((doorAim - camBasePos).normalized, Vector3.up);
            mainCamera.transform.rotation = baseLook * Quaternion.Euler(joltNorm * 2.5f, 0f, rattle * 0.45f);
            mainCamera.fieldOfView = Mathf.Lerp(64f, 66f, _doorSlideCurrent);

            if (_leftArmPivot != null && _rightArmPivot != null)
            {
                float shove = Mathf.Sin(joltNorm * Mathf.PI) * 0.24f;
                float idleBreath = Mathf.Sin(_totalElapsed * 3.5f) * 0.015f;
                _leftArmPivot.localPosition = new Vector3(-0.22f, -0.18f + idleBreath, 0.42f + shove);
                _rightArmPivot.localPosition = new Vector3(0.22f, -0.17f + idleBreath, 0.44f + shove);
                _leftArmPivot.localRotation = Quaternion.Euler(-14f - shove * 28f, 18f, -10f);
                _rightArmPivot.localRotation = Quaternion.Euler(-14f - shove * 28f, -16f, 10f);
            }

            if (_promptGroup != null)
            {
                _promptGroup.alpha = Mathf.Clamp01(_phaseElapsed / 0.25f);
            }

            if (_pryCount >= 3 && _doorSlideCurrent >= 0.96f)
            {
                SetDoorState(1f, 0f);
                SetFppHandsActive(false);
                if (_promptGroup != null)
                {
                    _promptGroup.alpha = 0f;
                }

                _phase = IntroPhase.StepOutAndPullback;
                _phaseElapsed = 0f;
                _pullbackStarted = false;
            }
        }

        private void TriggerDoorPryImpulse()
        {
            if (_pryCount >= 3)
            {
                return;
            }

            _pryCount++;
            _pryCooldown = 0.28f;
            _autoPryTimer = 1.35f;
            _pryJoltRemaining = 0.28f;

            _doorSlideTarget = _pryCount == 1 ? 0.20f : _pryCount == 2 ? 0.48f : 1.0f;
            if (_pryCount < 3)
            {
                PlayOneShot(pryBumpClip, 0.85f);
            }
            else
            {
                PlayOneShot(doorOpenBurstClip != null ? doorOpenBurstClip : pryBumpClip, 0.95f);
            }

            UpdatePromptText();
        }

        private void UpdateStepOutAndPullbackPhase(float dt)
        {
            const float stepDuration = 1.15f;
            const float pullbackStart = 0.45f;
            const float pullbackDuration = 1.45f;

            // Walk Kimi out through the open doorway onto the grass
            Vector3 flatTarget = new Vector3(meadowPlayerStop.x, player.transform.position.y, meadowPlayerStop.z);
            Vector3 delta = flatTarget - player.transform.position;
            delta.y = 0f;
            if (_phaseElapsed < stepDuration && delta.sqrMagnitude > 0.05f)
            {
                player.SetScriptedWorldMove(delta.normalized, true);
            }
            else
            {
                player.ClearScriptedMove();
            }

            if (carriageCollider != null && player.transform.position.x > 4.65f)
            {
                carriageCollider.enabled = true;
            }

            if (_phaseElapsed < pullbackStart)
            {
                Vector3 eyePos = player.transform.position + new Vector3(0.05f, 1.38f, 0f);
                Vector3 lookMeadow = player.transform.position + new Vector3(6.0f, 0.85f, 0.2f);
                mainCamera.transform.position = eyePos;
                mainCamera.transform.rotation = Quaternion.LookRotation((lookMeadow - eyePos).normalized, Vector3.up);
                mainCamera.fieldOfView = 66f;
                return;
            }

            if (!_pullbackStarted)
            {
                _pullbackStarted = true;
                _pullbackStartPos = mainCamera.transform.position;
                _pullbackStartRot = mainCamera.transform.rotation;
                SetKimiVisible(true);
            }

            float p = Mathf.Clamp01((_phaseElapsed - pullbackStart) / pullbackDuration);
            float smooth = p * p * (3f - 2f * p);
            Vector3 endCamPos = player.transform.position + _gameplayFollowOffset;

            mainCamera.transform.position = Vector3.Lerp(_pullbackStartPos, endCamPos, smooth);
            mainCamera.transform.rotation = Quaternion.Slerp(_pullbackStartRot, _gameplayCamRot, smooth);
            mainCamera.fieldOfView = Mathf.Lerp(66f, _gameplayFov, smooth);

            if (p >= 1f)
            {
                FinishIntro();
            }
        }

        private void UpdateEmergencyLight(float t)
        {
            if (cabinEmergencyLight == null)
            {
                return;
            }

            if (_phase == IntroPhase.WakeUp || _phase == IntroPhase.PryDoor)
            {
                float pulse = 0.45f + 0.55f * Mathf.Sin(t * 7.5f);
                float flicker = Mathf.PerlinNoise(t * 14f, 1.3f);
                cabinEmergencyLight.intensity = _baseLightIntensity * Mathf.Lerp(0.35f, 1.25f, pulse * 0.65f + flicker * 0.35f);
            }
            else
            {
                cabinEmergencyLight.intensity = _baseLightIntensity * 0.7f;
            }
        }

        private void SetDoorState(float openProgress, float rattleDeg)
        {
            if (jammedDoorLeaf == null)
            {
                return;
            }

            jammedDoorLeaf.localPosition = Vector3.Lerp(doorJammedLocalPos, doorOpenLocalPos, openProgress);
            Vector3 euler = Vector3.Lerp(doorJammedLocalEuler, doorOpenLocalEuler, openProgress);
            euler.z += rattleDeg;
            jammedDoorLeaf.localRotation = Quaternion.Euler(euler);
        }

        private void RestoreSafetyState()
        {
            SetKimiVisible(true);
            if (carriageCollider != null)
            {
                carriageCollider.enabled = true;
            }

            if (player != null)
            {
                player.ClearScriptedMove();
            }

            if (inputReader != null)
            {
                inputReader.enabled = true;
            }

            if (followCamera != null && !followCamera.enabled)
            {
                followCamera.enabled = true;
                followCamera.SetBaseFieldOfView(_gameplayFov > 0f ? _gameplayFov : 19.7f);
                followCamera.SnapToTarget();
            }
        }

        private void FinishIntro()
        {
            _phase = IntroPhase.Done;
            _completed = true;
            RestoreSafetyState();

            if (_fppHandsRoot != null)
            {
                Destroy(_fppHandsRoot);
                _fppHandsRoot = null;
            }

            if (_uiCanvas != null)
            {
                Destroy(_uiCanvas.gameObject);
                _uiCanvas = null;
            }

            enabled = false;
        }

        private void CacheKimiRenderers()
        {
            if (player == null)
            {
                return;
            }

            _kimiRenderers = player.GetComponentsInChildren<Renderer>(true);
        }

        private void SetKimiVisible(bool visible)
        {
            if (_kimiVisible == visible || _kimiRenderers == null)
            {
                return;
            }

            _kimiVisible = visible;
            for (int i = 0; i < _kimiRenderers.Length; i++)
            {
                if (_kimiRenderers[i] != null)
                {
                    _kimiRenderers[i].enabled = visible;
                }
            }
        }

        private void SetFppHandsActive(bool active)
        {
            if (_fppHandsRoot != null)
            {
                _fppHandsRoot.SetActive(active);
            }
        }

        private void UpdatePromptText()
        {
            if (_promptText == null)
            {
                return;
            }

            string pips = _pryCount == 0 ? "[ ○ ○ ○ ]" : _pryCount == 1 ? "[ ● ○ ○ ]" : _pryCount == 2 ? "[ ● ● ○ ]" : "[ ● ● ● ]";
            _promptText.text = $"Tekan [E] / [Space] — Paksa buka pintu  {pips}";
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (_sfxSource != null && clip != null)
            {
                _sfxSource.PlayOneShot(clip, volume);
            }
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("StrandedTrainIntroCanvas");
            _uiCanvas = canvasGo.AddComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 60;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var imgGo = new GameObject("WarmCreamFade");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rt = imgGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _fadeOverlay = imgGo.AddComponent<Image>();
            _fadeOverlay.color = WarmCreamColor;
            _fadeOverlay.raycastTarget = false;

            var promptGo = new GameObject("DoorPryPrompt");
            promptGo.transform.SetParent(canvasGo.transform, false);
            var prt = promptGo.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, 96f);
            prt.sizeDelta = new Vector2(920f, 68f);

            _promptText = promptGo.AddComponent<Text>();
            _promptText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _promptText.fontSize = 30;
            _promptText.alignment = TextAnchor.MiddleCenter;
            _promptText.color = WarmCreamColor;
            _promptText.raycastTarget = false;

            var outline = promptGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.06f, 0.07f, 0.10f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);

            _promptGroup = promptGo.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            UpdatePromptText();
        }

        private void BuildFppHands()
        {
            _fppHandsRoot = new GameObject("IntroFppHands");
            _fppHandsRoot.transform.SetParent(mainCamera.transform, false);

            _leftArmPivot = CreatePaperArm("LeftArm", new Vector3(-0.22f, -0.18f, 0.42f), new Vector3(-14f, 18f, -10f));
            _rightArmPivot = CreatePaperArm("RightArm", new Vector3(0.22f, -0.17f, 0.44f), new Vector3(-14f, -16f, 10f));
        }

        private Transform CreatePaperArm(string name, Vector3 localPos, Vector3 localEuler)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(_fppHandsRoot.transform, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(localEuler);

            CreateArmBlock("Sleeve", pivot, new Vector3(0f, 0f, 0.04f), new Vector3(0.085f, 0.085f, 0.24f), cuffMaterial);
            CreateArmBlock("Cuff", pivot, new Vector3(0f, 0f, 0.17f), new Vector3(0.095f, 0.095f, 0.045f), handMaterial);
            CreateArmBlock("Palm", pivot, new Vector3(0f, 0.01f, 0.23f), new Vector3(0.085f, 0.095f, 0.075f), handMaterial);
            return pivot;
        }

        private static void CreateArmBlock(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }
    }
}
