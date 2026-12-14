using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using Grasshopper.Kernel;

namespace WireTypePainter
{
    public class WireTypePainterComponent : GH_Component
    {
        public WireTypePainterComponent()
            : base("Wire Type Painter", "WirePaint",
                   "Цвет и теги проводов. Форма — WiresRenderer, item/list/tree, faint и hidden остаются как в Grasshopper.",
                   "Canvas", "Display")
        { }

        public override Guid ComponentGuid
        {
            get { return new Guid("5B2D9C1E-8F4A-4C21-9E77-3A6B1D0F8C41"); }
        }

        public override void CreateAttributes()
        {
            m_attributes = new WirePainterAttributes(this);
        }

        private static Bitmap _icon;

        protected override Bitmap Icon
        {
            get
            {
                if (_icon != null) return _icon;
                var bmp = new Bitmap(24, 24);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (var pen = new Pen(Color.FromArgb(79, 163, 227), 2.4f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawBezier(pen, 2, 17, 8, 3, 15, 21, 22, 7);
                    }
                    using (var pen = new Pen(Color.FromArgb(224, 92, 92), 2.4f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        g.DrawBezier(pen, 2, 8, 9, 20, 16, 4, 22, 16);
                    }
                }
                _icon = bmp;
                return _icon;
            }
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddColourParameter("Palette", "P",
                "Необязательно. Цвета по порядку типов: " + WireTypes.PaletteOrder +
                ". Альфа цвета задаёт прозрачность провода этого типа.",
                GH_ParamAccess.list);
            pManager[0].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            var palette = new List<Color>();
            DA.GetDataList(0, palette);
            var cfg = WirePainterConfig.Current;
            if (palette.Count > 0 && !cfg.SamePalette(palette))
            {
                cfg.ApplyPalette(palette);
                cfg.Normalize();
                cfg.Save();
                try { Grasshopper.Instances.RedrawCanvas(); } catch { }
            }
        }
    }
}
