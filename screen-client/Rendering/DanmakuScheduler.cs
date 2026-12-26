namespace Cutestar.Screen.Rendering;

/// <summary>两种渲染器共用的等速弹幕调度。只有渲染线程读写在屏列表。</summary>
internal sealed class DanmakuScheduler<TColor>
{
    internal const int MaxPending = 512;
    internal const int MaxWaitMs = 30_000;
    internal const int Gap = 50;
    private const int Top = 8;
    private readonly Queue<Entry> _pending = new();
    private readonly List<Entry> _active = new();
    private bool _clearRequested;
    private double[] _tails = [];
    private (int Lanes, int Pitch, string Family, double Size, double Dpi) _layout;

    internal sealed class Entry(string text, TColor color, long queuedAt)
    {
        public string Text { get; } = text;
        public TColor Color { get; } = color;
        public long QueuedAt { get; } = queuedAt;
        public double X, Y, Width;
        public int Lane, Span;
    }

    public void Push(string text, TColor color)
    {
        lock (_pending)
        {
            if (_pending.Count >= MaxPending) _pending.Dequeue();
            _pending.Enqueue(new Entry(text, color, Environment.TickCount64));
        }
    }

    public void Clear()
    {
        lock (_pending)
        {
            _pending.Clear();
            _clearRequested = true;
        }
    }

    public IReadOnlyList<Entry> Advance(double width, double height, int laneHeight,
        string family, double size, double dpi, double distance, int maxConcurrent,
        Func<string, (double Width, double Height)> measure)
    {
        var pitch = Math.Max(1, laneHeight);
        var count = Math.Max(1, (int)((height - Top) / pitch));
        var layout = (count, pitch, family, size, dpi);
        var reflow = layout != _layout;
        if (_tails.Length != count) _tails = new double[count];
        Array.Fill(_tails, double.NegativeInfinity);

        lock (_pending)
        {
            if (_clearRequested)
            {
                _active.Clear();
                _clearRequested = false;
            }

            // 字体或轨道布局变化时重新测量，按入场顺序排布，必要时将后续弹幕向右移。
            foreach (var item in _active)
            {
                item.X -= distance;
                if (reflow)
                {
                    Measure(item);
                    Place(item, item.X, allowShift: true);
                }
                else if (item.X + item.Width >= -20)
                {
                    Reserve(item);
                }
            }
            _active.RemoveAll(item => item.X + item.Width < -20);
            _layout = layout;
            if (reflow && _pending.TryPeek(out var head)) head.Span = 0;

            var now = Environment.TickCount64;
            while (_pending.TryPeek(out var item))
            {
                if (now - item.QueuedAt >= MaxWaitMs)
                {
                    _pending.Dequeue();
                    continue;
                }
                if (_active.Count >= Math.Max(1, maxConcurrent)) break;
                if (item.Span == 0) Measure(item);
                if (!Place(item, width, allowShift: false)) break;
                _active.Add(_pending.Dequeue());
            }
        }
        return _active;

        void Measure(Entry item)
        {
            var bounds = measure(item.Text);
            item.Width = bounds.Width;
            item.Span = Math.Clamp((int)Math.Ceiling((bounds.Height + 2) / pitch), 1, count);
        }

        void Reserve(Entry item)
        {
            for (int i = item.Lane; i < item.Lane + item.Span; i++)
                _tails[i] = Math.Max(_tails[i], item.X + item.Width);
        }

        // 空轨的尾坐标为负无穷。其余候选区间以最靠右的文字末端为准。
        bool Place(Entry item, double x, bool allowShift)
        {
            var best = double.PositiveInfinity;
            int choices = 0;
            for (int lane = 0; lane <= count - item.Span; lane++)
            {
                var tail = double.NegativeInfinity;
                for (int i = lane; i < lane + item.Span; i++)
                    tail = Math.Max(tail, _tails[i]);
                if (tail > best) continue;
                if (tail < best) choices = 0;
                best = tail;
                if (Random.Shared.Next(++choices) == 0) item.Lane = lane;
            }
            if (!allowShift && best + Gap > x) return false;
            item.X = Math.Max(x, best + Gap);
            item.Y = Top + item.Lane * pitch;
            Reserve(item);
            return true;
        }
    }
}
