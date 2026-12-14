using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;
using Grasshopper;
using Grasshopper.GUI;
using Grasshopper.GUI.Base;
using Grasshopper.GUI.Canvas;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Attributes;

namespace WireTypePainter
{
    /// <summary>
    /// UI ноды: Wire / Shape / Tags / Opacity+Blend.
    /// Цвета типов задаются только через Input Palette.
    /// </summary>
    public class WirePainterAttributes : GH_ComponentAttributes
    {
        private const float MinWidth = 252f;
        private const float LabelW = 58f;
        private const float ValueW = 48f;

        private struct ShapeRow
        {
            public string Label;
            public int Id;
            public double Min;
            public double Max;
            public RectangleF Track;
            public RectangleF ValueBox;
        }

        private RectangleF _card;
        private RectangleF _wireBox;
        private RectangleF _shapeBox;
        private RectangleF _tagsBox;
        private RectangleF _onHit;
        private RectangleF _tagsHit;
        private RectangleF _resetHit;
        private RectangleF _menuHit;
        private RectangleF _widthTrack;
        private RectangleF _widthValue;
        private RectangleF _opacityTrack;
        private RectangleF _opacityValue;
        private RectangleF _sizeTrack;
        private RectangleF _sizeValue;
        private RectangleF _alongTrack;
        private RectangleF _alongValue;
        private RectangleF _minLenTrack;
        private RectangleF _minLenValue;
        private RectangleF _fadeTrack;
        private RectangleF _fadeValue;
        private RectangleF _blendHit;
        private RectangleF _customHit;
        private RectangleF _startSwatch;
        private RectangleF _endSwatch;
        private readonly ShapeRow[] _rows = new ShapeRow[4];
        private int _rowCount;
        private int _drag;
        private int _shapeDrag;

        public WirePainterAttributes(WireTypePainterComponent owner) : base(owner) { }

        protected override void Layout()
        {
            var cfg = WirePainterConfig.Current;
            FillRows(cfg.Style);
            const float header = 24f;
            const float section = 16f;
            const float menu = 18f;
            const float slider = 20f;
            const float gap = 8f;
            float wireBlock = section + menu + slider;
            float shapeBlock = section + _rowCount * slider;
            float tagsBlock = cfg.ShowTags ? section + slider * 4f : 0f;
            float paintBlock = section + slider + 18f + 20f;
            float panel = 8f + header + gap + wireBlock + gap + shapeBlock
                + (tagsBlock > 0 ? gap + tagsBlock : 0f)
                + gap + paintBlock + 14f;

            base.Layout();
            RectangleF bounds = Bounds;
            if (bounds.Width < MinWidth)
            {
                float extra = MinWidth - bounds.Width;
                bounds.X -= extra * 0.5f;
                bounds.Width = MinWidth;
            }
            LayoutInputParams(Owner, bounds);
            LayoutOutputParams(Owner, bounds);
            bounds.Height += panel;
            Bounds = bounds;

            float x = bounds.X + 14f;
            float w = bounds.Width - 28f;
            float y = bounds.Bottom - panel + 2f;
            _card = new RectangleF(x, y, w, panel - 10f);

            float ix = x + 8f;
            float iw = w - 16f;
            float cy = y + 6f;
            _onHit = new RectangleF(ix, cy + 3f, 46f, 16f);
            _tagsHit = new RectangleF(ix + 52f, cy + 3f, 58f, 16f);
            _resetHit = new RectangleF(ix + iw - 52f, cy + 2f, 52f, 16f);

            cy += header + gap;
            _wireBox = new RectangleF(ix, cy, iw, wireBlock);
            _menuHit = new RectangleF(ix, cy + section, iw, 16f);
            PlaceSlider(ix, cy + section + menu, iw, out _widthTrack, out _widthValue);

            cy += wireBlock + gap;
            _shapeBox = new RectangleF(ix, cy, iw, shapeBlock);
            for (int i = 0; i < _rowCount; i++)
            {
                ShapeRow row = _rows[i];
                PlaceSlider(ix, cy + section + i * slider, iw, out row.Track, out row.ValueBox);
                _rows[i] = row;
            }

            cy += shapeBlock;
            if (cfg.ShowTags)
            {
                cy += gap;
                _tagsBox = new RectangleF(ix, cy, iw, tagsBlock);
                PlaceSlider(ix, cy + section, iw, out _sizeTrack, out _sizeValue);
                PlaceSlider(ix, cy + section + slider, iw, out _alongTrack, out _alongValue);
                PlaceSlider(ix, cy + section + slider * 2f, iw, out _minLenTrack, out _minLenValue);
                PlaceSlider(ix, cy + section + slider * 3f, iw, out _fadeTrack, out _fadeValue);
                cy += tagsBlock;
            }
            else
            {
                _tagsBox = RectangleF.Empty;
                _sizeTrack = _sizeValue = RectangleF.Empty;
                _alongTrack = _alongValue = RectangleF.Empty;
                _minLenTrack = _minLenValue = RectangleF.Empty;
                _fadeTrack = _fadeValue = RectangleF.Empty;
            }

            cy += gap;
            PlaceSlider(ix, cy + section, iw, out _opacityTrack, out _opacityValue);
            _blendHit = new RectangleF(ix, cy + section + slider + 2f, 96f, 16f);
            float ends = cy + section + slider + 20f;
            _customHit = new RectangleF(ix, ends, 68f, 16f);
            _startSwatch = new RectangleF(ix + 76f, ends, 68f, 16f);
            _endSwatch = new RectangleF(ix + 150f, ends, 62f, 16f);
        }

