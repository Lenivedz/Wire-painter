using System.Drawing;
using System.Drawing.Drawing2D;

namespace WireTypePainter
{
    /// <summary>
    /// GDI-путь из общей геометрии WireGeometry.
    /// Штатные item/list/tree, faint и hidden задаются пером Grasshopper, не этой геометрией.
    /// </summary>
    internal static class WirePaths
    {
        public static readonly string[] Names =
        {
            "Bezier", "Line", "Electric"
        };

        public static GraphicsPath GetPath(PointF source, PointF target, ShapeNumbers shape)
        {
            // Как Prefix ConnectionPath при direction = right: путь от выхода, затем Reverse.
            var path = new GraphicsPath();
            foreach (WireSeg seg in WireGeometry.Build(source.X, source.Y, target.X, target.Y, shape))
                Append(path, seg);
            path.Reverse();
            return path;
        }

        private static void Append(GraphicsPath path, WireSeg seg)
        {
            if (seg.Kind == WireSegKind.Line)
                path.AddLine(seg.A, seg.B, seg.C, seg.D);
            else if (seg.Kind == WireSegKind.Bezier)
                path.AddBezier(seg.A, seg.B, seg.C, seg.D, seg.E, seg.F, seg.G, seg.H);
            else if (seg.C > 0f && seg.D > 0f)
                path.AddArc(seg.A, seg.B, seg.C, seg.D, seg.E, seg.F);
        }
    }
}
