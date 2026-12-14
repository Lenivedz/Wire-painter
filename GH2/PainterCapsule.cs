using System;
using Eto.Drawing;
using Eto.Forms;
using Grasshopper2.Components;
using Grasshopper2.Doc.Attributes;
using Grasshopper2.UI;
using Grasshopper2.UI.Flex;
using Grasshopper2.UI.Skinning;

namespace WireTypePainter
{
public sealed class PainterCapsule : ComponentAttributes, IResponsive
{
    private const float MinWidth = 196f;
        private static readonly string[] Names = { "Bezier", "Line", "Electric" };

        private struct Row
        {
            public string Label;
            public int Id;
            public double Min;
            public double Max;
            public RectangleF Track;
        }

        private readonly CapsuleMouse _mouse;
        private RectangleF _onHit;
        private RectangleF _tagsHit;
        private RectangleF _resetHit;
        private RectangleF _menuHit;
        private RectangleF _widthTrack;
        private RectangleF _opacityTrack;
        private RectangleF _sizeTrack;
        private RectangleF _shapeBox;
        private readonly Row[] _rows = new Row[4];
        private int _rowCount;
        private int _drag;
        private int _shapeDrag;

        public PainterCapsule(Component owner) : base(owner)
        {
            _mouse = new CapsuleMouse(this);
        }

        Responses IResponsive.Responder { get { return _mouse; } }

        public override void Layout(Shape shape)
        {
            base.Layout(shape);
            var cfg = Gh2Settings.Current;
            FillRows(cfg.Shape.Style);
            float shapeH = 18f + _rowCount * 16f;
            float panel = 34f + 4f + 58f + 4f + shapeH + 4f + 32f + 8f;

            var box = CentralBox;
            if (box.Width < MinWidth) box.Width = MinWidth;
            box.Height += panel;
            CentralBox = box;
            LayoutBounds(shape);

            float x = box.X + 12f;
            float w = box.Width - 24f;
            float y = box.Bottom - panel + 4f;

            _onHit = new RectangleF(x + 8f, y + 16f, 48f, 14f);
            _tagsHit = new RectangleF(_onHit.Right + 6f, y + 16f, 58f, 14f);
            _resetHit = new RectangleF(x + w - 56f, y + 15f, 48f, 16f);
            var wire = new RectangleF(x, y + 38f, w, 58f);
            _menuHit = new RectangleF(x + 8f, wire.Y + 16f, w - 16f, 16f);
            _widthTrack = Track(x + 8f, wire.Bottom - 16f, w - 16f);
            _shapeBox = new RectangleF(x, wire.Bottom + 4f, w, shapeH);
            for (int i = 0; i < _rowCount; i++)
            {
                var row = _rows[i];
                row.Track = Track(x + 8f, _shapeBox.Y + 16f + i * 16f, w - 16f);
                _rows[i] = row;
            }
            var paint = new RectangleF(x, _shapeBox.Bottom + 4f, w, 32f);
            _opacityTrack = Track(x + 8f, paint.Y + 2f, w - 16f);
            _sizeTrack = Track(x + 8f, paint.Y + 18f, w - 16f);
        }

        protected override void DrawContent(Grasshopper2.Eto.Drawing.Context context, Skin skin, Grasshopper2.UI.Primitives.Capsule capsule, Shade shade)
        {
            base.DrawContent(context, skin, capsule, shade);
            var g = context.Graphics;
            var cfg = Gh2Settings.Current;
            DrawCheck(g, _onHit, "On", cfg.Enabled);
            DrawCheck(g, _tagsHit, "Tags", cfg.ShowTags);
            DrawButton(g, _resetHit, "Reset");
            DrawMenu(g, _menuHit, cfg.Shape.Style);
            DrawSlider(g, _widthTrack, "Width", cfg.Width, 0.2, 4.0, cfg.Width.ToString("0.00"));
            for (int i = 0; i < _rowCount; i++)
            {
                var row = _rows[i];
                double value = ShapeValue(cfg.Shape, row.Id);
                DrawSlider(g, row.Track, row.Label, value, row.Min, row.Max, row.Max <= 1.0 ? value.ToString("0.00") : value.ToString("0.##"));
            }
            DrawSlider(g, _opacityTrack, "Opacity", cfg.Opacity, 0.05, 1.0, cfg.Opacity.ToString("0.00"));
            DrawSlider(g, _sizeTrack, "Tag", cfg.TagSize, 5.0, 28.0, ((int)Math.Round(cfg.TagSize)).ToString());
        }

