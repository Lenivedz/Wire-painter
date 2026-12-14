using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using Grasshopper;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Data;
using Rhino;

namespace WireTypePainter
{
    /// <summary>
    /// Прячет штатную отрисовку и рисует провода Grasshopper
    /// (форма WiresRenderer, item/list/tree, faint, hidden, selection).
    /// </summary>
    internal static class WireCanvasPainter
    {
        private static readonly HashSet<GH_Canvas> Hooked = new HashSet<GH_Canvas>();
        private static readonly object Gate = new object();
        private static bool _waitingIdle;
        private static bool _hidingNative;

        public static void Start()
        {
            Hook(Instances.ActiveCanvas);
            if (Instances.ActiveCanvas == null) WaitForCanvas();
        }

        private static void WaitForCanvas()
        {
            if (_waitingIdle) return;
            _waitingIdle = true;
            try { RhinoApp.Idle += OnIdle; } catch { }
        }

        private static void OnIdle(object sender, EventArgs e)
        {
            GH_Canvas canvas = Instances.ActiveCanvas;
            if (canvas == null) return;
            try { RhinoApp.Idle -= OnIdle; } catch { }
            _waitingIdle = false;
            Hook(canvas);
        }

        public static void OnCanvasCreated(GH_Canvas canvas) { Hook(canvas); }

        public static void OnCanvasDestroyed(GH_Canvas canvas)
        {
            if (canvas == null) return;
            lock (Gate)
            {
                if (!Hooked.Remove(canvas)) return;
            }
            try { canvas.CanvasPrePaintWires -= OnPrePaintWires; } catch { }
            try { canvas.CanvasPostPaintWires -= OnPostPaintWires; } catch { }
            try { canvas.CanvasPostPaintObjects -= OnPostPaintObjects; } catch { }
            try { canvas.CanvasPaintEnd -= OnPaintEnd; } catch { }
        }

        public static void Hook(GH_Canvas canvas)
        {
            if (canvas == null) return;
            lock (Gate)
            {
                if (!Hooked.Add(canvas)) return;
            }
            try { canvas.CanvasPrePaintWires += OnPrePaintWires; } catch { }
            try { canvas.CanvasPostPaintWires += OnPostPaintWires; } catch { }
            // Раньше GH_WireInteraction: он подписывается в момент протяжки и рисует резинку здесь.
            try { canvas.CanvasPostPaintObjects += OnPostPaintObjects; } catch { }
            try { canvas.CanvasPaintEnd += OnPaintEnd; } catch { }
        }

        private static void OnPrePaintWires(GH_Canvas canvas)
        {
            if (!PainterActive(canvas))
            {
                WireSkinOverride.ShowNative(canvas);
                _hidingNative = false;
                return;
            }
            // Штатный проход проводов всегда под пустым clip.
            // Резинка новой связи рисуется позже, в PostPaintObjects, уже после RestoreClip.
            // Иначе Faint (альфа 80 поверх обнулённого wire_default) снова показывает старую кривую.
            WireSkinOverride.BeginHideNative(canvas);
            _hidingNative = true;
        }

        private static bool PainterActive(GH_Canvas canvas)
        {
            if (!WirePainterConfig.Current.Enabled) return false;
            if (canvas == null || canvas.Document == null) return true;
            bool saw = false;
            foreach (var obj in canvas.Document.Objects)
            {
                var node = obj as WireTypePainterComponent;
                if (node == null) continue;
                saw = true;
                if (!node.Locked) return true;
            }
            return !saw;
        }

        private static void OnPostPaintWires(GH_Canvas canvas)
        {
            try
            {
                if (_hidingNative) WireSkinOverride.RestoreClip(canvas);
                if (!PainterActive(canvas)) return;
                PaintWires(canvas);
            }
            catch { }
            // Цвета темы не возвращаем здесь: иначе Grasshopper в overlay
            // снова рисует штатные selected-провода поверх всех нод.
        }

