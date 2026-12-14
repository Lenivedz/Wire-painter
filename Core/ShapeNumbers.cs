namespace WireTypePainter
{
    /// <summary>
    /// Числа формы провода. Те же диапазоны и значения по умолчанию, что у WiresRenderer.
    /// </summary>
    internal struct ShapeNumbers
    {
        public int Style;
        public float BezierRatioX;
        public float BezierRatioY;
        public float BezierLength;
        public float LineExtend;
        public float LineRadius;
        public float PolylineExtend;
        public float PolylineMulty;
        public float PolylineRadius;
        public float ElectricExtend;
        public float ElectricMulty;
        public float ElectricRadius1;
        public float ElectricRadius2;

        public static ShapeNumbers Default()
        {
            var n = new ShapeNumbers();
            n.Style = 4;
            n.BezierRatioX = 0.5f;
            n.BezierRatioY = 0.75f;
            n.BezierLength = 100f;
            n.LineExtend = 3f;
            n.LineRadius = 8f;
            n.PolylineExtend = 3f;
            n.PolylineMulty = 0.3f;
            n.PolylineRadius = 12f;
            n.ElectricExtend = 5f;
            n.ElectricMulty = 1f;
            n.ElectricRadius1 = 100f;
            n.ElectricRadius2 = 12f;
            return n;
        }

        public static int NormalizeStyle(int style)
        {
            if (style == 1) return 0;
            if (style == 3) return 2;
            if (style == 2 || style == 4) return style;
            if (style > 4) return 4;
            return 0;
        }

        public static int StyleFromMenu(int index)
        {
            if (index == 1) return 2;
            if (index >= 2) return 4;
            return 0;
        }

        public static int MenuIndex(int style)
        {
            style = NormalizeStyle(style);
            if (style == 2) return 1;
            if (style == 4) return 2;
            return 0;
        }

        public void Clamp()
        {
            Style = NormalizeStyle(Style);
            BezierRatioX = Clamp(BezierRatioX, 0f, 1f);
            BezierRatioY = Clamp(BezierRatioY, 0f, 1f);
            BezierLength = Clamp(BezierLength, 0f, 500f);
            LineExtend = Clamp(LineExtend, 0f, 100f);
            LineRadius = Clamp(LineRadius, 0f, 100f);
            PolylineExtend = Clamp(PolylineExtend, 0f, 100f);
            PolylineMulty = Clamp(PolylineMulty, 0f, 1f);
            PolylineRadius = Clamp(PolylineRadius, 0f, 100f);
            ElectricExtend = Clamp(ElectricExtend, 0f, 100f);
            ElectricMulty = Clamp(ElectricMulty, 0f, 1f);
            ElectricRadius1 = Clamp(ElectricRadius1, 0f, 1000f);
            ElectricRadius2 = Clamp(ElectricRadius2, 0f, 100f);
        }

        private static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
