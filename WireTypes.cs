using System;
using System.Collections.Generic;
using System.Drawing;
using Grasshopper.Kernel;
using Grasshopper.Kernel.Types;

namespace WireTypePainter
{
    public enum WireCategory
    {
        Number = 0, Integer, Boolean, Text, Point, Vector, Plane,
        Curve, Surface, Brep, Mesh, Colour, Transform, Interval, Geometry, Other,
        Field, PointCloud, Circle, Arc, Line, Rectangle,
        Box, Extrusion, MeshFace, SubD,
        ModelObject, ModelLayer, ModelAttribute, ModelBlockInstance, ModelBlockDefinition,
        Annotation, DataPath, Domain2D,
        Complex, Matrix, Time, Guid, Culture, Light, Detail, LonLat
    }

    internal enum WireStructure
    {
        Empty = 0,
        Item = 1,
        List = 2,
        Tree = 3
    }

    internal sealed class WireInfo
    {
        public WireStructure Structure;
        public WireCategory Primary;
        public List<WireCategory> Mix;
        public List<int> MixWeights;

        public bool IsMixed { get { return Mix != null && Mix.Count > 1; } }
    }

    public static class WireTypes
    {
        public const string PaletteOrder =
            "Number, Integer, Boolean, Text, Point, Vector, Plane, Curve, Surface, Brep, Mesh, Colour, " +
            "Transform, Interval, Geometry, Other, Field, PointCloud, Circle, Arc, Line, Rectangle, Box, " +
            "Extrusion, MeshFace, SubD, ModelObject, ModelLayer, ModelAttribute, ModelBlockInstance, " +
            "ModelBlockDefinition, Annotation, DataPath, Domain2D, Complex, Matrix, Time, Guid, " +
            "Culture, Light, Detail, LonLat";

        public static readonly WireCategory[] Order = (WireCategory[])Enum.GetValues(typeof(WireCategory));

        public static readonly Color[] DefaultPalette =
        {
            Color.FromArgb(0x4F, 0xA3, 0xE3), // Number
            Color.FromArgb(0x3F, 0xBF, 0xB0), // Integer
            Color.FromArgb(0xE0, 0x5C, 0x5C), // Boolean
            Color.FromArgb(0x6F, 0xCF, 0x6F), // Text
            Color.FromArgb(0xE8, 0x73, 0x4F), // Point
            Color.FromArgb(0xE8, 0xA3, 0x3F), // Vector
            Color.FromArgb(0xD9, 0xC8, 0x4F), // Plane
            Color.FromArgb(0xC0, 0x5C, 0xE0), // Curve
            Color.FromArgb(0x8A, 0x6F, 0xE8), // Surface
            Color.FromArgb(0x5C, 0xC8, 0xE0), // Brep
            Color.FromArgb(0xA0, 0x80, 0x50), // Mesh
            Color.FromArgb(0xE0, 0x5C, 0x9B), // Colour
            Color.FromArgb(0x7A, 0x8F, 0xA8), // Transform
            Color.FromArgb(0x9F, 0xA8, 0x4F), // Interval
            Color.FromArgb(0x8C, 0x8C, 0x8C), // Geometry
            Color.FromArgb(0x7F, 0x7F, 0x7F), // Other
            Color.FromArgb(0x3D, 0x8B, 0x6E), // Field
            Color.FromArgb(0xC4, 0x7A, 0x3A), // PointCloud
            Color.FromArgb(0xB0, 0x4F, 0xC0), // Circle
            Color.FromArgb(0xD0, 0x6A, 0xD0), // Arc
            Color.FromArgb(0x7A, 0x4F, 0xB0), // Line
            Color.FromArgb(0x5C, 0x6F, 0xE0), // Rectangle
            Color.FromArgb(0x3A, 0xA0, 0xC8), // Box
            Color.FromArgb(0x2E, 0x8F, 0xB0), // Extrusion
            Color.FromArgb(0xC4, 0xA0, 0x6A), // MeshFace
            Color.FromArgb(0x6A, 0x8F, 0x50), // SubD
            Color.FromArgb(0x5C, 0x6B, 0x7A), // ModelObject
            Color.FromArgb(0x3E, 0x7A, 0x5C), // ModelLayer
            Color.FromArgb(0x8A, 0x70, 0x48), // ModelAttribute
            Color.FromArgb(0x4A, 0x6A, 0x8A), // ModelBlockInstance
            Color.FromArgb(0x2C, 0x4A, 0x68), // ModelBlockDefinition
            Color.FromArgb(0xC4, 0x5C, 0x7A), // Annotation
            Color.FromArgb(0x6B, 0x8E, 0x23), // DataPath
            Color.FromArgb(0xB8, 0x86, 0x0B), // Domain2D
            Color.FromArgb(0x4F, 0x6F, 0xE0), // Complex
            Color.FromArgb(0x5A, 0x6A, 0x7A), // Matrix
            Color.FromArgb(0xC0, 0x78, 0x48), // Time
            Color.FromArgb(0x48, 0x90, 0x90), // Guid
            Color.FromArgb(0x90, 0x70, 0xA0), // Culture
            Color.FromArgb(0xE8, 0xD0, 0x60), // Light
            Color.FromArgb(0x70, 0x88, 0xA0), // Detail
            Color.FromArgb(0x3A, 0xA0, 0x78)  // LonLat
        };

