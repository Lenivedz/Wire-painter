using Grasshopper2.Framework;

[assembly: System.Runtime.InteropServices.Guid("A1C4E8B2-7D55-4F19-9C30-6E2B8A1D4F77")]

namespace WireTypePainter
{
    public sealed class PainterPlugin : Plugin
    {
        public PainterPlugin()
        {
            Gh2Settings.Current.ApplyWireShape();
        }
    }
}