        private static void PlaceSlider(float x, float y, float w, out RectangleF track, out RectangleF valueBox)
        {
            float trackW = Math.Max(24f, w - LabelW - ValueW - 6f);
            track = new RectangleF(x + LabelW, y + 7f, trackW, 6f);
            valueBox = new RectangleF(track.Right + 6f, y + 2f, ValueW, 16f);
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
            var row = new ShapeRow();
            row.Label = label;
            row.Id = id;
            row.Min = min;
            row.Max = max;
            _rows[_rowCount] = row;
            _rowCount++;
        }

        protected override void Render(GH_Canvas canvas, Graphics graphics, GH_CanvasChannel channel)
        {
            base.Render(canvas, graphics, channel);
            if (channel != GH_CanvasChannel.Objects) return;

            var cfg = WirePainterConfig.Current;
            var state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                DrawCard(graphics, _card);
                DrawCheck(graphics, _onHit, "On", cfg.Enabled);
                DrawCheck(graphics, _tagsHit, "Tags", cfg.ShowTags);
                DrawButton(graphics, _resetHit, "Reset");

                DrawTitle(graphics, _wireBox.X, _wireBox.Y, _wireBox.Width, "Wire");
                DrawMenu(graphics, _menuHit, cfg.Style);
                DrawSlider(graphics, _widthTrack, _widthValue, "Width", cfg.Width, 0.2, 4.0, Format(cfg.Width));

                DrawTitle(graphics, _shapeBox.X, _shapeBox.Y, _shapeBox.Width, "Shape");
                for (int i = 0; i < _rowCount; i++)
                {
                    ShapeRow row = _rows[i];
                    double value = cfg.ShapeValue(row.Id);
                    DrawSlider(graphics, row.Track, row.ValueBox, row.Label, value, row.Min, row.Max, Format(value));
                }

                if (cfg.ShowTags)
                {
                    DrawTitle(graphics, _tagsBox.X, _tagsBox.Y, _tagsBox.Width, "Tags");
                    DrawSlider(graphics, _sizeTrack, _sizeValue, "Size", cfg.TagSize, 5.0, 28.0, Format(cfg.TagSize));
                    DrawSlider(graphics, _alongTrack, _alongValue, "Along", cfg.TagAlong, 0.1, 0.9, Format(cfg.TagAlong));
                    DrawSlider(graphics, _minLenTrack, _minLenValue, "MinLen", cfg.TagMinLength, 0.0, 200.0, Format(cfg.TagMinLength));
                    DrawSlider(graphics, _fadeTrack, _fadeValue, "FadeZ", cfg.TagFadeZoom, 0.1, 1.5, Format(cfg.TagFadeZoom));
                }

                DrawTitle(graphics, _opacityTrack.X - LabelW, _opacityTrack.Y - 23f, _card.Width - 28f, "Paint");
                DrawSlider(graphics, _opacityTrack, _opacityValue, "Opacity", cfg.Opacity, 0.1, 1.0, Format(cfg.Opacity));
                DrawCheck(graphics, _blendHit, "Blend ends", cfg.BlendEnds);
                DrawCheck(graphics, _customHit, "Select", cfg.UseEndColors);
                DrawSwatch(graphics, _startSwatch, "Start", cfg.WireStartColor);
                DrawSwatch(graphics, _endSwatch, "End", cfg.WireEndColor);
            }
            finally
            {
                graphics.Restore(state);
            }
        }

