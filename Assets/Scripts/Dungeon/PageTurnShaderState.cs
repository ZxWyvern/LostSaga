using UnityEngine;

namespace LostInFolds.Dungeon
{
    /// <summary>Hands the shape of the turning sheet to PageTurn.hlsl, which bends and squashes the page content.</summary>
    public static class PageTurnShaderState
    {
        /// <summary>Must match PAGE_POINTS in PageTurn.hlsl.</summary>
        public const int PointCount = 37;
        /// <summary>Must match PAGE_CEILINGS in PageTurn.hlsl.</summary>
        private const int CeilingCount = 33;
        private const float OpenSky = 1000f;

        private static readonly int TurnId = Shader.PropertyToID("_PageTurn");
        private static readonly int Turn2Id = Shader.PropertyToID("_PageTurn2");
        private static readonly int HingeId = Shader.PropertyToID("_PageHinge");
        private static readonly int LengthId = Shader.PropertyToID("_PageLength");
        private static readonly int FarId = Shader.PropertyToID("_PageSheetFar");
        private static readonly int NearId = Shader.PropertyToID("_PageSheetNear");
        private static readonly int CeilingId = Shader.PropertyToID("_PageCeiling");
        private static readonly Vector4[] Ceilings = new Vector4[CeilingCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            Shader.SetGlobalVector(TurnId, Vector4.zero);
        }

        /// <param name="direction">+1 when the right page lifts, -1 when the left page lifts.</param>
        /// <param name="press">How flat the lifting page's content is, 0..1.</param>
        /// <param name="liftOpacity">Opacity of what rides on the sheet.</param>
        /// <param name="acrossOpacity">Opacity of what lies across the spine.</param>
        public static void Set(int direction, float press, float liftOpacity, float acrossOpacity)
        {
            Shader.SetGlobalVector(TurnId, new Vector4(1f, direction, press, liftOpacity));
            Shader.SetGlobalVector(Turn2Id, new Vector4(acrossOpacity, 0f, 0f, 0f));
        }

        /// <param name="far">Sheet points at the far end: world z, world y, normal z, normal y.</param>
        /// <param name="near">The same at the end near the camera.</param>
        public static void SetSheet(int direction, Vector3 hinge, Vector2 size, Vector4[] far, Vector4[] near)
        {
            Shader.SetGlobalVector(HingeId, new Vector4(hinge.z, hinge.y, hinge.x - size.x * 0.5f, size.x));
            Shader.SetGlobalFloat(LengthId, size.y);
            Shader.SetGlobalVectorArray(FarId, far);
            Shader.SetGlobalVectorArray(NearId, near);

            for (int i = 0; i < CeilingCount; i++)
            {
                float z = hinge.z - direction * size.y * i / (CeilingCount - 1);
                Ceilings[i] = new Vector4(GetLowest(far, z), GetLowest(near, z), 0f, 0f);
            }

            Shader.SetGlobalVectorArray(CeilingId, Ceilings);
        }

        /// <summary>Lowest height of the sheet at a place along the book, or open sky where it is not overhead.</summary>
        public static float GetLowest(Vector4[] sheet, float z)
        {
            float lowest = OpenSky;
            for (int i = 1; i < sheet.Length; i++)
            {
                float from = sheet[i - 1].x;
                float to = sheet[i].x;
                if ((z - from) * (z - to) > 0f || Mathf.Approximately(from, to))
                {
                    continue;
                }

                lowest = Mathf.Min(lowest, Mathf.Lerp(sheet[i - 1].y, sheet[i].y, (z - from) / (to - from)));
            }

            return lowest;
        }
    }
}