        private static bool IsWiring(GH_Canvas canvas)
        {
            try
            {
                if (canvas == null || !canvas.IsActiveInteraction) return false;
                var inter = canvas.ActiveInteraction;
                if (inter == null) return false;
                string name = inter.GetType().Name;
                return name != null && name.IndexOf("Wire", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch { return false; }
        }

        private static void OnPostPaintObjects(GH_Canvas canvas)
        {
            try
            {
                if (!PainterActive(canvas) || !IsWiring(canvas)) return;
                // Пока цвета нулевые, протяжка становится чёрной, а привязка к входу — прозрачной.
                WireSkinOverride.RevealRubberColors();
            }
            catch { }
        }

        private static void OnPaintEnd(GH_Canvas canvas)
        {
            if (!_hidingNative) return;
            WireSkinOverride.RestoreClip(canvas);
            WireSkinOverride.EndHideNative();
            _hidingNative = false;
        }

        private static void PaintWires(GH_Canvas canvas)
        {
            if (canvas == null) return;
            var cfg = WirePainterConfig.Current;
            GH_Document doc = canvas.Document;
            if (doc == null) return;
            Graphics g = null;
            try { g = canvas.Graphics; } catch { }
            if (g == null) return;

            RectangleF view = RectangleF.Empty;
            try { view = canvas.Viewport.VisibleRegion; } catch { }

            GraphicsState state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float zoom = ZoomOf(g);
                bool drawTags = cfg.ShowTags && zoom >= (float)cfg.TagFadeZoom;
                var tags = drawTags ? new List<TagMark>() : null;

                foreach (var obj in doc.Objects)
                {
                    if (obj == null) continue;
                    var inputs = Inputs(obj);
                    if (inputs == null) continue;
                    foreach (IGH_Param target in inputs)
                    {
                        if (target == null || target.Attributes == null) continue;
                        var sources = target.Sources;
                        if (sources == null || sources.Count == 0) continue;
                        foreach (IGH_Param source in sources)
                        {
                            if (source == null || source.Attributes == null) continue;
                            try { DrawWire(g, source, target, cfg, tags, view, zoom); }
                            catch { }
                        }
                    }
                }

                if (tags == null) return;
                for (int i = 0; i < tags.Count; i++)
                    DrawTag(g, tags[i], cfg, zoom);
            }
            finally
            {
                try { g.Restore(state); } catch { }
            }
        }

        private static void DrawWire(Graphics g, IGH_Param source, IGH_Param target, WirePainterConfig cfg,
                                      List<TagMark> tags, RectangleF view, float zoom)
        {
            bool selA = Selected(source.Attributes);
            bool selB = Selected(target.Attributes);
            bool selected = selA || selB;

            int display = WireDisplay(target);
            if (display == 2 && !selected) return;

            PointF a = Grip(source.Attributes, true);
            PointF b = Grip(target.Attributes, false);

            if (view.Width > 1f && view.Height > 1f)
            {
                float pad = 80f;
                var box = RectangleF.FromLTRB(
                    Math.Min(a.X, b.X) - pad, Math.Min(a.Y, b.Y) - pad,
                    Math.Max(a.X, b.X) + pad, Math.Max(a.Y, b.Y) + pad);
                if (!box.IntersectsWith(view)) return;
            }

            IGH_Structure data = null;
            try { data = source.VolatileData; } catch { }
            GH_WireType kind = GH_WireType.@null;
            try { kind = GH_Painter.DetermineWireType(data); } catch { }
            if (display == 1 && !selected) kind = GH_WireType.faint;

            WireInfo srcInfo = WireTypes.Inspect(source);
            WireInfo tgtInfo = WireTypes.Inspect(target);
            // Начало провода = выход источника, конец = вход приёмника.
            Color colorStart = ApplyOpacity(cfg.ColorFor(srcInfo.Primary), cfg.Opacity);
            Color colorEnd = cfg.BlendEnds
                ? ApplyOpacity(cfg.ColorFor(tgtInfo.Primary), cfg.Opacity)
                : colorStart;

            using (GraphicsPath path = WirePaths.GetPath(a, b, cfg.Shape()))
            {
                if (path == null || path.PointCount < 2) return;
                Brush grad = null;
                using (Pen pen = MakePen(g, a, b, selA, selB, kind, colorStart, colorEnd, (float)cfg.Width, ref grad))
                    g.DrawPath(pen, path);
                if (grad != null) grad.Dispose();

                if (tags == null) return;

                float length;
                PointF unusedPoint;
                PointF unusedTangent;
                if (!SamplePath(path, 0.5f, out unusedPoint, out unusedTangent, out length))
                    return;
                if (cfg.TagMinLength > 0.5 && length < cfg.TagMinLength)
                    return;

                string srcText = WireTypes.TagText(srcInfo);
                string tgtText = WireTypes.TagText(tgtInfo);
                bool blend = colorStart.ToArgb() != colorEnd.ToArgb();
                if (!blend)
                {
                    QueueTag(path, tags, (float)cfg.TagAlong, zoom, srcText,
                        kind == GH_WireType.@null
                            ? Opaque(WireSkinOverride.Empty, Color.FromArgb(180, 90, 90))
                            : colorStart, Color.Empty);
                }
                else
                {
                    string caption = srcText == tgtText ? srcText : srcText + "/" + tgtText;
                    QueueTag(path, tags, 0.5f, zoom, caption, colorStart, colorEnd);
                }
            }
        }

        private static void QueueTag(GraphicsPath path, List<TagMark> tags, float along, float zoom, string text, Color color, Color color2)
        {
            PointF anchor;
            PointF tangent;
            float length;
            if (!SamplePath(path, along, out anchor, out tangent, out length)) return;
            float nx = -tangent.Y;
            float ny = tangent.X;
            float nlen = (float)Math.Sqrt(nx * nx + ny * ny);
            if (nlen > 0.001f)
            {
                float lift = 10f / (zoom < 0.02f ? 0.02f : zoom);
                anchor = new PointF(anchor.X + nx / nlen * lift, anchor.Y + ny / nlen * lift);
            }
            var mark = new TagMark();
            mark.Anchor = anchor;
            mark.Text = text;
            mark.Color = color;
            mark.Color2 = color2;
            tags.Add(mark);
        }

        private static Pen MakePen(Graphics g, PointF sourceGrip, PointF targetGrip,
            bool selA, bool selB, GH_WireType kind, Color colorStart, Color colorEnd, float widthScale, ref Brush gradient)
        {
            if (widthScale < 0.2f) widthScale = 0.2f;
            bool selected = selA || selB;
            Color ink;
            float width;
            Brush brush = null;
            if (kind == GH_WireType.faint && !selected)
            {
                ink = Color.FromArgb(50, colorStart.R, colorStart.G, colorStart.B);
                width = 1.5f * widthScale;
            }
            else if (selected)
            {
                // Направление провода: Start у выхода источника, End у входа приёмника.
                var ends = WirePainterConfig.Current;
                Color selStart = ends.UseEndColors
                    ? Opaque(ends.WireStartColor, Color.FromArgb(125, 190, 70))
                    : Opaque(WireSkinOverride.SelectedA, Color.FromArgb(125, 190, 70));
                Color selEnd = ends.UseEndColors
                    ? Opaque(ends.WireEndColor, Color.FromArgb(70, 145, 210))
                    : Opaque(WireSkinOverride.SelectedB, Color.FromArgb(70, 145, 210));
                ink = selStart;
                width = 3f * widthScale;
                brush = TryGradient(sourceGrip, targetGrip, selStart, selEnd);
            }
            else if (kind == GH_WireType.@null)
            {
                ink = Opaque(WireSkinOverride.Empty, Color.FromArgb(180, 90, 90));
                width = 3f * widthScale;
            }
            else
            {
                ink = colorStart;
                width = 3f * widthScale;
                if (colorStart.ToArgb() != colorEnd.ToArgb())
                    brush = TryGradient(sourceGrip, targetGrip, colorStart, colorEnd);
            }

            if (brush != null) gradient = brush;
            Pen pen = brush != null ? new Pen(brush, width) : new Pen(ink, width);
            pen.LineJoin = LineJoin.Round;
            if (kind == GH_WireType.faint && !selected) return pen;

            float zoom = ZoomOf(g);
            if (zoom < 0.5f) return pen;
            if (kind == GH_WireType.list)
            {
                pen.Width = 5f * widthScale;
                pen.CompoundArray = new float[] { 0f, 0.4f, 0.6f, 1f };
            }
            else if (kind == GH_WireType.tree)
            {
                pen.Width = 5f * widthScale;
                pen.DashCap = DashCap.Round;
                pen.DashPattern = new float[] { 3f, 0.5f };
                pen.CompoundArray = new float[] { 0f, 0.35f, 0.65f, 1f };
            }
            return pen;
        }

        private static Brush TryGradient(PointF a, PointF b, Color c0, Color c1)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            if (dx * dx + dy * dy < 4f) return null;
            // GDI+ отвергает строго горизонтальную или вертикальную ось градиента.
            if (Math.Abs(dx) < 0.05f) b.X = a.X + (dx < 0f ? -0.05f : 0.05f);
            if (Math.Abs(dy) < 0.05f) b.Y = a.Y + (dy < 0f ? -0.05f : 0.05f);
            LinearGradientBrush brush = null;
            try
            {
                brush = new LinearGradientBrush(a, b, c0, c1);
                // Clamp для LinearGradientBrush запрещён и бросает ArgumentException —
                // тогда перо оставалось сплошным цветом начала.
                brush.WrapMode = WrapMode.TileFlipXY;
                return brush;
            }
            catch
            {
                if (brush != null) brush.Dispose();
                return null;
            }
        }