        private static readonly string[] Labels =
        {
            "Number", "Integer", "Boolean", "Text", "Point", "Vector", "Plane",
            "Curve", "Surface", "Brep", "Mesh", "Colour", "Transform", "Interval", "Geometry", "Other",
            "Field", "Point Cloud", "Circle", "Arc", "Line", "Rectangle",
            "Box", "Extrusion", "Mesh Face", "SubD",
            "Model Object", "Layer", "Attribute", "Block", "Block Def", "Annotation",
            "Data Path", "Domain 2D",
            "Complex", "Matrix", "Time", "Guid", "Culture", "Light", "Detail", "Lon/Lat"
        };

        public static Color DefaultColor(WireCategory c)
        {
            int i = (int)c;
            return (i >= 0 && i < DefaultPalette.Length) ? DefaultPalette[i] : Color.Gray;
        }

        public static string Label(WireCategory c)
        {
            int i = (int)c;
            return (i >= 0 && i < Labels.Length) ? Labels[i] : c.ToString();
        }

        internal static string TagText(WireInfo info)
        {
            if (info == null) return "Other";
            if (info.Structure == WireStructure.Empty) return "Empty";
            if (!info.IsMixed) return Label(info.Primary);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < info.Mix.Count; i++)
            {
                if (i > 0) sb.Append("; ");
                sb.Append(Label(info.Mix[i]));
            }
            return sb.ToString();
        }

        internal static WireInfo Inspect(IGH_Param param)
        {
            var info = new WireInfo();
            info.Primary = WireCategory.Other;
            info.Structure = WireStructure.Item;
            if (param == null) return info;

            WireCategory declared = FromName(param.TypeName);

            try
            {
                var data = param.VolatileData;
                if (data == null || data.IsEmpty || data.DataCount <= 0)
                {
                    info.Structure = WireStructure.Empty;
                    info.Primary = declared;
                    return info;
                }

                if (data.PathCount > 1) info.Structure = WireStructure.Tree;
                else if (data.DataCount <= 1) info.Structure = WireStructure.Item;
                else info.Structure = WireStructure.List;

                var counts = new Dictionary<WireCategory, int>();
                int seen = 0;
                foreach (var goo in data.AllData(true))
                {
                    if (goo == null) continue;
                    WireCategory cat = ClassifyGoo(goo, declared);
                    int n;
                    counts.TryGetValue(cat, out n);
                    counts[cat] = n + 1;
                    seen++;
                    if (seen >= 48) break;
                }

                if (counts.Count == 0)
                {
                    info.Primary = declared;
                    return info;
                }

                var ranked = new List<KeyValuePair<WireCategory, int>>(counts);
                ranked.Sort(delegate (KeyValuePair<WireCategory, int> a, KeyValuePair<WireCategory, int> b)
                {
                    return b.Value.CompareTo(a.Value);
                });
                info.Primary = ranked[0].Key;
                if (ranked.Count > 1)
                {
                    info.Mix = new List<WireCategory>();
                    info.MixWeights = new List<int>();
                    int limit = ranked.Count < 6 ? ranked.Count : 6;
                    for (int i = 0; i < limit; i++)
                    {
                        info.Mix.Add(ranked[i].Key);
                        info.MixWeights.Add(ranked[i].Value);
                    }
                }
            }
            catch
            {
                info.Primary = declared;
            }

            return info;
        }

