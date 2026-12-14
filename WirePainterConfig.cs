using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace WireTypePainter
{
    internal sealed class WirePainterConfig
    {
        private static WirePainterConfig _current;
        private static readonly object Gate = new object();

        public static WirePainterConfig Current
        {
            get
            {
                lock (Gate) { return _current ?? (_current = Load()); }
            }
        }

        public bool Enabled { get; set; }
        public bool ShowTags { get; set; }
        public bool BlendEnds { get; set; }
        public bool UseEndColors { get; set; }
        public bool ColorsOpen { get; set; }
        public int WireStartArgb { get; set; }
        public int WireEndArgb { get; set; }
        public int Style { get; set; }
        public double Width { get; set; }
        public double Opacity { get; set; }
        public double TagSize { get; set; }
        public double TagAlong { get; set; }
        public double TagMinLength { get; set; }
        public double TagOutline { get; set; }
        public double TagFadeZoom { get; set; }
        public double BezierX { get; set; }
        public double BezierY { get; set; }
        public double BezierLength { get; set; }
        public double LineExtend { get; set; }
        public double LineRadius { get; set; }
        public double PolyExtend { get; set; }
        public double PolyPitch { get; set; }
        public double PolyRadius { get; set; }
        public double ElecExtend { get; set; }
        public double ElecPitch { get; set; }
        public double ElecRadius1 { get; set; }
        public double ElecRadius2 { get; set; }
        public Dictionary<string, int> Palette { get; set; }

        public WirePainterConfig()
        {
            ShapeNumbers defaults = ShapeNumbers.Default();
            Enabled = true;
            ShowTags = false;
            BlendEnds = true;
            UseEndColors = false;
            ColorsOpen = false;
            WireStartArgb = Color.FromArgb(255, 79, 163, 227).ToArgb();
            WireEndArgb = Color.FromArgb(255, 224, 92, 92).ToArgb();
            Style = defaults.Style;
            Width = 1.0;
            Opacity = 0.95;
            TagSize = 8.0;
            TagAlong = 0.5;
            TagMinLength = 48.0;
            TagOutline = 1.0;
            TagFadeZoom = 0.42;
            BezierX = defaults.BezierRatioX;
            BezierY = defaults.BezierRatioY;
            BezierLength = defaults.BezierLength;
            LineExtend = defaults.LineExtend;
            LineRadius = defaults.LineRadius;
            PolyExtend = defaults.PolylineExtend;
            PolyPitch = defaults.PolylineMulty;
            PolyRadius = defaults.PolylineRadius;
            ElecExtend = defaults.ElectricExtend;
            ElecPitch = defaults.ElectricMulty;
            ElecRadius1 = defaults.ElectricRadius1;
            ElecRadius2 = defaults.ElectricRadius2;
            Palette = NewPalette();
        }

        public double ShapeValue(int id)
        {
            switch (id)
            {
                case 0: return BezierX;
                case 1: return BezierY;
                case 2: return BezierLength;
                case 3: return LineExtend;
                case 4: return LineRadius;
                case 5: return PolyExtend;
                case 6: return PolyPitch;
                case 7: return PolyRadius;
                case 8: return ElecExtend;
                case 9: return ElecPitch;
                case 10: return ElecRadius1;
                default: return ElecRadius2;
            }
        }

        public void SetShapeValue(int id, double value)
        {
            switch (id)
            {
                case 0: BezierX = value; break;
                case 1: BezierY = value; break;
                case 2: BezierLength = value; break;
                case 3: LineExtend = value; break;
                case 4: LineRadius = value; break;
                case 5: PolyExtend = value; break;
                case 6: PolyPitch = value; break;
                case 7: PolyRadius = value; break;
                case 8: ElecExtend = value; break;
                case 9: ElecPitch = value; break;
                case 10: ElecRadius1 = value; break;
                default: ElecRadius2 = value; break;
            }
        }

        public ShapeNumbers Shape()
        {
            var n = new ShapeNumbers();
            n.Style = Style;
            n.BezierRatioX = (float)BezierX;
            n.BezierRatioY = (float)BezierY;
            n.BezierLength = (float)BezierLength;
            n.LineExtend = (float)LineExtend;
            n.LineRadius = (float)LineRadius;
            n.PolylineExtend = (float)PolyExtend;
            n.PolylineMulty = (float)PolyPitch;
            n.PolylineRadius = (float)PolyRadius;
            n.ElectricExtend = (float)ElecExtend;
            n.ElectricMulty = (float)ElecPitch;
            n.ElectricRadius1 = (float)ElecRadius1;
            n.ElectricRadius2 = (float)ElecRadius2;
            n.Clamp();
            return n;
        }

        public Color ColorFor(WireCategory cat)
        {
            try
            {
                int argb;
                if (Palette != null && Palette.TryGetValue(cat.ToString(), out argb))
                    return Color.FromArgb(argb);
            }
            catch { }
            return WireTypes.DefaultColor(cat);
        }

        public void SetColor(WireCategory cat, Color color)
        {
            if (Palette == null) Palette = NewPalette();
            Palette[cat.ToString()] = color.ToArgb();
        }

        public Color WireStartColor
        {
            get { return Color.FromArgb(WireStartArgb); }
            set { WireStartArgb = value.ToArgb(); }
        }

        public Color WireEndColor
        {
            get { return Color.FromArgb(WireEndArgb); }
            set { WireEndArgb = value.ToArgb(); }
        }

        public bool SamePalette(IList<Color> colors)
        {
            if (colors == null || colors.Count == 0) return true;
            for (int i = 0; i < WireTypes.Order.Length; i++)
            {
                WireCategory cat = WireTypes.Order[i];
                Color col = i < colors.Count ? colors[i] : WireTypes.DefaultColor(cat);
                if (ColorFor(cat).ToArgb() != col.ToArgb()) return false;
            }
            return true;
        }

        public void ApplyPalette(IList<Color> colors)
        {
            if (colors == null || colors.Count == 0) return;
            var map = new Dictionary<string, int>();
            for (int i = 0; i < WireTypes.Order.Length; i++)
            {
                WireCategory cat = WireTypes.Order[i];
                Color col = i < colors.Count ? colors[i] : WireTypes.DefaultColor(cat);
                map[cat.ToString()] = col.ToArgb();
            }
            Palette = map;
        }

        public void Reset()
        {
            var fresh = new WirePainterConfig();
            Enabled = fresh.Enabled;
            ShowTags = fresh.ShowTags;
            BlendEnds = fresh.BlendEnds;
            UseEndColors = fresh.UseEndColors;
            ColorsOpen = fresh.ColorsOpen;
            WireStartArgb = fresh.WireStartArgb;
            WireEndArgb = fresh.WireEndArgb;
            Style = fresh.Style;
            Width = fresh.Width;
            Opacity = fresh.Opacity;
            TagSize = fresh.TagSize;
            TagAlong = fresh.TagAlong;
            TagMinLength = fresh.TagMinLength;
            TagOutline = fresh.TagOutline;
            TagFadeZoom = fresh.TagFadeZoom;
            BezierX = fresh.BezierX;
            BezierY = fresh.BezierY;
            BezierLength = fresh.BezierLength;
            LineExtend = fresh.LineExtend;
            LineRadius = fresh.LineRadius;
            PolyExtend = fresh.PolyExtend;
            PolyPitch = fresh.PolyPitch;
            PolyRadius = fresh.PolyRadius;
            ElecExtend = fresh.ElecExtend;
            ElecPitch = fresh.ElecPitch;
            ElecRadius1 = fresh.ElecRadius1;
            ElecRadius2 = fresh.ElecRadius2;
            Palette = fresh.Palette;
        }

        public void Normalize()
        {
            ShapeNumbers shape = Shape();
            Style = shape.Style;
            BezierX = Tenth(shape.BezierRatioX);
            BezierY = Tenth(shape.BezierRatioY);
            BezierLength = Tenth(shape.BezierLength);
            LineExtend = Tenth(shape.LineExtend);
            LineRadius = Tenth(shape.LineRadius);
            PolyExtend = Tenth(shape.PolylineExtend);
            PolyPitch = Tenth(shape.PolylineMulty);
            PolyRadius = Tenth(shape.PolylineRadius);
            ElecExtend = Tenth(shape.ElectricExtend);
            ElecPitch = Tenth(shape.ElectricMulty);
            ElecRadius1 = Tenth(shape.ElectricRadius1);
            ElecRadius2 = Tenth(shape.ElectricRadius2);
            Width = Tenth(Clamp(Width, 0.2, 4.0));
            Opacity = Tenth(Clamp(Opacity, 0.1, 1.0));
            TagSize = Tenth(Clamp(TagSize, 5.0, 28.0));
            TagAlong = Tenth(Clamp(TagAlong, 0.1, 0.9));
            TagMinLength = Tenth(Clamp(TagMinLength, 0.0, 400.0));
            TagOutline = Tenth(Clamp(TagOutline, 0.0, 4.0));
            TagFadeZoom = Tenth(Clamp(TagFadeZoom, 0.1, 1.5));
            if (Palette == null || Palette.Count == 0) Palette = NewPalette();
            else
            {
                foreach (WireCategory cat in WireTypes.Order)
                {
                    if (!Palette.ContainsKey(cat.ToString()))
                        Palette[cat.ToString()] = WireTypes.DefaultColor(cat).ToArgb();
                }
            }
        }

        public void Save()
        {
            try
            {
                Normalize();
                string path = FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var sb = new StringBuilder();
                sb.AppendLine("Enabled=" + (Enabled ? "true" : "false"));
                sb.AppendLine("ShowTags=" + (ShowTags ? "true" : "false"));
                sb.AppendLine("BlendEnds=" + (BlendEnds ? "true" : "false"));
                sb.AppendLine("CustomEnds=" + (UseEndColors ? "true" : "false"));
                sb.AppendLine("ColorsOpen=" + (ColorsOpen ? "true" : "false"));
                sb.AppendLine("WireStart=" + WireStartArgb.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("WireEnd=" + WireEndArgb.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Style=" + Style.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Width=" + Width.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("Opacity=" + Opacity.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("TagSize=" + TagSize.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("TagAlong=" + TagAlong.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("TagMinLength=" + TagMinLength.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("TagOutline=" + TagOutline.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("TagFadeZoom=" + TagFadeZoom.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("BezierX=" + BezierX.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("BezierY=" + BezierY.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("BezierLength=" + BezierLength.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("LineExtend=" + LineExtend.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("LineRadius=" + LineRadius.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("PolyExtend=" + PolyExtend.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("PolyPitch=" + PolyPitch.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("PolyRadius=" + PolyRadius.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("ElecExtend=" + ElecExtend.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("ElecPitch=" + ElecPitch.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("ElecRadius1=" + ElecRadius1.ToString("0.####", CultureInfo.InvariantCulture));
                sb.AppendLine("ElecRadius2=" + ElecRadius2.ToString("0.####", CultureInfo.InvariantCulture));
                if (Palette != null)
                {
                    foreach (var kv in Palette)
                        sb.AppendLine("Color." + kv.Key + "=" + kv.Value.ToString(CultureInfo.InvariantCulture));
                }
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        private static Dictionary<string, int> NewPalette()
        {
            var d = new Dictionary<string, int>();
            foreach (WireCategory cat in WireTypes.Order)
                d[cat.ToString()] = WireTypes.DefaultColor(cat).ToArgb();
            return d;
        }

        private static double Parse(string value)
        {
            return double.Parse(value, CultureInfo.InvariantCulture);
        }

        private static double Clamp(double v, double lo, double hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private static double Tenth(double v)
        {
            return Math.Round(v * 10.0, MidpointRounding.AwayFromZero) / 10.0;
        }

        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "WireTypePainter");
                return Path.Combine(dir, "settings.cfg");
            }
        }

        private static WirePainterConfig Load()
        {
            var cfg = new WirePainterConfig();
            try
            {
                if (!File.Exists(FilePath)) return cfg;
                foreach (string raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    int eq = raw.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = raw.Substring(0, eq).Trim();
                    string value = raw.Substring(eq + 1).Trim();
                    if (key == "Enabled") cfg.Enabled = value == "true";
                    else if (key == "ShowTags") cfg.ShowTags = value == "true";
                    else if (key == "BlendEnds") cfg.BlendEnds = value == "true";
                    else if (key == "CustomEnds") cfg.UseEndColors = value == "true";
                    else if (key == "ColorsOpen") cfg.ColorsOpen = value == "true";
                    else if (key == "WireStart") cfg.WireStartArgb = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "WireEnd") cfg.WireEndArgb = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "Style") cfg.Style = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "Width") cfg.Width = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "Opacity") cfg.Opacity = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "TagSize") cfg.TagSize = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "TagAlong") cfg.TagAlong = Parse(value);
                    else if (key == "TagMinLength") cfg.TagMinLength = Parse(value);
                    else if (key == "TagOutline") cfg.TagOutline = Parse(value);
                    else if (key == "TagFadeZoom") cfg.TagFadeZoom = Parse(value);
                    else if (key == "BezierX") cfg.BezierX = Parse(value);
                    else if (key == "BezierY") cfg.BezierY = Parse(value);
                    else if (key == "BezierLength") cfg.BezierLength = Parse(value);
                    else if (key == "LineExtend") cfg.LineExtend = Parse(value);
                    else if (key == "LineRadius") cfg.LineRadius = Parse(value);
                    else if (key == "PolyExtend") cfg.PolyExtend = Parse(value);
                    else if (key == "PolyPitch") cfg.PolyPitch = Parse(value);
                    else if (key == "PolyRadius") cfg.PolyRadius = Parse(value);
                    else if (key == "ElecExtend") cfg.ElecExtend = Parse(value);
                    else if (key == "ElecPitch") cfg.ElecPitch = Parse(value);
                    else if (key == "ElecRadius1") cfg.ElecRadius1 = Parse(value);
                    else if (key == "ElecRadius2") cfg.ElecRadius2 = Parse(value);
                    else if (key.StartsWith("Color."))
                    {
                        string name = key.Substring(6);
                        if (name.Length == 0) continue;
                        if (cfg.Palette == null) cfg.Palette = NewPalette();
                        cfg.Palette[name] = int.Parse(value, CultureInfo.InvariantCulture);
                    }
                }
                cfg.Normalize();
            }
            catch
            {
                return new WirePainterConfig();
            }
            return cfg;
        }
    }
}
