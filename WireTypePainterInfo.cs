using System;
using System.Drawing;
using System.Reflection;
using Grasshopper.Kernel;

namespace WireTypePainter
{
    public class WireTypePainterInfo : GH_AssemblyInfo
    {
        public override string Name { get { return "Wire Type Painter"; } }
        public override Bitmap Icon { get { return null; } }
        public override string Description
        {
            get { return "Цвет штатных проводов Grasshopper по типу данных и текстовые теги."; }
        }
        public override Guid Id { get { return new Guid("C7F1A9B4-2D63-4E8A-9F15-6B0E7C3D2A88"); } }
        public override string AuthorName { get { return "—"; } }
        public override string AuthorContact { get { return "—"; } }
        public override string AssemblyVersion
        {
            get
            {
                var info = GetType().Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                if (info != null && !string.IsNullOrEmpty(info.InformationalVersion))
                    return info.InformationalVersion;
                var version = GetType().Assembly.GetName().Version;
                return version == null ? "0.0.0" : version.ToString(3);
            }
        }
    }
}