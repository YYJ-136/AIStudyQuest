namespace AIStudyQuest.Helpers;

internal static class Artwork
{
    // 各景深共用 490 × 170 的绘图坐标，宽屏时向右对齐。
    public static void Landscape(Graphics g, int w, int h)
    {
        var state = g.Save();
        g.TranslateTransform(S(w - 490), 0);
        g.ScaleTransform(Zoom, S(h) / 170f);
        void Shape(string color, params PointF[] vertices)
        {
            using var b = new SolidBrush(Hex(color));
            g.FillPolygon(b, vertices);
        }
        void Pine(float x, float y, float size, string color)
        {
            Shape(color, new(x, y - size), new(x - size * .2f, y - size * .52f), new(x - size * .1f, y - size * .53f),
                new(x - size * .28f, y - size * .18f), new(x - 1, y - size * .21f), new(x - 1, y), new(x + 1, y),
                new(x + 1, y - size * .21f), new(x + size * .28f, y - size * .18f), new(x + size * .1f, y - size * .53f), new(x + size * .2f, y - size * .52f));
        }
        using (var sun = new SolidBrush(Hex("F7BD85"))) g.FillEllipse(sun, 208, 26, 76, 76);
        using (var cloud = new Pen(Hex("FFFCF7"), 5) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(cloud, 164, 55, 226, 55); g.DrawLine(cloud, 185, 49, 210, 49);
            g.DrawLine(cloud, 388, 34, 446, 34); g.DrawLine(cloud, 405, 28, 426, 28);
        }
        Shape("F2D2B2", new(44, 170), new(133, 98), new(161, 105), new(212, 73), new(250, 91), new(282, 73), new(320, 102), new(395, 82), new(490, 56), new(490, 170));
        Shape("BACAC2", new(36, 170), new(155, 114), new(201, 119), new(276, 88), new(334, 48), new(369, 76), new(401, 82), new(435, 66), new(490, 92), new(490, 170));
        Shape("8EADA2", new(334, 48), new(305, 100), new(246, 132), new(357, 135), new(401, 82), new(369, 76));
        Shape("FFFAF0", new(300, 71), new(334, 48), new(362, 71), new(337, 64), new(327, 73), new(324, 64));
        using (var pole = new Pen(Navy, 2)) g.DrawLine(pole, 334, 48, 334, 13);
        Shape("C65A30", new(335, 13), new(364, 20), new(335, 28));
        Shape("74998E", new(0, 170), new(71, 148), new(115, 144), new(200, 113), new(294, 130), new(376, 97), new(461, 80), new(493, 87), new(493, 172));
        for (int i = 0; i < 14; i++) Pine(375 + i * 10, 110 - i, 17 + i % 4 * 7, "74998E");
        Shape("417469", new(95, 170), new(209, 138), new(300, 133), new(421, 105), new(496, 123), new(496, 172));
        using (var path = new GraphicsPath())
        {
            path.AddBezier(195, 172, 202, 140, 368, 151, 318, 130);
            path.AddBezier(318, 130, 292, 119, 307, 110, 350, 104);
            path.AddBezier(350, 104, 318, 117, 293, 119, 347, 131);
            path.AddBezier(347, 131, 406, 147, 259, 157, 257, 172);
            using var trail = new SolidBrush(Hex("FFD3A1")); g.FillPath(trail, path);
        }
        for (int i = 0; i < 5; i++) Pine(127 + i * 15, 163 - i * 3, 26 + i % 3 * 14, "417469");
        Shape("28534E", new(335, 172), new(420, 132), new(493, 136), new(493, 172));
        Pine(420, 148, 64, "28534E"); Pine(446, 160, 93, "28534E"); Pine(471, 156, 58, "28534E");
        using var bird = new Pen(Hex("705748"), 1.5f);
        foreach (var (x, y) in new[] { (155, 36), (174, 28), (277, 42) })
            g.DrawLines(bird, [new Point(x - 6, y - 3), new Point(x, y), new Point(x + 6, y - 4)]);
        g.Restore(state);
    }
    public static void Chart(Graphics g, int w, int h, List<DailyStat> days, int top = 62)
    {
        int max = Math.Max(4, (int)Math.Ceiling(days.Max(x => x.Count) / 4d) * 4);
        int left = 52, right = w - 33, bottom = h - 39;
        using var grid = new Pen(Line) { DashStyle = DashStyle.Dash };
        for (int i = 0; i <= 4; i++)
        {
            int y = bottom - (bottom - top) * i / 4;
            g.DrawLine(grid, S(left), S(y), S(right), S(y));
            Write(g, (max * i / 4).ToString(), Face(12), Muted, S(7), S(y - 10), S(32), S(20), false, true);
        }
        var points = days.Select((d, i) => new Point(S(left + (right - left) * i / (float)(days.Count - 1)),
            S(bottom - (bottom - top) * d.Count / (float)max))).ToArray();
        using var area = new LinearGradientBrush(new Point(0, S(top)), new Point(0, S(bottom + 1)), Color.FromArgb(65, Green), Color.FromArgb(4, Green));
        g.FillPolygon(area, [.. points, new Point(S(right), S(bottom)), new Point(S(left), S(bottom))]);
        using var curve = new Pen(Green, S(3)) { LineJoin = LineJoin.Round };
        g.DrawLines(curve, points);
        using var edge = new Pen(Green, S(2)); using var last = new SolidBrush(Green);
        for (int i = 0; i < points.Length; i++)
        {
            var p = points[i];
            if (points.Length == 7 || (i % 2 == 0 && i < points.Length - 2) || i == points.Length - 1)
                Write(g, i == points.Length - 1 ? "今天" : days[i].Day.ToString("MM/dd", CultureInfo.InvariantCulture),
                    Face(12), Muted, p.X - S(26), S(bottom + 8), S(52), S(25), true);
            g.FillEllipse(i == points.Length - 1 ? last : Brushes.White, p.X - S(4), p.Y - S(4), S(8), S(8));
            g.DrawEllipse(edge, p.X - S(4), p.Y - S(4), S(8), S(8));
            if (days[i].Count > 0) Write(g, days[i].Count.ToString(), Face(12, true), Green, p.X - S(25), p.Y - S(25), S(50), S(18), true);
        }
    }
}