        private static bool SamplePath(GraphicsPath path, float along, out PointF point, out PointF tangent, out float length)
        {
            point = PointF.Empty;
            tangent = new PointF(1f, 0f);
            length = 0f;
            if (path == null || path.PointCount < 2) return false;

            PointF[] pts;
            using (GraphicsPath flat = (GraphicsPath)path.Clone())
            {
                flat.Flatten(null, 1.2f);
                pts = flat.PathPoints;
            }
            if (pts == null || pts.Length < 2) return false;

            float total = 0f;
            for (int i = 1; i < pts.Length; i++)
                total += Dist(pts[i - 1], pts[i]);
            length = total;
            if (total < 0.5f)
            {
                point = pts[pts.Length / 2];
                return true;
            }

            if (along < 0.05f) along = 0.05f;
            if (along > 0.95f) along = 0.95f;
            float target = total * along;
            float walked = 0f;
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = Dist(pts[i - 1], pts[i]);
                if (walked + seg >= target || i == pts.Length - 1)
                {
                    float t = seg < 0.001f ? 0f : (target - walked) / seg;
                    if (t < 0f) t = 0f;
                    if (t > 1f) t = 1f;
                    point = Lerp(pts[i - 1], pts[i], t);
                    tangent = new PointF(pts[i].X - pts[i - 1].X, pts[i].Y - pts[i - 1].Y);
                    return true;
                }
                walked += seg;
            }
            point = pts[pts.Length / 2];
            return true;
        }

