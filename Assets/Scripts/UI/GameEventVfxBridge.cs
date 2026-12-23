using System;
using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Player;
using UnityEngine;

namespace LostInFolds.UI
{
    /// <summary>
    /// Pure EDA listener spawning lightweight WebGL2-safe pooled paper-craft VFX
    /// anchored to the official FPE color palette. Zero direct combat/enemy coupling.
    /// </summary>
    public class GameEventVfxBridge : MonoBehaviour
    {
        private static readonly Color WarmCream = new Color(0.957f, 0.922f, 0.867f, 1f);
        private static readonly Color KraftTan = new Color(0.788f, 0.659f, 0.510f, 1f);
        private static readonly Color CharcoalInk = new Color(0.169f, 0.169f, 0.169f, 1f);
        private static readonly Color EditorRed = new Color(0.753f, 0.224f, 0.169f, 1f);
        private static readonly Color SlateBlue = new Color(0.478f, 0.553f, 0.651f, 1f);

        private enum ParticleKind : byte
        {
            PaperScrap = 0,
            InkBlob = 1,
            Staple = 2,
            ShockwaveRing = 3
        }

        private struct ParticleSlot
        {
            public Transform Transform;
            public MeshFilter MeshFilter;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public Vector3 AngularVelocity;
            public Vector3 BaseScale;
            public float Age;
            public float Lifetime;
            public float Drag;
            public float GravityMultiplier;
            public float EndScaleMultiplier;
            public ParticleKind Kind;
            public bool Active;
        }

