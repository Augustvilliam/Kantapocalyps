using System;

namespace Kantarellworld
{
    public sealed class MushroomHealth
    {
        public float Maximum { get; }
        public float Current { get; private set; }
        public float DisconnectedDecay { get; }
        public bool IsAlive => Current > 0;

        public MushroomHealth(float maximum, float decay)
        {
            if (float.IsNaN(maximum) || float.IsInfinity(maximum) || maximum <= 0
                || float.IsNaN(decay) || float.IsInfinity(decay) || decay < 0) throw new ArgumentOutOfRangeException();
            Maximum = Current = maximum;
            DisconnectedDecay = decay;
        }

        public void Advance(float seconds, bool connected, bool original)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!original && !connected && IsAlive) Current = Math.Max(0,Current - seconds * DisconnectedDecay);
        }
    }
}
