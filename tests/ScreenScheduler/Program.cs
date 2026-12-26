using Cutestar.Screen.Rendering;

var scheduler = new DanmakuScheduler<int>();
const int gap = DanmakuScheduler<int>.Gap;
void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

IReadOnlyList<DanmakuScheduler<int>.Entry> Frame(int distance = 0, int lanes = 2, int size = 20, int limit = 40)
    => scheduler.Advance(800, lanes * 48 + 8, 48, "test", size, 1, distance, limit,
        text => (text.Length * size, text.Split('\n').Length * (size + 6)));

for (int i = 0; i < 4; i++) scheduler.Push("12345", i);
var first = Frame();
Check(first.Count == 2 && first[0].Y != first[1].Y, "突发消息应优先占空轨");
Check(Frame(100 + gap - 1).Count == 2, "间距不足时应等待");
Check(Frame(1).Count == 4, "达到间距应立即复用轨道");
scheduler.Clear();
scheduler.Push("a\nb", 1);
scheduler.Push("c", 2);
Check(Frame().Count == 1, "两行文字应占两条轨道");
Check(Frame(200, limit: 1).Count == 1, "应遵守同屏上限");
Check(Frame().Count == 2, "上限解除后应继续入场");
scheduler.Push("queued", 3);
scheduler.Clear();
Check(Frame().Count == 0, "清屏应同时清除排队消息和活动消息");

for (int i = 0; i < DanmakuScheduler<int>.MaxPending + 1; i++) scheduler.Push("test", i);
Check(Frame()[0].Color == 1, "队列满时应淘汰最旧消息");
scheduler.Clear();

var random = new Random(42);
for (int i = 0; i < 2000; i++)
{
    if (i % 3 == 0) scheduler.Push(new string('x', random.Next(1, 20)) + (i % 9 == 0 ? "\ny" : ""), i);
    var entries = Frame(random.Next(2, 24), i % 400 < 200 ? 10 : 6, i % 300 < 150 ? 20 : 44);
    for (int a = 0; a < entries.Count; a++)
    for (int b = a + 1; b < entries.Count; b++)
    {
        var left = entries[a];
        var right = entries[b];
        if (left.Lane + left.Span <= right.Lane || right.Lane + right.Span <= left.Lane) continue;
        Check(left.X + left.Width + gap <= right.X, $"第 {i} 帧间距不足");
    }
}
Console.WriteLine("Scheduler checks passed (2000 frames).");
