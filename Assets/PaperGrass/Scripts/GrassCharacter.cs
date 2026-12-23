using System.Collections.Generic;
using UnityEngine;

namespace PaperGrass
{
    /// <summary>Put this on anything that should push the grass aside.</summary>
    [ExecuteAlways]
    public sealed class GrassCharacter : MonoBehaviour
    {
        private static readonly List<GrassCharacter> ActiveCharacters = new List<GrassCharacter>();

        [Tooltip("Radius of the pushed grass in metres.")]
        [SerializeField, Min(0.01f)] private float _radius = 0.5f;

        public static IReadOnlyList<GrassCharacter> Active => ActiveCharacters;

        public Vector4 PositionAndRadius
        {
            get
            {
                Vector3 position = transform.position;
                return new Vector4(position.x, position.y, position.z, _radius);
            }
        }

        private void OnEnable()
        {
            ActiveCharacters.Add(this);
        }

        private void OnDisable()
        {
            ActiveCharacters.Remove(this);
        }
    }
}
