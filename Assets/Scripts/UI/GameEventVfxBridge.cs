using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.UI
{
    /// <summary>
    /// Pure EDA listener spawning lightweight WebGL2-safe pooled primitive burst particles
    /// anchored to the official FPE color palette. Zero direct references to Player, Combat, or Enemies.
    /// </summary>
    public class GameEventVfxBridge : MonoBehaviour
    {
        private static readonly Color WarmCream = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Color CharcoalInk = new Color(0.169f, 0.169f, 0.169f, 1f);
        private static readonly Color EditorRed = new Color(0.753f, 0.224f, 0.169f, 1f);
        private static readonly Color SlateBlue = new Color(0.478f, 0.553f, 0.651f, 1f);

        private struct ParticleSlot
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public float Age;
            public float Lifetime;
            public float InitialScale;
            public bool Active;
        }

        [Header("Event Bus & Accessibility")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        [Header("Official FPE Materials (Optional)")]
        [SerializeField] private Material inkMaterial;
        [SerializeField] private Material creamMaterial;
        [SerializeField] private Material redMaterial;
        [SerializeField] private Material slateMaterial;

        [Header("Pool Tuning")]
        [SerializeField, Min(8)] private int poolSize = 48;
        [SerializeField] private float gravity = 11f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private ParticleSlot[] _pool;
        private int _nextIndex;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            EnsureFallbackMaterials();
            BuildPool();
        }

        private void OnEnable()
        {
            SubscribeAll();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        private void Update()
        {
            if (_pool == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            for (int i = 0; i < _pool.Length; i++)
            {
                if (!_pool[i].Active)
                {
                    continue;
                }

                _pool[i].Age += dt;
                if (_pool[i].Age >= _pool[i].Lifetime)
                {
                    _pool[i].Active = false;
                    _pool[i].Transform.gameObject.SetActive(false);
                    continue;
                }

                _pool[i].Velocity.y -= gravity * dt;
                _pool[i].Transform.position += _pool[i].Velocity * dt;
                _pool[i].Transform.Rotate(0f, 180f * dt, 90f * dt, Space.Self);

                float t = 1f - (_pool[i].Age / _pool[i].Lifetime);
                float scale = _pool[i].InitialScale * Mathf.Clamp01(t);
                _pool[i].Transform.localScale = new Vector3(scale, scale, scale);
            }
        }

        private void SubscribeAll()
        {
            UnsubscribeAll();

            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (gameManager == null || gameManager.EventBus == null)
            {
                return;
            }

            IEventBus bus = gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<EnemyKilledEvent>(HandleEnemyKilled));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(HandleProjectileReflected));
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _subscriptions.Add(bus.Subscribe<PlayerDodgedEvent>(HandlePlayerDodged));
            _subscriptions.Add(bus.Subscribe<PlayerShotEvent>(HandlePlayerShot));
        }

        private void UnsubscribeAll()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandleEnemyKilled(EnemyKilledEvent evt)
        {
            SpawnBurst(evt.Position + Vector3.up * 0.4f, inkMaterial, 5, 3.6f, 0.42f, 0.18f);
            SpawnBurst(evt.Position + Vector3.up * 0.45f, creamMaterial, 4, 3.0f, 0.48f, 0.15f);
        }

        private void HandleProjectileReflected(ProjectileReflectedEvent evt)
        {
            if (IsWhiteFlashDisabled())
            {
                SpawnBurst(evt.Position, slateMaterial, 4, 2.8f, 0.25f, 0.13f);
                return;
            }

            SpawnBurst(evt.Position, redMaterial, 6, 4.4f, 0.28f, 0.14f);
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            SpawnBurst(evt.HitPoint, redMaterial, 5, 3.4f, 0.30f, 0.14f);
        }

        private void HandlePlayerDodged(PlayerDodgedEvent evt)
        {
            if (IsWhiteFlashDisabled())
            {
                return;
            }

            SpawnBurst(evt.Position + Vector3.up * 0.15f, creamMaterial, 4, 2.0f, 0.30f, 0.13f);
        }

        private void HandlePlayerShot(PlayerShotEvent evt)
        {
            SpawnBurst(evt.Origin, slateMaterial, 2, 2.2f, 0.14f, 0.08f);
        }

        private void SpawnBurst(Vector3 origin, Material mat, int count, float speed, float lifetime, float scale)
        {
            if (_pool == null || _pool.Length == 0 || mat == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                int idx = _nextIndex;
                _nextIndex = (_nextIndex + 1) % _pool.Length;

                ref ParticleSlot slot = ref _pool[idx];
                slot.Active = true;
                slot.Age = 0f;
                slot.Lifetime = lifetime;
                slot.InitialScale = scale;

                Vector2 dir2D = UnityEngine.Random.insideUnitCircle.normalized;
                slot.Velocity = new Vector3(dir2D.x * speed, UnityEngine.Random.Range(1.8f, speed * 0.9f), dir2D.y * speed);

                slot.Transform.position = origin;
                slot.Transform.localScale = new Vector3(scale, scale, scale);
                slot.Renderer.sharedMaterial = mat;
                slot.Transform.gameObject.SetActive(true);
            }
        }

        private bool IsWhiteFlashDisabled()
        {
            return accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
        }

        private void BuildPool()
        {
            _pool = new ParticleSlot[poolSize];
            Transform root = new GameObject("VfxParticlePool").transform;
            root.SetParent(transform, false);

            for (int i = 0; i < poolSize; i++)
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = $"PaperBit_{i:00}";
                cube.transform.SetParent(root, false);

                Collider col = cube.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = inkMaterial;

                cube.SetActive(false);

                _pool[i] = new ParticleSlot
                {
                    Transform = cube.transform,
                    Renderer = renderer,
                    Active = false
                };
            }
        }

        private void EnsureFallbackMaterials()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlitShader == null)
            {
                unlitShader = Shader.Find("Unlit/Color");
            }

            if (inkMaterial == null && unlitShader != null)
            {
                inkMaterial = CreateSolidMaterial(unlitShader, CharcoalInk, "VfxFallbackInk");
            }

            if (creamMaterial == null && unlitShader != null)
            {
                creamMaterial = CreateSolidMaterial(unlitShader, WarmCream, "VfxFallbackCream");
            }

            if (redMaterial == null && unlitShader != null)
            {
                redMaterial = CreateSolidMaterial(unlitShader, EditorRed, "VfxFallbackRed");
            }

            if (slateMaterial == null && unlitShader != null)
            {
                slateMaterial = CreateSolidMaterial(unlitShader, SlateBlue, "VfxFallbackSlate");
            }
        }

        private static Material CreateSolidMaterial(Shader shader, Color color, string matName)
        {
            Material mat = new Material(shader)
            {
                name = matName,
                color = color
            };
            mat.SetColor("_BaseColor", color);
            return mat;
        }
    }
}
