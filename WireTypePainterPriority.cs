using Grasshopper;
using Grasshopper.Kernel;
using Rhino;

namespace WireTypePainter
{
    public class WireTypePainterPriority : GH_AssemblyPriority
    {
        public override GH_LoadingInstruction PriorityLoad()
        {
            try
            {
                Instances.CanvasCreated += WireCanvasPainter.OnCanvasCreated;
                Instances.CanvasDestroyed += WireCanvasPainter.OnCanvasDestroyed;
                WireCanvasPainter.Start();
            }
            catch (System.Exception ex)
            {
                try { RhinoApp.WriteLine("Wire Type Painter failed to start: " + ex.Message); }
                catch { }
            }

            return GH_LoadingInstruction.Proceed;
        }
    }
}