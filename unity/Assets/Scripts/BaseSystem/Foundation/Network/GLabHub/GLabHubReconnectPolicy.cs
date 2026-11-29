using System;

namespace Foundation.GLabHub
{
    /// <summary>
    /// Exponential backoff for automatic reconnection: <c>initial * 2^(attempt-1)</c>, capped at
    /// <see cref="MaxDelay"/> (30 s by contract), with optional jitter.
    /// Pure and deterministic when <see cref="JitterRatio"/> is 0 — EditMode test target.
    /// </summary>
    public sealed class GLabHubReconnectPolicy
    {
        public static readonly TimeSpan DefaultInitialDelay = TimeSpan.FromSeconds(1);
        public static readonly TimeSpan DefaultMaxDelay = TimeSpan.FromSeconds(30);

        public TimeSpan InitialDelay { get; }
        public TimeSpan MaxDelay { get; }

        /// <summary>0..1. The delay is reduced by up to this ratio at random (spreads reconnect storms).</summary>
        public double JitterRatio { get; }

        readonly Func<double> _random;

        public GLabHubReconnectPolicy(TimeSpan? initialDelay = null, TimeSpan? maxDelay = null, double jitterRatio = 0.2, Func<double> random = null)
        {
            InitialDelay = initialDelay ?? DefaultInitialDelay;
            MaxDelay = maxDelay ?? DefaultMaxDelay;
            if (InitialDelay <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(initialDelay));
            if (MaxDelay < InitialDelay) throw new ArgumentOutOfRangeException(nameof(maxDelay));
            if (jitterRatio < 0 || jitterRatio > 1) throw new ArgumentOutOfRangeException(nameof(jitterRatio));
            JitterRatio = jitterRatio;

            if (random == null)
            {
                var rng = new Random();
                random = () =>
                {
                    lock (rng) return rng.NextDouble();
                };
            }
            _random = random;
        }

        /// <summary>Delay before reconnect attempt <paramref name="attempt"/> (1-based).</summary>
        public TimeSpan GetDelay(int attempt)
        {
            if (attempt < 1) attempt = 1;

            // Cap the exponent so the shift cannot overflow; 2^20 s already exceeds any sane cap.
            var exponent = Math.Min(attempt - 1, 20);
            var ms = InitialDelay.TotalMilliseconds * (1L << exponent);
            ms = Math.Min(ms, MaxDelay.TotalMilliseconds);

            if (JitterRatio > 0)
            {
                ms -= ms * JitterRatio * _random();
            }
            return TimeSpan.FromMilliseconds(ms);
        }
    }
}