        private static Color Opaque(Color color, Color fallback)
        {
            if (color.A < 8) color = fallback;
            return Color.FromArgb(255, color.R, color.G, color.B);
        }

        private static void DrawTag(Graphics g, TagMark tag, WirePainterConfig cfg, float zoom)
        {
            if (tag == null || string.IsNullOrEmpty(tag.Text)) return;
            Matrix world = null;
            GraphicsState state = g.Save();
            try
            {
                // В координатах экрана, без масштаба холста: иначе градиент дробится и рябит.
                world = g.Transform.Clone();
                PointF[] anchor = new PointF[] { tag.Anchor };
                world.TransformPoints(anchor);
                g.ResetTransform();

                float size = Math.Max(1f, (float)cfg.TagSize);
                float outline = (float)cfg.TagOutline;
                using (var font = new Font("Segoe UI", size, FontStyle.Bold, GraphicsUnit.Pixel))
                {
                    SizeF measured = g.MeasureString(tag.Text, font);
                    const float padX = 4f;
                    const float padY = 2f;
                    var rect = new RectangleF(
                        anchor[0].X - measured.Width * 0.5f - padX,
                        anchor[0].Y - measured.Height * 0.5f - padY,
                        measured.Width + padX * 2f,
                        measured.Height + padY * 2f);
                    float rad = Math.Min(rect.Height * 0.45f, 5f);
                    bool gradient = tag.Color2.A > 0 && tag.Color2.ToArgb() != tag.Color.ToArgb();
                    Color inkBg = gradient ? Mix(tag.Color, tag.Color2) : tag.Color;
                    using (GraphicsPath bubble = RoundRect(rect, rad))
                    using (Brush brush = TagFill(rect, tag, gradient))
                    using (var text = new SolidBrush(Ink(inkBg)))
                    using (var format = new StringFormat())
                    {
                        g.FillPath(brush, bubble);
                        if (outline > 0.05f)
                        {
                            using (var edge = new Pen(Darken(inkBg), Math.Max(0.6f, outline)))
                                g.DrawPath(edge, bubble);
                        }
                        format.Alignment = StringAlignment.Center;
                        format.LineAlignment = StringAlignment.Center;
                        g.DrawString(tag.Text, font, text, rect, format);
                    }
                }
            }
            finally
            {
                if (world != null) world.Dispose();
                try { g.Restore(state); } catch { }
            }
        }

