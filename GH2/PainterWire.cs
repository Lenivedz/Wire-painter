using System;
using System.Collections.Generic;
using Eto.Drawing;
using Grasshopper2.Components;
using Grasshopper2.Data;
using Grasshopper2.Doc;
using Grasshopper2.Parameters;
using Grasshopper2.UI.Canvas;

namespace WireTypePainter
{
    public sealed class PainterWire : WireShape
    {
        public PainterWire(PointF source, PointF target) : base(source, target) { }

        public override RectangleF Bounds
        {
            get
            {
                float minX, minY, maxX, maxY;
                Extents(out minX, out minY, out maxX, out maxY);
                return new RectangleF(minX, minY, Math.Max(1f, maxX - minX), Math.Max(1f, maxY - minY));
            }
        }

        public override void Draw(Graphics graphics, Pen edge)
        {
            var cfg = Gh2Settings.Current;
            bool selected;
            string category = WireLookup.Category(Source, Target, out selected);
#pragma warning disable CS0618
            Color ink = edge.Color;
#pragma warning restore CS0618
            if (!selected && category != null)
            {
                int argb = cfg.ColorFor(category);
                int a = (int)Math.Round(((argb >> 24) & 255) * cfg.Opacity);
                if (a < 8) a = 8;
                if (a > 255) a = 255;
                ink = Color.FromArgb(a, (argb >> 16) & 255, (argb >> 8) & 255, argb & 255);
            }

            float width = edge.Thickness * (float)cfg.Width;
            if (width < 0.2f) width = 0.2f;
            using (var pen = new Pen(ink, width))
            {
                pen.DashStyle = edge.DashStyle;
                foreach (WireSeg seg in Segments())
                    Stroke(graphics, pen, seg);
            }

            if (!cfg.ShowTags || string.IsNullOrEmpty(category)) return;
            var mid = Midpoint();
            using (var font = new Font(FontFamilies.Sans, (float)cfg.TagSize))
            using (var brush = new SolidBrush(ink))
                graphics.DrawText(font, brush, mid.X, mid.Y, category);
        }

        public override float DistanceTo(PointF point)
        {
            float best = float.MaxValue;
            var prev = Source;
            bool any = false;
            foreach (PointF p in Samples())
            {
                if (any) best = Math.Min(best, SegmentDistance(prev, p, point));
                prev = p;
                any = true;
            }
            return any ? best : Distance(Source, point);
        }

        public override bool Intersects(RectangleF box)
        {
            return Bounds.Intersects(box);
        }

        public override PointF Project(PointF point)
        {
            PointF best = Source;
            float bestD = float.MaxValue;
            var prev = Source;
            bool any = false;
            foreach (PointF p in Samples())
            {
                if (any)
                {
                    PointF on = Closest(prev, p, point);
                    float d = Distance(on, point);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = on;
                    }
                }
                prev = p;
                any = true;
            }
            return best;
        }

        private List<WireSeg> Segments()
        {
            var built = WireGeometry.Build(Source.X, Source.Y, Target.X, Target.Y, Gh2Settings.Current.Shape);
            built.Reverse();
            for (int i = 0; i < built.Count; i++)
                built[i] = Reverse(built[i]);
            return built;
        }

        private static WireSeg Reverse(WireSeg seg)
        {
            if (seg.Kind == WireSegKind.Line)
                return WireSeg.Line(seg.C, seg.D, seg.A, seg.B);
            if (seg.Kind == WireSegKind.Bezier)
                return WireSeg.Bezier(seg.G, seg.H, seg.E, seg.F, seg.C, seg.D, seg.A, seg.B);
            return WireSeg.Arc(seg.A, seg.B, seg.C, seg.D, seg.E + seg.F, -seg.F);
        }

        private void Stroke(Graphics g, Pen pen, WireSeg seg)
        {
            if (seg.Kind == WireSegKind.Line)
                g.DrawLine(pen, seg.A, seg.B, seg.C, seg.D);
            else if (seg.Kind == WireSegKind.Bezier)
            {
                using (var path = new GraphicsPath())
                {
                    path.AddBezier(
                        new PointF(seg.A, seg.B),
                        new PointF(seg.C, seg.D),
                        new PointF(seg.E, seg.F),
                        new PointF(seg.G, seg.H));
                    g.DrawPath(pen, path);
                }
            }
            else if (seg.C > 0f && seg.D > 0f)
                g.DrawArc(pen, seg.A, seg.B, seg.C, seg.D, seg.E, seg.F);
        }

        private IEnumerable<PointF> Samples()
        {
            foreach (WireSeg seg in Segments())
            {
                if (seg.Kind == WireSegKind.Line)
                {
                    yield return new PointF(seg.A, seg.B);
                    yield return new PointF(seg.C, seg.D);
                }
                else if (seg.Kind == WireSegKind.Bezier)
                {
                    for (int i = 0; i <= 12; i++)
                    {
                        float t = i / 12f;
                        yield return BezierAt(seg, t);
                    }
                }
                else
                {
                    yield return new PointF(seg.A, seg.B);
                    yield return new PointF(seg.A + seg.C, seg.B + seg.D);
                }
            }
        }

        private static PointF BezierAt(WireSeg s, float t)
        {
            float u = 1f - t;
            float x = u * u * u * s.A + 3f * u * u * t * s.C + 3f * u * t * t * s.E + t * t * t * s.G;
            float y = u * u * u * s.B + 3f * u * u * t * s.D + 3f * u * t * t * s.F + t * t * t * s.H;
            return new PointF(x, y);
        }

