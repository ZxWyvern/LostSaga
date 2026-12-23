using System;

namespace LostInFolds.Dungeon
{
    /// <summary>
    /// Pure shape of a turning paper sheet. A share of 0 lies on the right page, 1 on the left page; every spot of the
    /// sheet gets its own share, which is what bends the paper.
    /// </summary>
    public readonly struct PageCurl
    {
        // Ripples travelling from the spine to the free edge while the sheet is in the air.
        private const double RippleCount = 1.2;
        private const double RippleTravel = 1.6;

        private readonly float _curl;
        private readonly float _twist;
        private readonly float _ripple;

        /// <param name="curl">The free edge is pulled ahead at first and drags behind in the air when landing.</param>
        /// <param name="twist">The corner near the reader goes first, as if picked up by hand.</param>
        /// <param name="ripple">Slight flutter of thin paper.</param>
        public PageCurl(float curl, float twist, float ripple)
        {
            _curl = curl;
            _twist = twist;
            _ripple = ripple;
        }

        /// <param name="progress">Turn of the whole sheet, 0..1.</param>
        /// <param name="along">0 at the spine, 1 at the free edge.</param>
        /// <param name="across">0 at the far side, 1 at the side near the reader.</param>
        public float GetShare(float progress, float along, float across)
        {
            double p = Math.Max(0.0, Math.Min(1.0, progress));
            double airborne = Math.Sin(p * Math.PI);
            double bend = _curl * Math.Sin(p * Math.PI * 2.0) * (2.0 * along - 1.0);
            double corner = _twist * airborne * airborne * Math.Cos(p * Math.PI) * (across - 0.5) * along * 2.0;
            double flutter = _ripple * airborne * airborne * along
                * Math.Sin((along * RippleCount - p * RippleTravel) * Math.PI * 2.0);
            return (float)Math.Max(0.0, Math.Min(1.0, p + bend + corner + flutter));
        }
    }
}