        private static WireCategory ClassifyGoo(IGH_Goo goo, WireCategory declared)
        {
            WireCategory byTypeName = FromName(goo.TypeName);
            if (byTypeName != WireCategory.Other) return byTypeName;

            try
            {
                Type t = goo.GetType();
                WireCategory byClass = FromName(t.Name);
                if (byClass == WireCategory.Other) byClass = FromName(t.FullName);
                if (byClass != WireCategory.Other) return byClass;
            }
            catch { }

            if (declared != WireCategory.Other && declared != WireCategory.Geometry)
                return declared;
            return WireCategory.Other;
        }

        public static WireCategory FromName(string name)
        {
            if (string.IsNullOrEmpty(name)) return WireCategory.Other;
            string n = name.ToLowerInvariant();

            if (n.Contains("meshingparameter") || n.Contains("meshing parameter"))
                return WireCategory.Other;
            if (n.Contains("complex"))
                return WireCategory.Complex;
            if (n.Contains("culture"))
                return WireCategory.Culture;
            if (n.Contains("guid"))
                return WireCategory.Guid;
            if (n.Contains("lonlat") || n.Contains("lon/lat") || n.Contains("geographic"))
                return WireCategory.LonLat;
            if (n.Contains("detailview") || n.Contains("detail view") || n.Contains("gh_detail"))
                return WireCategory.Detail;
            if (n.Contains("gh_light") || n == "light" || n.EndsWith(" light"))
                return WireCategory.Light;
            if (n.Contains("gh_time") || n == "time" || n.Contains("datetime") || n == "date")
                return WireCategory.Time;
            if (n.Contains("instancereference") || n.Contains("instance reference"))
                return WireCategory.ModelBlockInstance;
            if (n.Contains("blockdefinition") || (n.Contains("block") && n.Contains("definition")))
                return WireCategory.ModelBlockDefinition;
            if (n.Contains("blockinstance") || n.Contains("modelblockinstance") ||
                (n.Contains("instance") && n.Contains("block")) ||
                (n.Contains("block") && !n.Contains("definition")))
                return WireCategory.ModelBlockInstance;
            if (n.Contains("modellayer") || n.Contains("model layer") ||
                (n.Contains("layer") && n.Contains("model")))
                return WireCategory.ModelLayer;
            if (n.Contains("attribute key") || n.Contains("attributekey") ||
                n.Contains("modelattribute") || n.Contains("model attribute"))
                return WireCategory.ModelAttribute;
            if (n.Contains("modelobject") || n.Contains("model object") ||
                (n.Contains("content") && n.Contains("model")))
                return WireCategory.ModelObject;
            if (n.Contains("dimension") || n.Contains("hatch") || n.Contains("leader") ||
                n.Contains("annotation") || n.Contains("text dot") || n.Contains("textdot") ||
                n.Contains("text entity") || n.Contains("text3d") || n.Contains("centermark"))
                return WireCategory.Annotation;

            if (n.Contains("integer") || n.Contains("gh_integer") || n == "int32" || n == "int64")
                return WireCategory.Integer;
            if (n.Contains("number") || n.Contains("double") || n.Contains("decimal") ||
                n.Contains("float") || n.Contains("gh_number") || n == "single")
                return WireCategory.Number;
            if (n.Contains("boolean") || n.Contains("bool") || n.Contains("gh_boolean"))
                return WireCategory.Boolean;
            if (n.Contains("colour") || n.Contains("color") || n.Contains("gh_colour"))
                return WireCategory.Colour;
            if (n.Contains("gh_string") || n.Contains("text") || n.Contains("string") ||
                n == "char" || n.Contains("char "))
                return WireCategory.Text;
            if (n.Contains("data path") || n.Contains("datapath") || n.Contains("gh_path") ||
                n == "gh_path" || (n.Contains("path") && !n.Contains("file") && !n.Contains("curve")))
                return WireCategory.DataPath;
            if (n.Contains("domain²") || n.Contains("domain 2d") || n.Contains("domain2d") ||
                n.Contains("uv domain") || n.Contains("uvdomain") || n.Contains("interval2d") ||
                n.Contains("gh_interval2d") || n.Contains("domain2"))
                return WireCategory.Domain2D;
            if (n.Contains("interval") || n.Contains("domain") || n.Contains("gh_interval"))
                return WireCategory.Interval;
            if (n.Contains("matrix"))
                return WireCategory.Matrix;
            if (n.Contains("transform") || n.Contains("gh_transform"))
                return WireCategory.Transform;
            if (n.Contains("plane") || n.Contains("frame") || n.Contains("gh_plane"))
                return WireCategory.Plane;
            if (n.Contains("field") || n.Contains("gh_field"))
                return WireCategory.Field;
            if (n.Contains("vector") || n.Contains("gh_vector"))
                return WireCategory.Vector;
            if (n.Contains("pointcloud") || n.Contains("point cloud") || n.Contains("gh_pointcloud"))
                return WireCategory.PointCloud;
            if (n.Contains("point") || n.Contains("gh_point"))
                return WireCategory.Point;

            if (n.Contains("meshface") || n.Contains("mesh face") || n.Contains("gh_meshface"))
                return WireCategory.MeshFace;
            if (n.Contains("mesh") || n.Contains("gh_mesh"))
                return WireCategory.Mesh;
            if (n.Contains("subd") || n.Contains("gh_subd"))
                return WireCategory.SubD;
            if (n.Contains("extrusion") || n.Contains("gh_extrusion"))
                return WireCategory.Extrusion;
            if (n.Contains("box") || n.Contains("gh_box"))
                return WireCategory.Box;
            if (n.Contains("brep") || n.Contains("gh_brep"))
                return WireCategory.Brep;
            if (n.Contains("surface") || n.Contains("gh_surface"))
                return WireCategory.Surface;

            if (n.Contains("circular arc") || n.Contains("circulararc") ||
                n.Contains("gh_arc") || (n.Contains("arc") && !n.Contains("search")))
                return WireCategory.Arc;
            if (n.Contains("circle") || n.Contains("gh_circle"))
                return WireCategory.Circle;
            if (n.Contains("rectangle") || n.Contains("gh_rectangle"))
                return WireCategory.Rectangle;
            if (n.Contains("polyline") || n.Contains("gh_curve"))
                return WireCategory.Curve;
            if (n.Contains("gh_line") || n == "line" || n.EndsWith(".line") ||
                (n.Contains("line") && !n.Contains("polyline") && !n.Contains("spline")))
                return WireCategory.Line;
            if (n.Contains("curve"))
                return WireCategory.Curve;
            if (n.Contains("geometry") || n.Contains("gh_geometricgoo"))
                return WireCategory.Geometry;

            return WireCategory.Other;
        }

        internal static string[] TypeLegend(WirePainterConfig cfg)
        {
            var lines = new string[Order.Length];
            for (int i = 0; i < Order.Length; i++)
            {
                WireCategory cat = Order[i];
                Color c = cfg != null ? cfg.ColorFor(cat) : DefaultColor(cat);
                lines[i] = i.ToString("00") + " " + Label(cat) + "  #" +
                           (c.ToArgb() & 0xFFFFFF).ToString("X6") + "  A=" + c.A;
            }
            return lines;
        }
    }
}