        [Header("Event Bus & Accessibility")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private AccessibilitySettings accessibilitySettings;

        [Header("Official FPE Materials (Optional)")]
        [SerializeField] private Material inkMaterial;
        [SerializeField] private Material creamMaterial;
        [SerializeField] private Material kraftMaterial;
        [SerializeField] private Material redMaterial;
        [SerializeField] private Material slateMaterial;

        [Header("Pool Tuning")]
        [SerializeField, Min(16)] private int poolSize = 72;
        [SerializeField] private float gravity = 12f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<Material> _createdMaterials = new List<Material>();
        private ParticleSlot[] _pool;
        private int _nextIndex;

        private Mesh _cubeMesh;
        private Mesh _ringMesh;
        private Transform _playerTransformCache;

        private void Awake()
        {
            if (gameManager == null)
            {
                gameManager = FindFirstObjectByType<GameManager>();
            }

            if (accessibilitySettings == null && gameManager != null)
            {
                accessibilitySettings = gameManager.AccessibilitySettings;
            }

            EnsureFallbackMaterials();
            BuildProceduralMeshes();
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

        private void OnDestroy()
        {
            if (_ringMesh != null)
            {
                Destroy(_ringMesh);
                _ringMesh = null;
            }

            for (int i = 0; i < _createdMaterials.Count; i++)
            {
                if (_createdMaterials[i] != null)
                {
                    Destroy(_createdMaterials[i]);
                }
            }

            _createdMaterials.Clear();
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
                ref ParticleSlot slot = ref _pool[i];
                if (!slot.Active)
                {
                    continue;
                }

                slot.Age += dt;
                if (slot.Age >= slot.Lifetime)
                {
                    slot.Active = false;
                    slot.Transform.gameObject.SetActive(false);
                    continue;
                }

                float normalizedAge = slot.Age / slot.Lifetime;

                if (slot.Kind == ParticleKind.ShockwaveRing)
                {
                    float easeOut = 1f - Mathf.Pow(1f - normalizedAge, 3f);
                    float scaleFactor = Mathf.Lerp(1f, slot.EndScaleMultiplier, easeOut);
                    float thicknessY = Mathf.Lerp(1f, 0.15f, normalizedAge);
                    slot.Transform.localScale = new Vector3(
                        slot.BaseScale.x * scaleFactor,
                        slot.BaseScale.y * thicknessY,
                        slot.BaseScale.z * scaleFactor);
                    slot.Transform.Rotate(slot.AngularVelocity * dt, Space.Self);
                    continue;
                }

                if (slot.Drag > 0f)
                {
                    float damp = Mathf.Max(0f, 1f - slot.Drag * dt);
                    slot.Velocity.x *= damp;
                    slot.Velocity.z *= damp;
                }

                slot.Velocity.y -= gravity * slot.GravityMultiplier * dt;

                Vector3 nextPos = slot.Transform.position + slot.Velocity * dt;
                if (nextPos.y < 0.04f && slot.Velocity.y < 0f)
                {
                    nextPos.y = 0.04f;
                    if (slot.Kind == ParticleKind.Staple)
                    {
                        slot.Velocity.y = -slot.Velocity.y * 0.35f;
                        slot.Velocity.x *= 0.65f;
                        slot.Velocity.z *= 0.65f;
                    }
                    else
                    {
                        slot.Velocity.y = 0f;
                        slot.Velocity.x *= 0.4f;
                        slot.Velocity.z *= 0.4f;
                    }
                }

                slot.Transform.position = nextPos;
                slot.Transform.Rotate(slot.AngularVelocity * dt, Space.Self);

                float lifeRemaining = 1f - normalizedAge;
                float scaleT = slot.Kind == ParticleKind.InkBlob
                    ? Mathf.Clamp01(lifeRemaining * 1.25f)
                    : Mathf.Clamp01(lifeRemaining);
                slot.Transform.localScale = slot.BaseScale * scaleT;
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
            _subscriptions.Add(bus.Subscribe<PlayerShotEvent>(HandlePlayerShot));
            _subscriptions.Add(bus.Subscribe<EnemyDamagedEvent>(HandleEnemyDamaged));
            _subscriptions.Add(bus.Subscribe<EnemyKilledEvent>(HandleEnemyKilled));
            _subscriptions.Add(bus.Subscribe<ProjectileReflectedEvent>(HandleProjectileReflected));
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _subscriptions.Add(bus.Subscribe<PlayerDodgedEvent>(HandlePlayerDodged));
            _subscriptions.Add(bus.Subscribe<ComponentPickedUpEvent>(HandleComponentPickedUp));
            _subscriptions.Add(bus.Subscribe<EraserStalledEvent>(HandleEraserStalled));
        }

        private void UnsubscribeAll()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandlePlayerShot(PlayerShotEvent evt)
        {
            Vector3 forward = evt.Direction.sqrMagnitude > 0.001f ? evt.Direction.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            if (right.sqrMagnitude < 0.001f)
            {
                right = Vector3.right;
            }

            // Crisp muzzle snap sparks along shot direction.
            Material snapMat = IsWhiteFlashDisabled() ? slateMaterial : creamMaterial;
            SpawnDirectionalBurst(evt.Origin, forward, snapMat, ParticleKind.PaperScrap, 2, 4.2f, 0.12f, new Vector3(0.08f, 0.02f, 0.14f), 0.25f);

            // Ejected metallic staple casing kicking right & up.
            Vector3 ejectDir = (right * 0.85f - forward * 0.25f + Vector3.up * 0.9f).normalized;
            SpawnParticle(
                evt.Origin + right * 0.12f,
                ejectDir * UnityEngine.Random.Range(3.2f, 4.6f),
                new Vector3(540f, 360f, 480f),
                slateMaterial,
                ParticleKind.Staple,
                0.38f,
                new Vector3(0.045f, 0.02f, 0.14f),
                1.1f,
                0.5f,
                1f);
        }

        private void HandleEnemyDamaged(EnemyDamagedEvent evt)
        {
            Vector3 pos = evt.Position + Vector3.up * 0.25f;
            SpawnRadialBurst(pos, inkMaterial, ParticleKind.InkBlob, 3, 2.8f, 0.28f, new Vector3(0.11f, 0.11f, 0.11f), 1.0f, 1.0f);
            SpawnRadialBurst(pos, kraftMaterial, ParticleKind.PaperScrap, 2, 2.6f, 0.34f, new Vector3(0.14f, 0.02f, 0.11f), 0.7f, 2.5f);

            if (evt.IsReflectedOrCritical)
            {
                Material critMat = IsWhiteFlashDisabled() ? slateMaterial : redMaterial;
                SpawnRadialBurst(pos, critMat, ParticleKind.PaperScrap, 3, 4.0f, 0.24f, new Vector3(0.13f, 0.02f, 0.13f), 0.5f, 2.0f);
            }
        }

        private void HandleEnemyKilled(EnemyKilledEvent evt)
        {
            Vector3 pos = evt.Position + Vector3.up * 0.4f;
            // Heavy ink splatter + fluttering paper scraps in Charcoal Ink, Warm Cream & Kraft Tan.
            SpawnRadialBurst(pos, inkMaterial, ParticleKind.InkBlob, 6, 4.2f, 0.42f, new Vector3(0.16f, 0.16f, 0.16f), 1.1f, 1.2f);
            SpawnRadialBurst(pos + Vector3.up * 0.05f, creamMaterial, ParticleKind.PaperScrap, 5, 3.6f, 0.55f, new Vector3(0.20f, 0.02f, 0.14f), 0.55f, 3.2f);
            SpawnRadialBurst(pos + Vector3.up * 0.05f, kraftMaterial, ParticleKind.PaperScrap, 4, 3.2f, 0.58f, new Vector3(0.18f, 0.02f, 0.13f), 0.5f, 3.4f);
        }

        private void HandleProjectileReflected(ProjectileReflectedEvent evt)
        {
            bool noFlash = IsWhiteFlashDisabled();
            Material ringMat = noFlash ? slateMaterial : redMaterial;
            Material sparkMat = noFlash ? inkMaterial : creamMaterial;

            // Expanding Ruler Slash shockwave ring + directional sparks.
            SpawnRing(evt.Position, ringMat, 0.24f, 0.35f, 5.2f);
            Vector3 dir = evt.NewDirection.sqrMagnitude > 0.001f ? evt.NewDirection.normalized : Vector3.forward;
            SpawnDirectionalBurst(evt.Position, dir, sparkMat, ParticleKind.PaperScrap, 5, 5.2f, 0.26f, new Vector3(0.14f, 0.02f, 0.14f), 0.4f);
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            Vector3 pos = evt.HitPoint + Vector3.up * 0.2f;
            Material hitMat = IsWhiteFlashDisabled() ? inkMaterial : redMaterial;
            SpawnRadialBurst(pos, hitMat, ParticleKind.InkBlob, 5, 3.6f, 0.32f, new Vector3(0.13f, 0.13f, 0.13f), 1.0f, 1.2f);
            SpawnRadialBurst(pos, creamMaterial, ParticleKind.PaperScrap, 4, 3.1f, 0.40f, new Vector3(0.16f, 0.02f, 0.12f), 0.6f, 2.8f);
        }

        private void HandlePlayerDodged(PlayerDodgedEvent evt)
        {
            // Respect DisableWhiteFlash: swap bright cream puff for matte Kraft Tan + Charcoal Ink fold puffs.
            bool noFlash = IsWhiteFlashDisabled();
            Material puffMat = noFlash ? kraftMaterial : creamMaterial;
            Material foldMat = noFlash ? inkMaterial : slateMaterial;

            Vector3 backDir = evt.Direction.sqrMagnitude > 0.001f ? -evt.Direction.normalized : -Vector3.forward;
            Vector3 origin = evt.Position + Vector3.up * 0.15f;

            SpawnDirectionalBurst(origin, backDir, puffMat, ParticleKind.PaperScrap, 4, 2.4f, 0.32f, new Vector3(0.16f, 0.02f, 0.14f), 0.35f);
            SpawnDirectionalBurst(origin + Vector3.up * 0.1f, backDir, foldMat, ParticleKind.PaperScrap, 2, 1.8f, 0.26f, new Vector3(0.13f, 0.02f, 0.11f), 0.3f);
        }

        private void HandleComponentPickedUp(ComponentPickedUpEvent evt)
        {
            Vector3 origin = ResolvePlayerPosition() + Vector3.up * 0.35f;
            Material accentMat = IsWhiteFlashDisabled() ? slateMaterial : creamMaterial;

            SpawnRing(origin, slateMaterial, 0.42f, 0.4f, 6.5f);
            SpawnRadialBurst(origin, slateMaterial, ParticleKind.PaperScrap, 6, 4.0f, 0.62f, new Vector3(0.18f, 0.02f, 0.14f), 0.35f, 2.6f);
            SpawnRadialBurst(origin, accentMat, ParticleKind.PaperScrap, 5, 3.5f, 0.58f, new Vector3(0.16f, 0.02f, 0.12f), 0.3f, 2.8f);
        }

        private void HandleEraserStalled(EraserStalledEvent evt)
        {
            Vector3 pos = evt.WorldPosition + Vector3.up * 0.2f;
            SpawnRing(pos, slateMaterial, 0.32f, 0.35f, 4.8f);
            SpawnRadialBurst(pos, slateMaterial, ParticleKind.PaperScrap, 4, 3.0f, 0.45f, new Vector3(0.15f, 0.02f, 0.12f), 0.35f, 2.5f);
            SpawnRadialBurst(pos, kraftMaterial, ParticleKind.PaperScrap, 3, 2.5f, 0.48f, new Vector3(0.14f, 0.02f, 0.11f), 0.3f, 2.6f);
        }

        private Vector3 ResolvePlayerPosition()
        {
            if (_playerTransformCache == null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null)
                {
                    _playerTransformCache = player.transform;
                }
            }

            return _playerTransformCache != null ? _playerTransformCache.position : transform.position;
        }

        private void SpawnRing(Vector3 origin, Material mat, float lifetime, float baseRadius, float endScaleMultiplier)
        {
            if (_ringMesh == null || mat == null)
            {
                return;
            }

            SpawnParticle(
                origin + Vector3.up * 0.06f,
                Vector3.zero,
                new Vector3(0f, 120f, 0f),
                mat,
                ParticleKind.ShockwaveRing,
                lifetime,
                new Vector3(baseRadius, 0.08f, baseRadius),
                0f,
                0f,
                endScaleMultiplier);
        }

        private void SpawnRadialBurst(
            Vector3 origin,
            Material mat,
            ParticleKind kind,
            int count,
            float speed,
            float lifetime,
            Vector3 baseScale,
            float gravityMultiplier,
            float drag)
        {
            if (mat == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Vector2 dir2D = UnityEngine.Random.insideUnitCircle;
                if (dir2D.sqrMagnitude < 0.001f)
                {
                    dir2D = Vector2.right;
                }
                dir2D.Normalize();

                float spd = speed * UnityEngine.Random.Range(0.75f, 1.2f);
                Vector3 vel = new Vector3(dir2D.x * spd, UnityEngine.Random.Range(1.6f, spd * 0.95f), dir2D.y * spd);
                Vector3 angVel = kind == ParticleKind.PaperScrap
                    ? new Vector3(UnityEngine.Random.Range(-420f, 420f), UnityEngine.Random.Range(-360f, 360f), UnityEngine.Random.Range(-420f, 420f))
                    : new Vector3(180f, 240f, 140f);

                SpawnParticle(
                    origin,
                    vel,
                    angVel,
                    mat,
                    kind,
                    lifetime * UnityEngine.Random.Range(0.85f, 1.15f),
                    baseScale * UnityEngine.Random.Range(0.85f, 1.2f),
                    gravityMultiplier,
                    drag,
                    1f);
            }
        }

        private void SpawnDirectionalBurst(
            Vector3 origin,
            Vector3 direction,
            Material mat,
            ParticleKind kind,
            int count,
            float speed,
            float lifetime,
            Vector3 baseScale,
            float gravityMultiplier)
        {
            if (mat == null)
            {
                return;
            }

            Vector3 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.forward;
            for (int i = 0; i < count; i++)
            {
                Vector3 jitter = new Vector3(
                    UnityEngine.Random.Range(-0.45f, 0.45f),
                    UnityEngine.Random.Range(0.15f, 0.65f),
                    UnityEngine.Random.Range(-0.45f, 0.45f));
                Vector3 vel = (dir + jitter).normalized * (speed * UnityEngine.Random.Range(0.75f, 1.2f));
                Vector3 angVel = new Vector3(
                    UnityEngine.Random.Range(-360f, 360f),
                    UnityEngine.Random.Range(-360f, 360f),
                    UnityEngine.Random.Range(-360f, 360f));

                SpawnParticle(
                    origin,
                    vel,
                    angVel,
                    mat,
                    kind,
                    lifetime * UnityEngine.Random.Range(0.85f, 1.15f),
                    baseScale * UnityEngine.Random.Range(0.85f, 1.15f),
                    gravityMultiplier,
                    2.0f,
                    1f);
            }
        }

        private void SpawnParticle(
            Vector3 origin,
            Vector3 velocity,
            Vector3 angularVelocity,
            Material mat,
            ParticleKind kind,
            float lifetime,
            Vector3 baseScale,
            float gravityMultiplier,
            float drag,
            float endScaleMultiplier)
        {
            if (_pool == null || _pool.Length == 0 || mat == null)
            {
                return;
            }

            int idx = _nextIndex;
            _nextIndex = (_nextIndex + 1) % _pool.Length;

            ref ParticleSlot slot = ref _pool[idx];
            slot.Active = true;
            slot.Age = 0f;
            slot.Lifetime = Mathf.Max(0.05f, lifetime);
            slot.Velocity = velocity;
            slot.AngularVelocity = angularVelocity;
            slot.BaseScale = baseScale;
            slot.GravityMultiplier = gravityMultiplier;
            slot.Drag = drag;
            slot.EndScaleMultiplier = endScaleMultiplier;
            slot.Kind = kind;

            slot.MeshFilter.sharedMesh = kind == ParticleKind.ShockwaveRing && _ringMesh != null ? _ringMesh : _cubeMesh;
            slot.Transform.position = origin;
            slot.Transform.rotation = kind == ParticleKind.ShockwaveRing
                ? Quaternion.identity
                : UnityEngine.Random.rotationUniform;
            slot.Transform.localScale = baseScale;
            slot.Renderer.sharedMaterial = mat;
            slot.Transform.gameObject.SetActive(true);
        }

        private bool IsWhiteFlashDisabled()
        {
            if (accessibilitySettings == null && gameManager != null)
            {
                accessibilitySettings = gameManager.AccessibilitySettings;
            }

            return accessibilitySettings != null && accessibilitySettings.DisableWhiteFlash;
        }

        private void BuildPool()
        {
            _pool = new ParticleSlot[poolSize];
            Transform root = new GameObject("VfxParticlePool").transform;
            root.SetParent(transform, false);

            for (int i = 0; i < poolSize; i++)
            {
                GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bit.name = $"PaperBit_{i:00}";
                bit.transform.SetParent(root, false);

                Collider col = bit.GetComponent<Collider>();
                if (col != null)
                {
                    Destroy(col);
                }

                MeshFilter meshFilter = bit.GetComponent<MeshFilter>();
                if (_cubeMesh == null && meshFilter != null)
                {
                    _cubeMesh = meshFilter.sharedMesh;
                }

                MeshRenderer renderer = bit.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = inkMaterial;

                bit.SetActive(false);

                _pool[i] = new ParticleSlot
                {
                    Transform = bit.transform,
                    MeshFilter = meshFilter,
                    Renderer = renderer,
                    Active = false
                };
            }
        }

        private void BuildProceduralMeshes()
        {
            // Lightweight 16-segment flat paper ring mesh for WebGL-safe shockwave VFX.
            const int segments = 16;
            const float innerRadius = 0.72f;
            const float outerRadius = 1.0f;

            Mesh ring = new Mesh { name = "VfxPaperRing" };
            Vector3[] vertices = new Vector3[segments * 2];
            int[] triangles = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);

                vertices[i * 2] = new Vector3(cos * innerRadius, 0f, sin * innerRadius);
                vertices[i * 2 + 1] = new Vector3(cos * outerRadius, 0f, sin * outerRadius);

                int next = (i + 1) % segments;
                int triIdx = i * 6;
                triangles[triIdx] = i * 2;
                triangles[triIdx + 1] = next * 2 + 1;
                triangles[triIdx + 2] = i * 2 + 1;
                triangles[triIdx + 3] = i * 2;
                triangles[triIdx + 4] = next * 2;
                triangles[triIdx + 5] = next * 2 + 1;
            }

            ring.vertices = vertices;
            ring.triangles = triangles;
            ring.RecalculateNormals();
            ring.RecalculateBounds();
            _ringMesh = ring;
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

            if (kraftMaterial == null && unlitShader != null)
            {
                kraftMaterial = CreateSolidMaterial(unlitShader, KraftTan, "VfxFallbackKraft");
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

        private Material CreateSolidMaterial(Shader shader, Color color, string matName)
        {
            Material mat = new Material(shader)
            {
                name = matName,
                color = color
            };
            mat.SetColor("_BaseColor", color);
            _createdMaterials.Add(mat);
            return mat;
        }
    }
}
