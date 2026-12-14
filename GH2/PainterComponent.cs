using Grasshopper2.Components;
using Grasshopper2.Data;
using Grasshopper2.Parameters;
using Grasshopper2.Types.Colour;
using Grasshopper2.UI;
using GrasshopperIO;

namespace WireTypePainter
{
    [IoId("6C8E1A20-4B77-4D5E-9F12-8A3C5D7E1B04")]
    public sealed class PainterComponent : Component
    {
        public PainterComponent()
            : base(new Nomen(
                "Wire Type Painter",
                "Цвет и теги проводов. Форма — стили WiresRenderer.",
                "Canvas",
                "Display",
                0,
                Rank.Normal,
                "Wire Type Painter"))
        { }

        public PainterComponent(IReader reader) : base(reader) { }

        protected override void AddInputs(InputAdder inputs)
        {
            inputs.AddColour(
                "Palette",
                "P",
                "Необязательно. Цвета по порядку типов.",
                Access.Twig,
                Requirement.MayBeMissing);
        }

        protected override void AddOutputs(OutputAdder outputs) { }

        protected override Grasshopper2.Doc.IAttributes CreateAttributes()
        {
            return new PainterCapsule(this);
        }

        protected override void Process(IDataAccess access)
        {
            Twig<Colour> twig;
            if (!access.GetTwig(0, out twig) || twig == null) return;
            var cfg = Gh2Settings.Current;
            if (cfg.Palette == null) cfg.Palette = new System.Collections.Generic.Dictionary<string, int>();
            int count = twig.ItemCount;
            bool changed = false;
            for (int i = 0; i < count && i < Gh2Settings.PaletteOrder.Length; i++)
            {
                Colour color = twig[i].Item;
                int argb = Argb(color);
                string key = Gh2Settings.PaletteOrder[i];
                int old;
                if (!cfg.Palette.TryGetValue(key, out old) || old != argb)
                {
                    cfg.Palette[key] = argb;
                    changed = true;
                }
            }
            if (!changed) return;
            cfg.Normalize();
            cfg.Save();
        }

        private static int Argb(Colour color)
        {
            var eto = color.ToEto();
            return (eto.Ab << 24) | (eto.Rb << 16) | (eto.Gb << 8) | eto.Bb;
        }
    }
}