        public override GH_ObjectResponse RespondToMouseDown(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button != MouseButtons.Left) return base.RespondToMouseDown(sender, e);
            PointF p = e.CanvasLocation;
            var cfg = WirePainterConfig.Current;

            if (Hit(_resetHit, p))
            {
                cfg.Reset();
                WireSkinOverride.ShowNative(sender);
                ExpireLayout();
                Commit(true);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_onHit, p))
            {
                cfg.Enabled = !cfg.Enabled;
                if (!cfg.Enabled) WireSkinOverride.ShowNative(sender);
                Commit(true);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_tagsHit, p))
            {
                cfg.ShowTags = !cfg.ShowTags;
                ExpireLayout();
                Commit(true);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_blendHit, p))
            {
                cfg.BlendEnds = !cfg.BlendEnds;
                Commit(true);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_customHit, p))
            {
                cfg.UseEndColors = !cfg.UseEndColors;
                Commit(true);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_startSwatch, p))
            {
                PickEndColor(sender, true);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_endSwatch, p))
            {
                PickEndColor(sender, false);
                return GH_ObjectResponse.Handled;
            }
            if (Hit(_menuHit, p))
            {
                ShowStyleMenu(sender, e.ControlLocation);
                return GH_ObjectResponse.Handled;
            }

            if (TryEditValue(sender, p)) return GH_ObjectResponse.Handled;

            if (HitTrack(_widthTrack, p))
            {
                _drag = 3;
                cfg.Width = ReadSlider(p, _widthTrack, 0.2, 4.0);
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            for (int i = 0; i < _rowCount; i++)
            {
                if (!HitTrack(_rows[i].Track, p)) continue;
                _drag = 4;
                _shapeDrag = i;
                cfg.SetShapeValue(_rows[i].Id, ReadSlider(p, _rows[i].Track, _rows[i].Min, _rows[i].Max));
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            if (HitTrack(_opacityTrack, p))
            {
                _drag = 1;
                cfg.Opacity = ReadSlider(p, _opacityTrack, 0.1, 1.0);
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            if (cfg.ShowTags && HitTrack(_sizeTrack, p))
            {
                _drag = 2;
                cfg.TagSize = ReadSlider(p, _sizeTrack, 5.0, 28.0);
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            if (cfg.ShowTags && HitTrack(_alongTrack, p))
            {
                _drag = 5;
                cfg.TagAlong = ReadSlider(p, _alongTrack, 0.1, 0.9);
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            if (cfg.ShowTags && HitTrack(_minLenTrack, p))
            {
                _drag = 6;
                cfg.TagMinLength = ReadSlider(p, _minLenTrack, 0.0, 200.0);
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            if (cfg.ShowTags && HitTrack(_fadeTrack, p))
            {
                _drag = 7;
                cfg.TagFadeZoom = ReadSlider(p, _fadeTrack, 0.1, 1.5);
                Commit(false);
                return GH_ObjectResponse.Handled;
            }
            return base.RespondToMouseDown(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseDoubleClick(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (e.Button != MouseButtons.Left) return base.RespondToMouseDoubleClick(sender, e);
            if (TryEditValue(sender, e.CanvasLocation)) return GH_ObjectResponse.Handled;
            if (TryEditFromTrack(sender, e.CanvasLocation)) return GH_ObjectResponse.Handled;
            return base.RespondToMouseDoubleClick(sender, e);
        }

        public override GH_ObjectResponse RespondToMouseMove(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (_drag == 0) return base.RespondToMouseMove(sender, e);
            var cfg = WirePainterConfig.Current;
            if (_drag == 1) cfg.Opacity = ReadSlider(e.CanvasLocation, _opacityTrack, 0.1, 1.0);
            else if (_drag == 2) cfg.TagSize = ReadSlider(e.CanvasLocation, _sizeTrack, 5.0, 28.0);
            else if (_drag == 3) cfg.Width = ReadSlider(e.CanvasLocation, _widthTrack, 0.2, 4.0);
            else if (_drag == 5) cfg.TagAlong = ReadSlider(e.CanvasLocation, _alongTrack, 0.1, 0.9);
            else if (_drag == 6) cfg.TagMinLength = ReadSlider(e.CanvasLocation, _minLenTrack, 0.0, 200.0);
            else if (_drag == 7) cfg.TagFadeZoom = ReadSlider(e.CanvasLocation, _fadeTrack, 0.1, 1.5);
            else if (_shapeDrag >= 0 && _shapeDrag < _rowCount)
            {
                ShapeRow row = _rows[_shapeDrag];
                cfg.SetShapeValue(row.Id, ReadSlider(e.CanvasLocation, row.Track, row.Min, row.Max));
            }
            Commit(false);
            return GH_ObjectResponse.Handled;
        }

        public override GH_ObjectResponse RespondToMouseUp(GH_Canvas sender, GH_CanvasMouseEvent e)
        {
            if (_drag == 0) return base.RespondToMouseUp(sender, e);
            _drag = 0;
            _shapeDrag = -1;
            try { WirePainterConfig.Current.Save(); } catch { }
            return GH_ObjectResponse.Handled;
        }

        private bool TryEditValue(GH_Canvas canvas, PointF p)
        {
            var cfg = WirePainterConfig.Current;
            if (HitBox(_widthValue, p))
            {
                EditNumber(canvas, _widthValue, cfg.Width, 0.2, 4.0, delegate(double v) { cfg.Width = v; Commit(true); });
                return true;
            }
            for (int i = 0; i < _rowCount; i++)
            {
                if (!HitBox(_rows[i].ValueBox, p)) continue;
                int id = _rows[i].Id;
                double min = _rows[i].Min;
                double max = _rows[i].Max;
                RectangleF box = _rows[i].ValueBox;
                EditNumber(canvas, box, cfg.ShapeValue(id), min, max, delegate(double v)
                {
                    cfg.SetShapeValue(id, v);
                    Commit(true);
                });
                return true;
            }
            if (cfg.ShowTags && HitBox(_sizeValue, p))
            {
                EditNumber(canvas, _sizeValue, cfg.TagSize, 5.0, 28.0, delegate(double v) { cfg.TagSize = v; Commit(true); });
                return true;
            }
            if (cfg.ShowTags && HitBox(_alongValue, p))
            {
                EditNumber(canvas, _alongValue, cfg.TagAlong, 0.1, 0.9, delegate(double v) { cfg.TagAlong = v; Commit(true); });
                return true;
            }
            if (cfg.ShowTags && HitBox(_minLenValue, p))
            {
                EditNumber(canvas, _minLenValue, cfg.TagMinLength, 0.0, 200.0, delegate(double v) { cfg.TagMinLength = v; Commit(true); });
                return true;
            }
            if (cfg.ShowTags && HitBox(_fadeValue, p))
            {
                EditNumber(canvas, _fadeValue, cfg.TagFadeZoom, 0.1, 1.5, delegate(double v) { cfg.TagFadeZoom = v; Commit(true); });
                return true;
            }
            if (HitBox(_opacityValue, p))
            {
                EditNumber(canvas, _opacityValue, cfg.Opacity, 0.1, 1.0, delegate(double v) { cfg.Opacity = v; Commit(true); });
                return true;
            }
            return false;
        }

        private bool TryEditFromTrack(GH_Canvas canvas, PointF p)
        {
            var cfg = WirePainterConfig.Current;
            if (HitTrack(_widthTrack, p))
            {
                EditNumber(canvas, _widthValue, cfg.Width, 0.2, 4.0, delegate(double v) { cfg.Width = v; Commit(true); });
                return true;
            }
            for (int i = 0; i < _rowCount; i++)
            {
                if (!HitTrack(_rows[i].Track, p)) continue;
                int id = _rows[i].Id;
                double min = _rows[i].Min;
                double max = _rows[i].Max;
                EditNumber(canvas, _rows[i].ValueBox, cfg.ShapeValue(id), min, max, delegate(double v)
                {
                    cfg.SetShapeValue(id, v);
                    Commit(true);
                });
                return true;
            }
            if (cfg.ShowTags && HitTrack(_sizeTrack, p))
            {
                EditNumber(canvas, _sizeValue, cfg.TagSize, 5.0, 28.0, delegate(double v) { cfg.TagSize = v; Commit(true); });
                return true;
            }
            if (cfg.ShowTags && HitTrack(_alongTrack, p))
            {
                EditNumber(canvas, _alongValue, cfg.TagAlong, 0.1, 0.9, delegate(double v) { cfg.TagAlong = v; Commit(true); });
                return true;
            }
            if (cfg.ShowTags && HitTrack(_minLenTrack, p))
            {
                EditNumber(canvas, _minLenValue, cfg.TagMinLength, 0.0, 200.0, delegate(double v) { cfg.TagMinLength = v; Commit(true); });
                return true;
            }
            if (cfg.ShowTags && HitTrack(_fadeTrack, p))
            {
                EditNumber(canvas, _fadeValue, cfg.TagFadeZoom, 0.1, 1.5, delegate(double v) { cfg.TagFadeZoom = v; Commit(true); });
                return true;
            }
            if (HitTrack(_opacityTrack, p))
            {
                EditNumber(canvas, _opacityValue, cfg.Opacity, 0.1, 1.0, delegate(double v) { cfg.Opacity = v; Commit(true); });
                return true;
            }
            return false;
        }

        private void EditNumber(GH_Canvas canvas, RectangleF box, double current, double min, double max, Action<double> apply)
        {
            if (box.Width < 1f || box.Height < 1f) return;
            Matrix matrix = canvas.Viewport.XFormMatrix(GH_Viewport.GH_DisplayMatrix.CanvasToControl);
            string text = Tenth(current).ToString("0.0", CultureInfo.InvariantCulture);
            var field = new NumberBoxInput(apply, min, max);
            try { field.Font = GH_FontServer.Standard; } catch { }

            // Accept and reject sit in the right 64 screen pixels of the popup.
            // The value chip is narrower than that, so the text field used to cover both buttons.
            float zoom = 1f;
            try { zoom = Math.Abs(canvas.Viewport.Zoom); } catch { }
            if (zoom < 0.2f) zoom = 0.2f;
            float width = 176f / zoom;
            float height = Math.Max(box.Height, 22f / zoom);
            float left = box.Right - width;
            if (left < _card.X + 6f) left = _card.X + 6f;
            float top = box.Y + (box.Height - height) * 0.5f;
            field.Bounds = Rectangle.Round(new RectangleF(left, top, width, height));
            field.ShowTextInputBox(canvas, text, true, false, matrix);
        }

        private void ShowStyleMenu(GH_Canvas canvas, Point controlPoint)
        {
            int current = WirePainterConfig.Current.Style;
            var menu = new ToolStripDropDown();
            try { menu.Font = GH_FontServer.Standard; } catch { }
            for (int i = 0; i < WirePaths.Names.Length; i++)
            {
                int styleId = ShapeNumbers.StyleFromMenu(i);
                var item = new ToolStripMenuItem(WirePaths.Names[i]);
                item.Checked = styleId == ShapeNumbers.NormalizeStyle(current);
                item.Click += delegate
                {
                    WirePainterConfig.Current.Style = styleId;
                    ExpireLayout();
                    Commit(true);
                };
                menu.Items.Add(item);
            }
            menu.Show(canvas, controlPoint);
        }

        private static void PickEndColor(GH_Canvas canvas, bool start)
        {
            var cfg = WirePainterConfig.Current;
            using (var dlg = new ColorDialog())
            {
                dlg.FullOpen = true;
                dlg.Color = start ? cfg.WireStartColor : cfg.WireEndColor;
                if (dlg.ShowDialog(canvas) != DialogResult.OK) return;
                if (start) cfg.WireStartColor = dlg.Color;
                else cfg.WireEndColor = dlg.Color;
                cfg.UseEndColors = true;
                Commit(true);
            }
        }

        private static void DrawSwatch(Graphics g, RectangleF hit, string text, Color color)
        {
            var chip = new RectangleF(hit.X, hit.Y + 2f, 12f, 12f);
            using (var fill = new SolidBrush(color))
            using (var pen = new Pen(Color.FromArgb(90, 90, 88)))
            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Regular, GraphicsUnit.World))
            using (var ink = new SolidBrush(Color.FromArgb(40, 40, 38)))
            {
                FillRound(g, fill, chip, 2f);
                DrawRound(g, pen, chip, 2f);
                g.DrawString(text, font, ink, chip.Right + 4f, hit.Y);
            }
        }

        private static void Commit(bool save)
        {
            var cfg = WirePainterConfig.Current;
            cfg.Normalize();
            if (save)
            {
                try { cfg.Save(); } catch { }
            }
            try { Instances.RedrawCanvas(); } catch { }
        }

        private static string Format(double value)
        {
            return Tenth(value).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static double Tenth(double value)
        {
            return Math.Round(value * 10.0, MidpointRounding.AwayFromZero) / 10.0;
        }

        private static bool Hit(RectangleF r, PointF p)
        {
            if (r.Width < 0.5f || r.Height < 0.5f) return false;
            r.Inflate(4f, 5f);
            return r.Contains(p);
        }

        private static bool HitBox(RectangleF r, PointF p)
        {
            if (r.Width < 0.5f || r.Height < 0.5f) return false;
            r.Inflate(2f, 2f);
            return r.Contains(p);
        }

        private static bool HitTrack(RectangleF r, PointF p)
        {
            if (r.Width < 0.5f || r.Height < 0.5f) return false;
            r.Inflate(2f, 8f);
            return r.Contains(p);
        }

        private static double ReadSlider(PointF p, RectangleF track, double min, double max)
        {
            float t = track.Width < 1f ? 0f : (p.X - track.X) / track.Width;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            double value = Tenth(min + (max - min) * t);
            if (value < min) value = min;
            if (value > max) value = max;
            return value;
        }

        private static void DrawCard(Graphics g, RectangleF box)
        {
            using (var fill = new SolidBrush(Color.FromArgb(252, 252, 250)))
            using (var pen = new Pen(Color.FromArgb(186, 186, 182)))
            {
                FillRound(g, fill, box, 6f);
                DrawRound(g, pen, box, 6f);
            }
        }

        private static void DrawTitle(Graphics g, float x, float y, float width, string title)
        {
            string label = title.ToUpperInvariant();
            using (var font = new Font("Segoe UI", 6.25f, FontStyle.Bold, GraphicsUnit.World))
            using (var ink = new SolidBrush(Color.FromArgb(128, 128, 124)))
            using (var rule = new Pen(Color.FromArgb(214, 214, 210)))
            {
                g.DrawString(label, font, ink, x, y);
                SizeF size = g.MeasureString(label, font);
                float x0 = x + size.Width + 6f;
                float y0 = y + 6.5f;
                if (width > 8f && x0 < x + width - 2f)
                    g.DrawLine(rule, x0, y0, x + width, y0);
            }
        }

        private static void DrawButton(Graphics g, RectangleF hit, string text)
        {
            using (var fill = new SolidBrush(Color.White))
            using (var pen = new Pen(Color.FromArgb(150, 150, 146)))
            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Regular, GraphicsUnit.World))
            using (var ink = new SolidBrush(Color.FromArgb(36, 36, 34)))
            {
                FillRound(g, fill, hit, 3f);
                DrawRound(g, pen, hit, 3f);
                SizeF size = g.MeasureString(text, font);
                g.DrawString(text, font, ink, hit.X + (hit.Width - size.Width) * 0.5f, hit.Y + (hit.Height - size.Height) * 0.5f + 0.5f);
            }
        }

        private static void DrawCheck(Graphics g, RectangleF hit, string text, bool on)
        {
            var box = new RectangleF(hit.X, hit.Y + 2f, 12f, 12f);
            using (var pen = new Pen(on ? Color.FromArgb(46, 110, 72) : Color.FromArgb(140, 140, 136)))
            using (var fill = new SolidBrush(on ? Color.FromArgb(58, 132, 86) : Color.White))
            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Regular, GraphicsUnit.World))
            using (var ink = new SolidBrush(Color.FromArgb(36, 36, 34)))
            {
                FillRound(g, fill, box, 2.5f);
                DrawRound(g, pen, box, 2.5f);
                if (on)
                {
                    using (var mark = new Pen(Color.White, 1.35f))
                    {
                        g.DrawLine(mark, box.X + 2.4f, box.Y + 6.2f, box.X + 4.8f, box.Y + 8.6f);
                        g.DrawLine(mark, box.X + 4.8f, box.Y + 8.6f, box.X + 9.6f, box.Y + 3.2f);
                    }
                }
                g.DrawString(text, font, ink, box.Right + 4f, hit.Y);
            }
        }

        private static void DrawMenu(Graphics g, RectangleF hit, int style)
        {
            int nameIndex = ShapeNumbers.MenuIndex(style);
            using (var fill = new SolidBrush(Color.White))
            using (var edge = new Pen(Color.FromArgb(150, 150, 146)))
            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Regular, GraphicsUnit.World))
            using (var ink = new SolidBrush(Color.FromArgb(28, 28, 26)))
            using (var chevron = new SolidBrush(Color.FromArgb(90, 90, 86)))
            {
                FillRound(g, fill, hit, 3f);
                DrawRound(g, edge, hit, 3f);
                var textBox = new RectangleF(hit.X + 6f, hit.Y, hit.Width - 22f, hit.Height);
                using (var fmt = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                    g.DrawString(WirePaths.Names[nameIndex], font, ink, textBox, fmt);
                float ax = hit.Right - 14f;
                float ay = hit.Y + hit.Height * 0.5f;
                g.FillPolygon(chevron, new[]
                {
                    new PointF(ax, ay - 1.6f),
                    new PointF(ax + 7f, ay - 1.6f),
                    new PointF(ax + 3.5f, ay + 2.6f)
                });
            }
        }

        private static void DrawSlider(Graphics g, RectangleF track, RectangleF valueBox, string label, double value, double min, double max, string text)
        {
            if (track.Width < 0.5f) return;
            double span = max - min;
            float t = span <= 0 ? 0f : (float)((value - min) / span);
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;

            float midY = track.Y + track.Height * 0.5f;
            var rail = new RectangleF(track.X, midY - 1.7f, track.Width, 3.4f);
            float cx = rail.X + rail.Width * t;
            const float thumb = 4.4f;

            using (var font = new Font("Segoe UI", 6.5f, FontStyle.Regular, GraphicsUnit.World))
            using (var labelFmt = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var valueFmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (var muted = new SolidBrush(Color.FromArgb(110, 110, 106)))
            using (var ink = new SolidBrush(Color.FromArgb(32, 32, 30)))
            using (var railBrush = new SolidBrush(Color.FromArgb(220, 220, 216)))
            using (var fillBrush = new SolidBrush(Color.FromArgb(58, 122, 178)))
            using (var thumbFill = new SolidBrush(Color.White))
            using (var thumbEdge = new Pen(Color.FromArgb(58, 122, 178), 1.1f))
            using (var boxFill = new SolidBrush(Color.FromArgb(255, 255, 255)))
            using (var boxEdge = new Pen(Color.FromArgb(176, 176, 172)))
            {
                g.DrawString(label, font, muted, new RectangleF(track.X - LabelW, midY - 8f, LabelW - 6f, 16f), labelFmt);
                FillPill(g, railBrush, rail);
                if (t > 0.004f)
                {
                    var done = rail;
                    done.Width = Math.Max(rail.Height, rail.Width * t);
                    FillPill(g, fillBrush, done);
                }
                g.FillEllipse(thumbFill, cx - thumb, midY - thumb, thumb * 2f, thumb * 2f);
                g.DrawEllipse(thumbEdge, cx - thumb, midY - thumb, thumb * 2f, thumb * 2f);

                FillRound(g, boxFill, valueBox, 3f);
                DrawRound(g, boxEdge, valueBox, 3f);
                g.DrawString(text, font, ink, valueBox, valueFmt);
            }
        }

        private static void FillRound(Graphics g, Brush brush, RectangleF box, float radius)
        {
            using (GraphicsPath path = RoundRect(box, radius))
                g.FillPath(brush, path);
        }

        private static void DrawRound(Graphics g, Pen pen, RectangleF box, float radius)
        {
            using (GraphicsPath path = RoundRect(box, radius))
                g.DrawPath(pen, path);
        }

        private static GraphicsPath RoundRect(RectangleF box, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            if (d < 1f || box.Width < d + 1f || box.Height < d + 1f)
            {
                path.AddRectangle(box);
                return path;
            }
            path.AddArc(box.X, box.Y, d, d, 180f, 90f);
            path.AddArc(box.Right - d, box.Y, d, d, 270f, 90f);
            path.AddArc(box.Right - d, box.Bottom - d, d, d, 0f, 90f);
            path.AddArc(box.X, box.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        private static void FillPill(Graphics g, Brush brush, RectangleF r)
        {
            if (r.Width <= r.Height + 0.2f)
            {
                g.FillEllipse(brush, r.X, r.Y, r.Height, r.Height);
                return;
            }
            float d = r.Height;
            using (var path = new GraphicsPath())
            {
                path.AddArc(r.X, r.Y, d, d, 90f, 180f);
                path.AddArc(r.Right - d, r.Y, d, d, 270f, 180f);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }

        private sealed class NumberBoxInput : GH_TextBoxInputBase
        {
            private readonly Action<double> _apply;
            private readonly double _min;
            private readonly double _max;

            public NumberBoxInput(Action<double> apply, double min, double max)
            {
                _apply = apply;
                _min = min;
                _max = max;
            }

            protected override void HandleTextInputAccepted(string text)
            {
                if (_apply == null) return;
                double value;
                if (!GH_Convert.ToDouble(text, out value, GH_Conversion.Both))
                {
                    if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                        !double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value))
                        return;
                }
                value = Tenth(value);
                if (value < _min) value = _min;
                if (value > _max) value = _max;
                _apply(value);
            }
        }
    }
}
