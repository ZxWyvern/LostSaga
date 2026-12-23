using System.Collections.Generic;
using UnityEngine;

namespace PaperGrass
{
    /// <summary>Tells the grass shader where all characters are, at a low rate to match the stepped animation.</summary>
    [ExecuteAlways]
    public sealed class GrassCharacterManager : MonoBehaviour
    {
        private const int MaxCharacters = 64;
        private static readonly int CharactersId = Shader.PropertyToID("_GrassCharacters");
        private static readonly int CharacterCountId = Shader.PropertyToID("_GrassCharacterCount");

        [SerializeField, Min(1f)] private float _updatesPerSecond = 10f;

        private readonly Vector4[] _positions = new Vector4[MaxCharacters];
        private float _elapsed;

        private void OnEnable()
        {
            Apply();
        }

        private void OnDisable()
        {
            Shader.SetGlobalInt(CharacterCountId, 0);
        }

        private void Update()
        {
            float interval = 1f / _updatesPerSecond;
            _elapsed += Time.deltaTime;
            if (_elapsed >= interval || !Application.isPlaying)
            {
                _elapsed = Mathf.Repeat(_elapsed, interval);
                Apply();
            }
        }

        public void Apply()
        {
            IReadOnlyList<GrassCharacter> characters = GrassCharacter.Active;
            int count = Mathf.Min(characters.Count, MaxCharacters);
            for (int i = 0; i < count; i++)
            {
                _positions[i] = characters[i].PositionAndRadius;
            }

            Shader.SetGlobalVectorArray(CharactersId, _positions);
            Shader.SetGlobalInt(CharacterCountId, count);
        }
    }
}