        internal Response OnDown(ResponseMouseArgs e)
        {
            var p = e.ContentLocation;
            var cfg = Gh2Settings.Current;
            if (Hit(_resetHit, p))
            {
                cfg.Reset();
                Commit(true);
                InvalidateLayout();
                if (Owner != null) Owner.OnLayoutChanged();
                return Response.Handled;
            }
            if (Hit(_onHit, p))
            {
                cfg.Enabled = !cfg.Enabled;
                cfg.ApplyWireShape();
                Commit(true);
                return Response.Handled;
            }
            if (Hit(_tagsHit, p))
            {
                cfg.ShowTags = !cfg.ShowTags;
                Commit(true);
                return Response.Handled;
            }
            if (Hit(_menuHit, p))
            {
                ShowStyleMenu();
                return Response.Handled;
            }
            if (Hit(_widthTrack, p))
            {
                _drag = 3;
                cfg.Width = Read(_widthTrack, p, 0.2, 4.0);
                Commit(false);
                return Response.Capture;
            }
            for (int i = 0; i < _rowCount; i++)
            {
                if (!Hit(_rows[i].Track, p)) continue;
                _drag = 4;
                _shapeDrag = i;
                SetShape(cfg, _rows[i].Id, Read(_rows[i].Track, p, _rows[i].Min, _rows[i].Max));
                Commit(false);
                return Response.Capture;
            }
            if (Hit(_opacityTrack, p))
            {
                _drag = 1;
                cfg.Opacity = Read(_opacityTrack, p, 0.05, 1.0);
                Commit(false);
                return Response.Capture;
            }
            if (Hit(_sizeTrack, p))
            {
                _drag = 2;
                cfg.TagSize = Read(_sizeTrack, p, 5.0, 28.0);
                Commit(false);
                return Response.Capture;
            }
            return Response.Ignored;
        }

        internal Response OnDrag(ResponseMouseArgs e)
        {
            if (_drag == 0) return Response.Ignored;
            var cfg = Gh2Settings.Current;
            var p = e.ContentLocation;
            if (_drag == 1) cfg.Opacity = Read(_opacityTrack, p, 0.05, 1.0);
            else if (_drag == 2) cfg.TagSize = Read(_sizeTrack, p, 5.0, 28.0);
            else if (_drag == 3) cfg.Width = Read(_widthTrack, p, 0.2, 4.0);
            else if (_shapeDrag >= 0 && _shapeDrag < _rowCount)
            {
                var row = _rows[_shapeDrag];
                SetShape(cfg, row.Id, Read(row.Track, p, row.Min, row.Max));
            }
            Commit(false);
            e.Invalidate();
            return Response.Capture;
        }

        internal Response OnUp(ResponseMouseArgs e)
        {
            if (_drag == 0) return Response.Ignored;
            _drag = 0;
            _shapeDrag = -1;
            try { Gh2Settings.Current.Save(); } catch { }
            return Response.Release;
        }

        private void ShowStyleMenu()
        {
            var menu = new ContextMenu();
            int current = Gh2Settings.Current.Shape.Style;
            int currentStyle = ShapeNumbers.NormalizeStyle(current);
            for (int i = 0; i < Names.Length; i++)
            {
                int styleId = ShapeNumbers.StyleFromMenu(i);
                var item = new ButtonMenuItem { Text = Names[i] };
                if (styleId == currentStyle) item.Text = "• " + Names[i];
                item.Click += delegate
                {
                    var cfg = Gh2Settings.Current;
                    var shape = cfg.Shape;
                    shape.Style = styleId;
                    cfg.Shape = shape;
                    Commit(true);
                    InvalidateLayout();
                    if (Owner != null) Owner.OnLayoutChanged();
                };
                menu.Items.Add(item);
            }
            menu.Show();
        }

        private void Commit(bool save)
        {
            var cfg = Gh2Settings.Current;
            cfg.Normalize();
            if (save) cfg.Save();
            if (Owner != null) Owner.OnDisplayChanged();
        }

        private void FillRows(int style)
        {
            _rowCount = 0;
            style = ShapeNumbers.NormalizeStyle(style);
            if (style == 0)
            {
                Add("X", 0, 0, 1);
                Add("Y", 1, 0, 1);
            }
            else if (style == 2)
            {
                Add("Extend", 3, 0, 100);
                Add("Radius", 4, 0, 100);
            }
            else
            {
                Add("Extend", 8, 0, 100);
                Add("Pitch", 9, 0, 1);
                Add("Radius 1", 10, 0, 1000);
                Add("Radius 2", 11, 0, 100);
            }
        }

        private void Add(string label, int id, double min, double max)
        {
            var row = new Row();
            row.Label = label;
            row.Id = id;
            row.Min = min;
            row.Max = max;
            _rows[_rowCount++] = row;
        }