        private void Extents(out float minX, out float minY, out float maxX, out float maxY)
        {
            minX = maxX = Source.X;
            minY = maxY = Source.Y;
            foreach (PointF p in Samples())
            {
                if (p.X < minX) minX = p.X;
                if (p.Y < minY) minY = p.Y;
                if (p.X > maxX) maxX = p.X;
                if (p.Y > maxY) maxY = p.Y;
            }
        }

        private PointF Midpoint()
        {
            var pts = new List<PointF>(Samples());
            if (pts.Count == 0) return Source;
            return pts[pts.Count / 2];
        }

        private static float Distance(PointF a, PointF b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static float SegmentDistance(PointF a, PointF b, PointF p)
        {
            return Distance(Closest(a, b, p), p);
        }

        private static PointF Closest(PointF a, PointF b, PointF p)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float len2 = dx * dx + dy * dy;
            if (len2 < 0.0001f) return a;
            float t = ((p.X - a.X) * dx + (p.Y - a.Y) * dy) / len2;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return new PointF(a.X + dx * t, a.Y + dy * t);
        }
    }

    internal static class WireLookup
    {
        public static string Category(PointF source, PointF target, out bool selected)
        {
            selected = false;
            try
            {
                var canvas = Canvas.CurrentlyDrawingCanvas;
                if (canvas == null || canvas.Document == null) return null;
                var objects = canvas.Document.Objects;
                foreach (var obj in objects.ActiveObjects)
                {
                    var comp = obj as Component;
                    if (comp == null) continue;
                    for (int i = 0; i < comp.Parameters.InputCount; i++)
                    {
                        var input = comp.Parameters.Input(i) as AbstractParameter;
                        if (input == null || input.Attributes == null) continue;
                        var inlet = ((IParameterAttributes)input.Attributes).Inlet;
                        if (Dist(inlet, target) > 3f) continue;
                        var links = input.Inputs;
                        if (links == null) continue;
                        for (int c = 0; c < links.Count; c++)
                        {
                            var from = objects.FindParameter(links[c]) as AbstractParameter;
                            if (from == null || from.Attributes == null) continue;
                            var outlet = ((IParameterAttributes)from.Attributes).Outlet;
                            if (Dist(outlet, source) > 3f) continue;
                            selected = from.Selected || input.Selected || (from.ParentObject != null && from.ParentObject.Selected) || (input.ParentObject != null && input.ParentObject.Selected);
                            return Kind(from);
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static string Kind(AbstractParameter source)
        {
            try
            {
                ITree tree = null;
                var state = ((IDocumentObject)source).State;
                if (state != null && state.Data != null && !state.Data.IsEmpty)
                    tree = state.Data.Tree();
                if (tree == null || tree.ItemCount <= 0)
                    tree = source.PersistentDataWeak;
                if (tree == null || tree.ItemCount <= 0) return null;
                foreach (object item in tree.NonNullItems)
                {
                    if (item == null) continue;
                    return Map(item.GetType().Name);
                }
                if (tree.Type != null) return Map(tree.Type.Name);
            }
            catch { }
            return null;
        }

        private static string Map(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Other";
            string n = name.ToLowerInvariant();
            if (n.Contains("meshing")) return "Other";
            if (n.Contains("complex")) return "Complex";
            if (n.Contains("culture")) return "Culture";
            if (n.Contains("guid")) return "Guid";
            if (n.Contains("lonlat") || n.Contains("geographic")) return "LonLat";
            if (n.Contains("detail")) return "Detail";
            if (n.Contains("light")) return "Light";
            if (n.Contains("time") || n.Contains("date")) return "Time";
            if (n.Contains("instancereference") || n.Contains("block")) return n.Contains("definition") ? "ModelBlockDefinition" : "ModelBlockInstance";
            if (n.Contains("layer")) return "ModelLayer";
            if (n.Contains("attribute")) return "ModelAttribute";
            if (n.Contains("dimension") || n.Contains("hatch") || n.Contains("leader") || n.Contains("annotation") || n.Contains("textdot") || n.Contains("textentity"))
                return "Annotation";
            if (n.Contains("interval2") || n.Contains("domain2")) return "Domain2D";
            if (n.Contains("interval") || n.Contains("domain")) return "Interval";
            if (n.Contains("structurepath") || n.Contains("datapath") || (n.Contains("path") && !n.Contains("file"))) return "DataPath";
            if (n.Contains("matrix")) return "Matrix";
            if (n.Contains("transform")) return "Transform";
            if (n.Contains("int")) return "Integer";
            if (n.Contains("double") || n.Contains("single") || n.Contains("float") || n == "number") return "Number";
            if (n.Contains("bool")) return "Boolean";
            if (n.Contains("string") || n == "text") return "Text";
            if (n.Contains("colour") || n.Contains("color")) return "Colour";
            if (n.Contains("plane")) return "Plane";
            if (n.Contains("field")) return "Field";
            if (n.Contains("vector")) return "Vector";
            if (n.Contains("pointcloud")) return "PointCloud";
            if (n.Contains("point")) return "Point";
            if (n.Contains("meshface")) return "MeshFace";
            if (n.Contains("subd")) return "SubD";
            if (n.Contains("extrusion")) return "Extrusion";
            if (n.Contains("box")) return "Box";
            if (n.Contains("brep")) return "Brep";
            if (n.Contains("surface")) return "Surface";
            if (n.Contains("rectangle")) return "Rectangle";
            if (n.Contains("circle")) return "Circle";
            if (n.Contains("arc")) return "Arc";
            if (n.Contains("polyline") || n.Contains("curve")) return "Curve";
            if (n.Contains("line")) return "Line";
            if (n.Contains("mesh")) return "Mesh";
            if (n.Contains("geometry")) return "Geometry";
            return "Other";
        }

        private static float Dist(PointF a, PointF b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
