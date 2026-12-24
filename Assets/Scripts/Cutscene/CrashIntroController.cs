using System;
using System.Collections;
using LostInFolds.Audio;
using LostInFolds.Data;
using LostInFolds.Dungeon;
using LostInFolds.Player;
using LostInFolds.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LostInFolds.Cutscene
{
    /// <summary>
    /// Opening of the game: the door of the crashed carriage is rammed from inside and flies off, Kimi stumbles out,
    /// walks around the wreck looking at things, and only then the player takes over. Space or Enter skips it.
    /// The route is made of scene objects, so it can be changed by moving them. Disable this component to play without it.
    /// </summary>
    public sealed class CrashIntroController : MonoBehaviour
    {
        [Serializable]
        private struct Stop
        {
            [Tooltip("Kimi walks here.")]
            public Transform Place;
            [Tooltip("What Kimi looks at on the way. Empty: straight ahead.")]
            public Transform LookOnTheWay;
            [Tooltip("What Kimi looks at after arriving. Empty: keeps looking at the same thing.")]
            public Transform LookThere;
            [Tooltip("Played after arriving. None: just stand.")]
            public KimiAction Action;
            [Min(0f)] public float Seconds;
        }

        [Header("Actors")]
        [SerializeField] private PlayerController player;
        [SerializeField] private KimiAnimatorView kimiView;
        [SerializeField] private BookPageTurnController bookPages;
        [SerializeField] private GameTuningConfig tuningConfig;

        [Header("Door")]
        [SerializeField] private Transform door;
        [Tooltip("Where the door comes to rest, including its rotation.")]
        [SerializeField] private Transform doorRest;
        [Tooltip("Colliders Kimi walks through while leaving the carriage.")]
        [SerializeField] private Collider[] passThrough;
        [SerializeField, Min(0f)] private float silenceSeconds = 0.9f;
        [SerializeField, Min(0)] private int knocks = 2;
        [SerializeField, Min(0.1f)] private float knockSeconds = 0.55f;
        [SerializeField, Min(0f)] private float knockDistance = 0.16f;
        [SerializeField, Range(0f, 20f)] private float knockTilt = 4f;
        [SerializeField, Min(0.1f)] private float flightSeconds = 1.05f;
        [SerializeField, Min(0f)] private float flightHeight = 2.6f;
        [SerializeField, Min(0)] private int flightTumbles = 1;

        [Header("Kimi")]
        [Tooltip("Hidden inside the carriage.")]
        [SerializeField] private Transform insidePlace;
        [SerializeField] private Transform outsidePlace;
        [SerializeField, Min(0.1f)] private float burstSeconds = 0.75f;
        [Tooltip("Part of the ramming clip that is shown.")]
        [SerializeField] private Vector2 burstClipRange = new Vector2(0.05f, 0.85f);
        [SerializeField, Min(0f)] private float dizzySeconds = 1.8f;
        [SerializeField] private Stop[] stops;

        [Header("Camera")]
        [SerializeField] private FollowCameraController followCamera;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform doorFocus;
        [SerializeField, Min(1f)] private float doorFieldOfView = 13f;
        [SerializeField, Min(1f)] private float walkFieldOfView = 16.5f;
        [SerializeField, Min(0.01f)] private float zoomSmoothSeconds = 0.5f;

        [Header("Impact")]
        [Tooltip("Honours the screen shake accessibility setting.")]
        [SerializeField] private ScreenShakeController screenShake;
        [SerializeField, Range(0f, 1f)] private float knockShake = 0.35f;
        [SerializeField, Range(0f, 1f)] private float burstShake = 0.75f;
        [SerializeField, Range(0f, 1f)] private float landingShake = 0.5f;
        [SerializeField] private ParticleSystem paperScraps;
        [SerializeField] private AudioSource audioSource;

        private const float ArriveDistance = 0.25f;
        /// <summary>Kimi gives up on a stop after this many times the normal walking time, e.g. when something blocks the way.</summary>
        private const float PatienceFactor = 2f;
        private const float HeavyPitch = 0.6f;
        private const float KnockPitch = 0.75f;
        /// <summary>Share of a knock in which the door jumps outward; the rest is falling back.</summary>
        private const float KnockAttack = 0.15f;

        private ProceduralPaperSfxLibrary _sfx;
        private Pose _doorClosed;
        private Vector3 _lookPoint;
        private float _defaultFieldOfView;
        private float _fieldOfView;
        private float _fieldOfViewTarget;
        private float _fieldOfViewVelocity;
        private bool _isPlaying;
        private bool _skipRequested;

        public bool IsPlaying => _isPlaying;

        private void OnEnable()
        {
            if (player == null || kimiView == null || bookPages == null || tuningConfig == null || door == null
                || doorRest == null || insidePlace == null || outsidePlace == null || followCamera == null
                || viewCamera == null || doorFocus == null || stops == null || stops.Length == 0)
            {
                Debug.LogError("CrashIntroController is missing references.", this);
                enabled = false;
                return;
            }

            // Runs before any Start, so the book neither pops Kimi up nor turns pages until the intro is over.
            bookPages.PlaysPopUpIntro = false;
            bookPages.enabled = false;
        }

        private void Start()
        {
            _sfx = new ProceduralPaperSfxLibrary();
            _doorClosed = new Pose(door.position, door.rotation);
            _defaultFieldOfView = viewCamera.fieldOfView;
            _fieldOfView = _fieldOfViewTarget = doorFieldOfView;

            SetPassThrough(true);
            player.ResetState(insidePlace.position);
            _lookPoint = outsidePlace.position;
            player.SetScript(Vector3.zero, _lookPoint);

            followCamera.FollowsAim = false;
            followCamera.SetTarget(doorFocus);
            followCamera.SetBaseFieldOfView(_fieldOfView);
            followCamera.SnapToTarget();
            _isPlaying = true;
            StartCoroutine(Play());
        }

        private void Update()
        {
            if (!_isPlaying)
            {
                return;
            }

            // Acts one frame late on purpose: the key that skips must not also make Kimi dodge.
            if (_skipRequested)
            {
                Skip();
                return;
            }

            Keyboard keyboard = Keyboard.current;
            _skipRequested = Time.timeScale > 0f && keyboard != null
                && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);

            if (Time.deltaTime > 0f)
            {
                _fieldOfView = Mathf.SmoothDamp(
                    _fieldOfView, _fieldOfViewTarget, ref _fieldOfViewVelocity, zoomSmoothSeconds);
                followCamera.SetBaseFieldOfView(_fieldOfView);
            }
        }

        private void OnDestroy()
        {
            _sfx?.Dispose();
        }

        private IEnumerator Play()
        {
            yield return new WaitForSeconds(silenceSeconds);
            for (int i = 0; i < knocks; i++)
            {
                yield return Knock();
            }

            Coroutine flight = StartCoroutine(FlyDoor());
            yield return BurstOut();
            yield return Act(KimiAction.HeadShake, dizzySeconds);
            yield return flight;

            for (int i = 0; i < stops.Length; i++)
            {
                if (i == stops.Length - 1)
                {
                    _fieldOfViewTarget = _defaultFieldOfView;
                }

                yield return Visit(stops[i]);
            }

            Finish();
        }

        private IEnumerator Knock()
        {
            PlaySound(AudioCueId.EnemyDamaged, KnockPitch);
            Shake(knockShake);
            Vector3 outward = Outward;
            Vector3 tiltAxis = Vector3.Cross(Vector3.up, outward);
            for (float time = 0f; time < knockSeconds; time += Time.deltaTime)
            {
                float t = time / knockSeconds;
                float push = t < KnockAttack ? t / KnockAttack : Mathf.Pow(1f - (t - KnockAttack) / (1f - KnockAttack), 3f);
                door.SetPositionAndRotation(
                    _doorClosed.position + outward * (push * knockDistance),
                    Quaternion.AngleAxis(push * knockTilt, tiltAxis) * _doorClosed.rotation);
                yield return null;
            }

            door.SetPositionAndRotation(_doorClosed.position, _doorClosed.rotation);
        }

        private IEnumerator FlyDoor()
        {
            PlaySound(AudioCueId.PlayerDamaged, HeavyPitch);
            Shake(burstShake);
            if (paperScraps != null)
            {
                paperScraps.Play();
            }

            var flight = new DoorFlight(
                _doorClosed, new Pose(doorRest.position, doorRest.rotation), flightHeight, flightTumbles);
            bool hasLanded = false;
            for (float time = 0f; time < flightSeconds; time += Time.deltaTime)
            {
                float t = time / flightSeconds;
                Pose pose = flight.Evaluate(t);
                door.SetPositionAndRotation(pose.position, pose.rotation);
                if (!hasLanded && t >= DoorFlight.ImpactAt)
                {
                    hasLanded = true;
                    PlaySound(AudioCueId.EnemyDamaged, HeavyPitch);
                    Shake(landingShake);
                }

                yield return null;
            }

            door.SetPositionAndRotation(doorRest.position, doorRest.rotation);
        }

        private IEnumerator BurstOut()
        {
            followCamera.SetTarget(player.transform);
            _fieldOfViewTarget = walkFieldOfView;
            Vector3 way = Flat(outsidePlace.position - insidePlace.position);
            _lookPoint = outsidePlace.position + way.normalized * 10f;
            for (float time = 0f; time < burstSeconds; time += Time.deltaTime)
            {
                float t = time / burstSeconds;
                Vector3 left = Flat(outsidePlace.position - player.transform.position);
                // Brakes at the end instead of stopping dead.
                Vector3 velocity = left / Mathf.Max(burstSeconds - time, 0.15f);
                player.SetScript(velocity, _lookPoint);
                kimiView.ShowAction(KimiAction.Bash, Mathf.Lerp(burstClipRange.x, burstClipRange.y, t), Yaw(way));
                yield return null;
            }

            player.SetScript(Vector3.zero, _lookPoint);
            kimiView.ClearAction();
        }

        private IEnumerator Visit(Stop stop)
        {
            float walkSpeed = tuningConfig.WalkSpeed;
            float patience = PatienceFactor * Flat(stop.Place.position - player.transform.position).magnitude / walkSpeed;
            for (float time = 0f; time < patience; time += Time.deltaTime)
            {
                Vector3 left = Flat(stop.Place.position - player.transform.position);
                if (left.magnitude < ArriveDistance)
                {
                    break;
                }

                _lookPoint = stop.LookOnTheWay != null
                    ? stop.LookOnTheWay.position
                    : player.transform.position + left.normalized * 10f;
                player.SetScript(left.normalized * walkSpeed, _lookPoint);
                yield return null;
            }

            if (stop.LookThere != null)
            {
                _lookPoint = stop.LookThere.position;
            }

            player.SetScript(Vector3.zero, _lookPoint);
            yield return Act(stop.Action, stop.Seconds);
        }

        private IEnumerator Act(KimiAction action, float seconds)
        {
            float yaw = Yaw(_lookPoint - player.transform.position);
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                if (action != KimiAction.None)
                {
                    kimiView.ShowAction(action, time / seconds, yaw);
                }

                yield return null;
            }

            kimiView.ClearAction();
        }

        private void Skip()
        {
            StopAllCoroutines();
            if (audioSource != null)
            {
                audioSource.Stop();
            }

            door.SetPositionAndRotation(doorRest.position, doorRest.rotation);
            player.ResetState(stops[stops.Length - 1].Place.position);
            followCamera.SetTarget(player.transform);
            followCamera.SetBaseFieldOfView(_defaultFieldOfView);
            followCamera.SnapToTarget();
            Finish();
        }

        private void Finish()
        {
            _isPlaying = false;
            kimiView.ClearAction();
            SetPassThrough(false);
            // The door moved; the player may step on it right away.
            Physics.SyncTransforms();
            player.ClearScript();
            followCamera.FollowsAim = true;
            followCamera.SetBaseFieldOfView(_defaultFieldOfView);
            bookPages.enabled = true;
        }

        private void SetPassThrough(bool canPass)
        {
            var body = player.GetComponent<CharacterController>();
            foreach (Collider obstacle in passThrough)
            {
                if (obstacle != null)
                {
                    Physics.IgnoreCollision(body, obstacle, canPass);
                }
            }
        }

        private void PlaySound(AudioCueId cue, float pitch)
        {
            if (audioSource != null)
            {
                audioSource.pitch = pitch;
                audioSource.PlayOneShot(_sfx.GetClip(cue));
            }
        }

        private void Shake(float trauma)
        {
            if (screenShake != null)
            {
                screenShake.AddTrauma(trauma);
            }
        }

        private Vector3 Outward => Flat(outsidePlace.position - insidePlace.position).normalized;

        private static Vector3 Flat(Vector3 value)
        {
            value.y = 0f;
            return value;
        }

        private static float Yaw(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        private void OnDrawGizmosSelected()
        {
            if (stops == null || outsidePlace == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Vector3 from = outsidePlace.position;
            foreach (Stop stop in stops)
            {
                if (stop.Place == null)
                {
                    continue;
                }

                Gizmos.DrawLine(from, stop.Place.position);
                Gizmos.DrawWireSphere(stop.Place.position, ArriveDistance);
                from = stop.Place.position;
            }
        }
    }
}
