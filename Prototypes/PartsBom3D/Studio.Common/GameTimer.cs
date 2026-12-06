using System.Windows.Threading;

namespace Studio.Common
{
    public static class GameTimer
    {
        private static readonly DispatcherTimer _timer;
        private static readonly System.Diagnostics.Stopwatch _clock = new();
        private static TimeSpan _previousTime;
        public static double DeltaSeconds { get; private set; }

        public static event EventHandler? Tick;

        static GameTimer()
        {
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(16)
            };

            _timer.Tick += OnTick;
        }

        private static void OnTick(object? sender, EventArgs e)
        {
            TimeSpan currentTime = _clock.Elapsed;
            DeltaSeconds = Math.Clamp((currentTime - _previousTime).TotalSeconds, 0, 0.1);
            _previousTime = currentTime;
            GameInput.Update();

            Tick?.Invoke(null, EventArgs.Empty);
        }

        public static void Start()
        {
            if (_timer.IsEnabled)
            {
                return;
            }
            _clock.Restart();
            _previousTime = TimeSpan.Zero;
            _timer.Start();
        }

        public static void Stop()
        {
            _timer.Stop();
            _clock.Stop();
        }
    }
}