        private static double ShapeValue(ShapeNumbers shape, int id)
        {
            switch (id)
            {
                case 0: return shape.BezierRatioX;
                case 1: return shape.BezierRatioY;
                case 2: return shape.BezierLength;
                case 3: return shape.LineExtend;
                case 4: return shape.LineRadius;
                case 5: return shape.PolylineExtend;
                case 6: return shape.PolylineMulty;
                case 7: return shape.PolylineRadius;
                case 8: return shape.ElectricExtend;
                case 9: return shape.ElectricMulty;
                case 10: return shape.ElectricRadius1;
                default: return shape.ElectricRadius2;
            }
        }

        private static void SetShape(Gh2Settings cfg, int id, double value)
        {
            var shape = cfg.Shape;
            float v = (float)value;
            switch (id)
            {
                case 0: shape.BezierRatioX = v; break;
                case 1: shape.BezierRatioY = v; break;
                case 2: shape.BezierLength = v; break;
                case 3: shape.LineExtend = v; break;
                case 4: shape.LineRadius = v; break;
                case 5: shape.PolylineExtend = v; break;
                case 6: shape.PolylineMulty = v; break;
                case 7: shape.PolylineRadius = v; break;
                case 8: shape.ElectricExtend = v; break;
                case 9: shape.ElectricMulty = v; break;
                case 10: shape.ElectricRadius1 = v; break;
                default: shape.ElectricRadius2 = v; break;
            }
            cfg.Shape = shape;
        }

        private static RectangleF Track(float x, float y, float w)
        {
            return new RectangleF(x + 58f, y + 3f, Math.Max(12f, w - 94f), 7f);
        }

        private static bool Hit(RectangleF r, PointF p)
        {
            r.Inflate(2f, 3f);
            return r.Contains(p);
        }

        private static double Read(RectangleF track, PointF p, double min, double max)
        {
            float t = track.Width < 1f ? 0f : (p.X - track.X) / track.Width;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return min + (max - min) * t;
        }

        private static void DrawButton(Graphics g, RectangleF hit, string text)
        {
            g.FillRectangle(Colors.White, hit);
            g.DrawRectangle(Colors.Gray, hit);
            using (var font = new Font(FontFamilies.Sans, 8))
                g.DrawText(font, Colors.Black, hit.X + 8f, hit.Y + 1f, text);
        }

        private static void DrawCheck(Graphics g, RectangleF hit, string text, bool on)
        {
            var box = new RectangleF(hit.X, hit.Y + 1f, 11f, 11f);
            g.FillRectangle(on ? Colors.Green : Colors.White, box);
            g.DrawRectangle(Colors.Black, box);
            using (var font = new Font(FontFamilies.Sans, 8))
                g.DrawText(font, Colors.Black, box.Right + 4f, hit.Y - 1f, text);
        }

        private static void DrawMenu(Graphics g, RectangleF hit, int style)
        {
            int nameIndex = ShapeNumbers.MenuIndex(style);
            g.FillRectangle(Colors.White, hit);
            g.DrawRectangle(Colors.Gray, hit);
            using (var font = new Font(FontFamilies.Sans, 8))
                g.DrawText(font, Colors.Black, hit.X + 4f, hit.Y + 1f, Names[nameIndex]);
        }

        private static void DrawSlider(Graphics g, RectangleF track, string label, double value, double min, double max, string text)
        {
            using (var font = new Font(FontFamilies.Sans, 8))
            {
                g.DrawText(font, Colors.Black, track.X - 56f, track.Y - 3f, label);
                g.FillRectangle(Colors.LightGrey, track);
                double span = max - min;
                float t = span <= 0 ? 0f : (float)((value - min) / span);
                if (t < 0f) t = 0f;
                if (t > 1f) t = 1f;
                g.FillRectangle(Colors.SteelBlue, new RectangleF(track.X, track.Y, Math.Max(2f, track.Width * t), track.Height));
                g.DrawText(font, Colors.Black, track.Right + 4f, track.Y - 3f, text);
            }
        }

        private sealed class CapsuleMouse : Responses
        {
            private readonly PainterCapsule _owner;
            public CapsuleMouse(PainterCapsule owner) : base(CoordinateSystem.Content)
            {
                _owner = owner;
            }
            public override Response MouseDown(ResponseMouseArgs e) { return _owner.OnDown(e); }
            public override Response MouseDrag(ResponseMouseArgs e) { return _owner.OnDrag(e); }
            public override Response MouseUp(ResponseMouseArgs e) { return _owner.OnUp(e); }
        }
    }
}
