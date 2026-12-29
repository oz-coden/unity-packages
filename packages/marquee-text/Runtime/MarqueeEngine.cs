using System;

namespace MarqueeText
{
    /// <summary>
    /// Allocation-free marquee state machine with no Unity or TextMeshPro dependencies.
    /// </summary>
    internal sealed class MarqueeEngine
    {
        private const float OverflowEpsilon = 0.01f;
        private double _startElapsed;
        private double _offset;
        private double _pauseElapsed;
        private bool _returning;

        internal MarqueeScrollMode Mode { get; private set; } = MarqueeScrollMode.Continuous;
        internal float Speed { get; private set; } = 60f;
        internal float Gap { get; private set; } = 50f;
        internal float StartDelay { get; private set; } = 1f;
        internal float EndPause { get; private set; } = 1f;
        internal float ViewportWidth { get; private set; }
        internal float ContentWidth { get; private set; }
        internal float Offset => (float)_offset;

        internal bool IsOverflowing => ContentWidth > ViewportWidth + OverflowEpsilon;
        internal float Period => ContentWidth + Gap;

        internal void Configure(
            MarqueeScrollMode mode,
            float speed,
            float gap,
            float startDelay,
            float endPause)
        {
            if (Mode != mode) Restart();
            Mode = mode;
            Speed = Max(0.01f, speed);
            Gap = Max(0f, gap);
            StartDelay = Max(0f, startDelay);
            EndPause = Max(0f, endPause);
        }

        internal void SetGeometry(float viewportWidth, float contentWidth)
        {
            ViewportWidth = Max(0f, viewportWidth);
            ContentWidth = Max(0f, contentWidth);
        }

        internal void Restart()
        {
            _startElapsed = 0;
            _offset = 0;
            _pauseElapsed = 0;
            _returning = false;
        }

        /// <summary>Returns true only if the rendered position changed.</summary>
        internal bool Tick(float deltaTime)
        {
            if (!(deltaTime > 0f) || float.IsInfinity(deltaTime) || !IsOverflowing)
            {
                return false;
            }

            double remaining = deltaTime;
            double delay = Math.Max(0, StartDelay - _startElapsed);
            _startElapsed += Math.Min(delay, remaining);
            if (remaining <= delay) return false;
            remaining -= delay;

            float previous = Offset;
            if (Mode == MarqueeScrollMode.Continuous)
            {
                _offset = (_offset + Speed * remaining) % Period;
            }
            else
            {
                AdvanceLeg(remaining);
            }

            return Offset != previous;
        }

        private void AdvanceLeg(double remaining)
        {
            bool pingPong = Mode == MarqueeScrollMode.PingPong;
            double limit = pingPong ? ContentWidth - ViewportWidth : ContentWidth;
            double travel = limit / Speed;
            double leg = travel + EndPause;
            // Reconstruct time from the current distance so changing Speed preserves
            // both position and time already spent waiting at an edge.
            double progress = (_returning ? limit - _offset : _offset) / Speed + _pauseElapsed;
            double cycle = pingPong ? leg * 2 : leg;
            double time = (progress + (remaining % cycle)) % cycle;
            if (pingPong && time >= leg)
            {
                _returning = !_returning;
                time -= leg;
            }

            _pauseElapsed = Math.Max(0, time - travel);
            double distance = time >= travel ? limit : time * Speed;
            _offset = _returning ? limit - distance : distance;
        }

        private static float Max(float a, float b) =>
            float.IsNaN(b) || float.IsInfinity(b) || b < a ? a : b;
    }
}