        private static GraphicsPath RoundRect(RectangleF r, float rad)
        {
            var path = new GraphicsPath();
            float d = rad * 2f;
            if (d < 1f || d > r.Width || d > r.Height)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static Brush TagFill(RectangleF rect, TagMark tag, bool gradient)
        {
            Color right = WithAlpha(tag.Color, Math.Max((int)tag.Color.A, 210));
            if (!gradient || rect.Width < 2f || rect.Height < 2f) return new SolidBrush(right);
            Color left = WithAlpha(tag.Color2, Math.Max((int)tag.Color2.A, 210));
            try
            {
                // Слева цвет конца, справа цвет начала.
                return new LinearGradientBrush(rect, left, right, LinearGradientMode.Horizontal);
            }
            catch
            {
                return new SolidBrush(right);
            }
        }

        private static Color Mix(Color a, Color b)
        {
            return Color.FromArgb(
                (a.R + b.R) / 2,
                (a.G + b.G) / 2,
                (a.B + b.B) / 2);
        }

        private sealed class TagMark
        {
            public PointF Anchor;
            public string Text;
            public Color Color;
            public Color Color2;
        }

        /// <summary>
        /// Как в Grasshopper: Wire Display параметра красит только входящие провода.
        /// Выход того же параметра остаётся обычным.
        /// </summary>
        private static int WireDisplay(IGH_Param target)
        {
            try { return (int)target.WireDisplay; }
            catch { return 0; }
        }

        private static bool Selected(IGH_Attributes attrs)
        {
            if (attrs == null) return false;
            if (attrs.Selected) return true;
            try
            {
                IGH_Attributes top = attrs.GetTopLevel;
                return top != null && top.Selected;
            }
            catch { return false; }
        }

        private static PointF Grip(IGH_Attributes attrs, bool source)
        {
            if (source)
            {
                if (attrs.HasOutputGrip) return attrs.OutputGrip;
                RectangleF box = attrs.Bounds;
                return box.Width > 1f ? new PointF(box.Right, attrs.Pivot.Y) : attrs.Pivot;
            }
            if (attrs.HasInputGrip) return attrs.InputGrip;
            RectangleF bounds = attrs.Bounds;
            return bounds.Width > 1f ? new PointF(bounds.Left, attrs.Pivot.Y) : attrs.Pivot;
        }

        private static IEnumerable<IGH_Param> Inputs(object obj)
        {
            var comp = obj as IGH_Component;
            if (comp != null) return comp.Params.Input;
            var param = obj as IGH_Param;
            if (param != null) return new IGH_Param[] { param };
            return null;
        }

        private static float ZoomOf(Graphics g)
        {
            try
            {
                float z = Math.Abs(g.Transform.Elements[0]);
                if (z > 0.02f) return z;
            }
            catch { }
            return 1f;
        }

        private static Color ApplyOpacity(Color color, double opacity)
        {
            int a = (int)Math.Round(color.A * opacity);
            if (a < 8) a = 8;
            if (a > 255) a = 255;
            return Color.FromArgb(a, color.R, color.G, color.B);
        }

        private static Color WithAlpha(Color color, int alpha)
        {
            if (alpha < 8) alpha = 8;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        private static Color Darken(Color color)
        {
            return Color.FromArgb(
                Math.Max(0, color.R * 40 / 100),
                Math.Max(0, color.G * 40 / 100),
                Math.Max(0, color.B * 40 / 100));
        }

        private static Color Ink(Color bg)
        {
            float lum = (bg.R * 0.299f + bg.G * 0.587f + bg.B * 0.114f) / 255f;
            return lum > 0.62f ? Color.FromArgb(28, 28, 28) : Color.White;
        }

        private static float Dist(PointF a, PointF b)
        {
            float x = a.X - b.X;
            float y = a.Y - b.Y;
            return (float)Math.Sqrt(x * x + y * y);
        }

        private static PointF Lerp(PointF a, PointF b, float t)
        {
            return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }
    }
}
