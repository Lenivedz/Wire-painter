using System;
using Grasshopper2.Doc;
using Grasshopper2.Doc.Migration;
using Grasshopper2.Interop;

namespace WireTypePainter
{
    public sealed class PainterMigration : IMigrateComponent
    {
        public Guid Grasshopper1Id
        {
            get { return new Guid("5B2D9C1E-8F4A-4C21-9E77-3A6B1D0F8C41"); }
        }

        public IDocumentObject Migrate(IGH_Component component)
        {
            return new PainterComponent();
        }
    }
}
