using System;
using MarqueeText;

internal static class MarqueeChecks
{
    private static void Expect(MarqueeEngine engine, float value, string detail)
    {
        if (!(Math.Abs(engine.Offset - value) < 0.0001f))
            throw new Exception(detail + ": expected " + value + ", got " + engine.Offset);
    }

    private static MarqueeEngine Create(MarqueeScrollMode mode, float speed, float delay, float pause)
    {
        var engine = new MarqueeEngine();
        engine.SetGeometry(100, 200);
        engine.Configure(mode, speed, 10, delay, pause);
        return engine;
    }

    internal static void Run()
    {
        var scroll = Create(MarqueeScrollMode.Continuous, 60, 0.5f, 0);
        if (scroll.Tick(0.5f)) throw new Exception("Scroll during delay");
        scroll.Tick(4);
        Expect(scroll, 30, "Continuous wrap after initial delay");
        scroll.Tick(float.NaN);
        scroll.Tick(float.PositiveInfinity);
        scroll.Tick(-1);
        Expect(scroll, 30, "Invalid delta");
        scroll.Restart();
        scroll.SetGeometry(200, 200);
        if (scroll.Tick(2)) throw new Exception("Scrolled without overflow");
        Expect(scroll, 0, "Restart");

        var reset = Create(MarqueeScrollMode.Restart, 100, 0, 0);
        reset.Tick(2);
        Expect(reset, 0, "No empty frame on exact restart");
        reset.Tick(200.5f);
        Expect(reset, 50, "More than 64 transitions");
        reset.Configure(MarqueeScrollMode.Restart, 50, 0, 0, 1);
        reset.Tick(3.5f);
        Expect(reset, 200, "Speed change preserves position");
        reset.Tick(0.75f);
        Expect(reset, 12.5f, "Exit end pause");

        var bounce = Create(MarqueeScrollMode.PingPong, 100, 0, 0.5f);
        bounce.Tick(1.25f);
        Expect(bounce, 100, "Far edge");
        bounce.Configure(MarqueeScrollMode.PingPong, 200, 0, 0, 0.5f);
        bounce.Tick(0.5f);
        Expect(bounce, 50, "Changing speed during pause");
        bounce.Tick(0.5f);
        Expect(bounce, 0, "Near edge");

        // Binary fractions make the time sum exact, even for very short trips.
        foreach (MarqueeScrollMode mode in Enum.GetValues(typeof(MarqueeScrollMode)))
        {
            foreach (float pause in new[] { 0f, 0.125f })
            {
                var large = Create(mode, 2048, 0.25f, pause);
                var small = Create(mode, 2048, 0.25f, pause);
                foreach (int steps in new[] { 32771, 63, 991, 2 })
                {
                    large.Tick(steps / 1024f);
                    for (int i = 0; i < steps; i++) small.Tick(1f / 1024);
                    Expect(large, small.Offset, mode + " frame partition");
                }
            }
        }
        Console.WriteLine("Passed: all marquee modes, delays, speed changes and large vs. subdivided frames.");
    }
}
