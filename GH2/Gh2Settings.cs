using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace WireTypePainter
{
    /// <summary>
    /// Тот же settings.cfg, что пишет капсула Grasshopper 1.
    /// </summary>
    internal sealed class Gh2Settings
    {
        private static Gh2Settings _current;
        private static readonly object Gate = new object();
        private readonly Dictionary<string, string> _unknown = new Dictionary<string, string>();

        public static Gh2Settings Current
        {
            get
            {
                lock (Gate) { return _current ?? (_current = Load()); }
            }
        }

        public bool Enabled;
        public bool ShowTags;
        public double Width;
        public double Opacity;
        public double TagSize;
        public ShapeNumbers Shape;
        public Dictionary<string, int> Palette;

        public static readonly string[] PaletteOrder =
        {
            "Number", "Integer", "Boolean", "Text", "Point", "Vector", "Plane",
            "Curve", "Surface", "Brep", "Mesh", "Colour", "Transform", "Interval",
            "Geometry", "Other", "Field", "PointCloud", "Circle", "Arc", "Line",
            "Rectangle", "Box", "Extrusion", "MeshFace", "SubD", "ModelObject",
            "ModelLayer", "ModelAttribute", "ModelBlockInstance",             "ModelBlockDefinition",
            "Annotation", "DataPath", "Domain2D", "Complex", "Matrix", "Time", "Guid",
            "Culture", "Light", "Detail", "LonLat"
        };

        public Gh2Settings()
        {
            Shape = ShapeNumbers.Default();
            Enabled = true;
            ShowTags = false;
            Width = 1.0;
            Opacity = 0.95;
            TagSize = 8.0;
            Palette = new Dictionary<string, int>();
        }

        public int ColorFor(string category)
        {
            int argb;
            if (category != null && Palette != null && Palette.TryGetValue(category, out argb))
                return argb;
            return DefaultArgb(category);
        }

        public void Reset()
        {
            var fresh = new Gh2Settings();
            Enabled = true;
            ShowTags = fresh.ShowTags;
            Width = fresh.Width;
            Opacity = fresh.Opacity;
            TagSize = fresh.TagSize;
            Shape = ShapeNumbers.Default();
            Palette = fresh.Palette;
            ApplyWireShape();
        }

        public void Normalize()
        {
            Shape.Clamp();
            if (Width < 0.2) Width = 0.2;
            if (Width > 4.0) Width = 4.0;
            if (Opacity < 0.05) Opacity = 0.05;
            if (Opacity > 1.0) Opacity = 1.0;
            if (TagSize < 5.0) TagSize = 5.0;
            if (TagSize > 28.0) TagSize = 28.0;
        }

        public void Save()
        {
            lock (Gate)
            {
                try
                {
                    Normalize();
                    string path = FilePath;
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    var sb = new StringBuilder();
                    sb.AppendLine("Enabled=" + (Enabled ? "true" : "false"));
                    sb.AppendLine("ShowTags=" + (ShowTags ? "true" : "false"));
                    sb.AppendLine("Style=" + Shape.Style.ToString(CultureInfo.InvariantCulture));
                    sb.AppendLine("Width=" + Width.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("Opacity=" + Opacity.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("TagSize=" + TagSize.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("BezierX=" + Shape.BezierRatioX.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("BezierY=" + Shape.BezierRatioY.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("BezierLength=" + Shape.BezierLength.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("LineExtend=" + Shape.LineExtend.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("LineRadius=" + Shape.LineRadius.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("PolyExtend=" + Shape.PolylineExtend.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("PolyPitch=" + Shape.PolylineMulty.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("PolyRadius=" + Shape.PolylineRadius.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("ElecExtend=" + Shape.ElectricExtend.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("ElecPitch=" + Shape.ElectricMulty.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("ElecRadius1=" + Shape.ElectricRadius1.ToString("0.####", CultureInfo.InvariantCulture));
                    sb.AppendLine("ElecRadius2=" + Shape.ElectricRadius2.ToString("0.####", CultureInfo.InvariantCulture));
                    if (Palette != null)
                    {
                        foreach (var kv in Palette)
                            sb.AppendLine("Color." + kv.Key + "=" + kv.Value.ToString(CultureInfo.InvariantCulture));
                    }
                    foreach (var kv in _unknown)
                        sb.AppendLine(kv.Key + "=" + kv.Value);
                    File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                }
                catch { }
            }
        }

        public void ApplyWireShape()
        {
            Grasshopper2.UI.Canvas.WireShape.ShapeType = Enabled
                ? typeof(PainterWire)
                : typeof(Grasshopper2.UI.Canvas.WireShapeDefault);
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

        private static Gh2Settings Load()
        {
            var cfg = new Gh2Settings();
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
                    var shape = cfg.Shape;
                    if (key == "Enabled") cfg.Enabled = value == "true";
                    else if (key == "ShowTags") cfg.ShowTags = value == "true";
                    else if (key == "Style") shape.Style = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "Width") cfg.Width = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "Opacity") cfg.Opacity = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "TagSize") cfg.TagSize = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (key == "BezierX") shape.BezierRatioX = Parse(value);
                    else if (key == "BezierY") shape.BezierRatioY = Parse(value);
                    else if (key == "BezierLength") shape.BezierLength = Parse(value);
                    else if (key == "LineExtend") shape.LineExtend = Parse(value);
                    else if (key == "LineRadius") shape.LineRadius = Parse(value);
                    else if (key == "PolyExtend") shape.PolylineExtend = Parse(value);
                    else if (key == "PolyPitch") shape.PolylineMulty = Parse(value);
                    else if (key == "PolyRadius") shape.PolylineRadius = Parse(value);
                    else if (key == "ElecExtend") shape.ElectricExtend = Parse(value);
                    else if (key == "ElecPitch") shape.ElectricMulty = Parse(value);
                    else if (key == "ElecRadius1") shape.ElectricRadius1 = Parse(value);
                    else if (key == "ElecRadius2") shape.ElectricRadius2 = Parse(value);
                    else if (key.StartsWith("Color."))
                    {
                        string name = key.Substring(6);
                        if (name.Length > 0) cfg.Palette[name] = int.Parse(value, CultureInfo.InvariantCulture);
                    }
                    else cfg._unknown[key] = value;
                    cfg.Shape = shape;
                }
                cfg.Normalize();
            }
            catch
            {
                return new Gh2Settings();
            }
            return cfg;
        }

        private static float Parse(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        private static int DefaultArgb(string category)
        {
            switch (category)
            {
                case "Number": return unchecked((int)0xFF4FA3E3);
                case "Integer": return unchecked((int)0xFF3FBFB0);
                case "Boolean": return unchecked((int)0xFFE05C5C);
                case "Text": return unchecked((int)0xFF6FCF6F);
                case "Point": return unchecked((int)0xFFE8734F);
                case "Vector": return unchecked((int)0xFFE8A33F);
                case "Plane": return unchecked((int)0xFFD9C84F);
                case "Curve": return unchecked((int)0xFFC05CE0);
                case "Surface": return unchecked((int)0xFF8A6FE8);
                case "Brep": return unchecked((int)0xFF5CC8E0);
                case "Mesh": return unchecked((int)0xFFA08050);
                case "Colour": return unchecked((int)0xFFE05C9B);
                case "Transform": return unchecked((int)0xFF7A8FA8);
                case "Interval": return unchecked((int)0xFF9FA84F);
                case "Geometry": return unchecked((int)0xFF8C8C8C);
                case "Field": return unchecked((int)0xFF3D8B6E);
                case "PointCloud": return unchecked((int)0xFFC47A3A);
                case "Circle": return unchecked((int)0xFFB04FC0);
                case "Arc": return unchecked((int)0xFFD06AD0);
                case "Line": return unchecked((int)0xFF7A4FB0);
                case "Rectangle": return unchecked((int)0xFF5C6FE0);
                case "Box": return unchecked((int)0xFF3AA0C8);
                case "Extrusion": return unchecked((int)0xFF2E8FB0);
                case "MeshFace": return unchecked((int)0xFFC4A06A);
                case "SubD": return unchecked((int)0xFF6A8F50);
                case "ModelObject": return unchecked((int)0xFF5C6B7A);
                case "ModelLayer": return unchecked((int)0xFF3E7A5C);
                case "ModelAttribute": return unchecked((int)0xFF8A7048);
                case "ModelBlockInstance": return unchecked((int)0xFF4A6A8A);
                case "ModelBlockDefinition": return unchecked((int)0xFF2C4A68);
                case "Annotation": return unchecked((int)0xFFC45C7A);
                case "DataPath": return unchecked((int)0xFF6B8E23);
                case "Domain2D": return unchecked((int)0xFFB8860B);
                case "Complex": return unchecked((int)0xFF4F6FE0);
                case "Matrix": return unchecked((int)0xFF5A6A7A);
                case "Time": return unchecked((int)0xFFC07848);
                case "Guid": return unchecked((int)0xFF489090);
                case "Culture": return unchecked((int)0xFF9070A0);
                case "Light": return unchecked((int)0xFFE8D060);
                case "Detail": return unchecked((int)0xFF7088A0);
                case "LonLat": return unchecked((int)0xFF3AA078);
                default: return unchecked((int)0xFF7F7F7F);
            }
        }
    }
}
