using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using Grasshopper.GUI;
using Grasshopper.GUI.Canvas;
using Grasshopper.GUI.Theme;

namespace WireTypePainter
{
    /// <summary>
    /// Прячет штатные провода Grasshopper, включая Faint:
    /// пустой clip на время native paint + прозрачные цвета темы/GH_Skin.
    /// </summary>
    internal static class WireSkinOverride
    {
        // wire_new не трогаем — иначе пропадает стрелка нового провода.
        private static readonly string[] Names =
        {
            "wire_default", "wire_empty", "wire_selected_a", "wire_selected_b",
            "wire_faint"
        };

        private static FieldInfo[] _fields;
        private static Color[] _savedSkin;
        private static Color _savedDefault;
        private static Color _savedEmpty;
        private static Color _savedSel0;
        private static Color _savedSel1;
        private static bool _themeSaved;
        private static Region _savedClip;
        private static bool _clipActive;
        private static bool _colorsActive;
        private static bool _rubberShown;

        /// <summary>Цвета на момент скрытия штатной отрисовки. В это время сами поля GH_Skin прозрачные.</summary>
        public static Color SelectedA { get { return _selA; } }
        public static Color SelectedB { get { return _selB; } }
        public static Color Empty { get { return _empty; } }
        private static Color _selA = Color.FromArgb(125, 190, 70);
        private static Color _selB = Color.FromArgb(70, 145, 210);
        private static Color _empty = Color.FromArgb(180, 90, 90);

        /// <summary>
        /// Вернуть штатные цвета до отрисовки Grasshopper.
        /// Иначе выключение ноды оставляет прозрачные цвета и провода пропадают.
        /// </summary>
        public static void ShowNative(GH_Canvas canvas)
        {
            RestoreClip(canvas);
            RestoreColors();
            EnsureOpaqueSkin();
        }

        public static void BeginHideNative(GH_Canvas canvas)
        {
            BeginHideNative(canvas, false);
        }

        public static void BeginHideNative(GH_Canvas canvas, bool keepClip)
        {
            if (canvas == null) return;
            if (!_colorsActive) HideColors();
            if (keepClip) return;

            try
            {
                Graphics g = canvas.Graphics;
                if (g == null) return;
                if (!_clipActive)
                {
                    try { _savedClip = g.Clip != null ? g.Clip.Clone() : null; }
                    catch { _savedClip = null; }
                }
                g.SetClip(Rectangle.Empty);
                _clipActive = true;
            }
            catch { }
        }

        /// <summary>Вернуть clip до своей отрисовки, цвета пока оставить прозрачными.</summary>
        public static void RestoreClip(GH_Canvas canvas)
        {
            if (!_clipActive) return;
            try
            {
                Graphics g = canvas != null ? canvas.Graphics : null;
                if (g != null)
                {
                    if (_savedClip != null)
                    {
                        try { g.Clip = _savedClip; }
                        catch { try { g.ResetClip(); } catch { } }
                    }
                    else
                    {
                        try { g.ResetClip(); } catch { }
                    }
                }
            }
            catch { }
            finally
            {
                if (_savedClip != null)
                {
                    try { _savedClip.Dispose(); } catch { }
                    _savedClip = null;
                }
                _clipActive = false;
            }
        }

        public static void EndHideNative()
        {
            RestoreColors();
        }

        /// <summary>
        /// Резинка новой связи читает GH_Skin уже после прохода проводов.
        /// На это время вернуть видимые цвета, не записывая их как постоянные.
        /// </summary>
        public static void RevealRubberColors()
        {
            if (!_colorsActive) return;
            _rubberShown = true;
            try { GH_Skin.wire_default = ForceRgb(Saved("wire_default"), Color.FromArgb(30, 30, 30)); } catch { }
            try { GH_Skin.wire_empty = ForceRgb(Saved("wire_empty"), Color.FromArgb(180, 90, 90)); } catch { }
            try { GH_Skin.wire_selected_a = ForceRgb(SelectedA, Color.FromArgb(125, 190, 70)); } catch { }
            try { GH_Skin.wire_selected_b = ForceRgb(SelectedB, Color.FromArgb(70, 145, 210)); } catch { }
        }

        private static Color Saved(string name)
        {
            if (_fields == null || _savedSkin == null) return Color.Empty;
            for (int i = 0; i < _fields.Length && i < _savedSkin.Length; i++)
            {
                if (_fields[i].Name == name) return _savedSkin[i];
            }
            return Color.Empty;
        }

        private static bool IsRubberField(string name)
        {
            return name == "wire_default" || name == "wire_empty"
                || name == "wire_selected_a" || name == "wire_selected_b";
        }

        private static Color ForceRgb(Color color, Color fallback)
        {
            if (color.A < 8) color = fallback;
            return Color.FromArgb(255, color.R, color.G, color.B);
        }

        private static void HideColors()
        {
            EnsureFields();
            try { Remember(GH_Skin.wire_selected_a, ref _selA); } catch { }
            try { Remember(GH_Skin.wire_selected_b, ref _selB); } catch { }
            try { Remember(GH_Skin.wire_empty, ref _empty); } catch { }
            var clear = Color.FromArgb(0, 0, 0, 0);

            if (_fields != null && _fields.Length > 0)
            {
                if (_savedSkin == null || _savedSkin.Length != _fields.Length)
                    _savedSkin = new Color[_fields.Length];
                for (int i = 0; i < _fields.Length; i++)
                {
                    try
                    {
                        var current = (Color)_fields[i].GetValue(null);
                        bool keepSaved = _rubberShown && IsRubberField(_fields[i].Name);
                        if (current.A > 0 && !keepSaved) _savedSkin[i] = current;
                        else if (_savedSkin[i].A == 0) _savedSkin[i] = Fallback(_fields[i].Name);
                    }
                    catch { if (_savedSkin[i].A == 0) _savedSkin[i] = Fallback(_fields[i].Name); }
                    try { _fields[i].SetValue(null, clear); }
                    catch { }
                }
            }

            try
            {
                GH_WireSettings wires = GH_Theme.DefaultTheme != null ? GH_Theme.DefaultTheme.Wires : null;
                if (wires != null)
                {
                    Remember(wires.DefaultColour, ref _savedDefault);
                    Remember(wires.EmptyColour, ref _savedEmpty);
                    Remember(wires.SelectedColour0, ref _savedSel0);
                    Remember(wires.SelectedColour1, ref _savedSel1);
                    if (_savedDefault.A == 0) _savedDefault = Color.Black;
                    if (_savedEmpty.A == 0) _savedEmpty = Color.FromArgb(180, 90, 90);
                    if (_savedSel0.A == 0) _savedSel0 = Color.FromArgb(125, 190, 70);
                    if (_savedSel1.A == 0) _savedSel1 = Color.FromArgb(70, 145, 210);
                    wires.DefaultColour = clear;
                    wires.EmptyColour = clear;
                    wires.SelectedColour0 = clear;
                    wires.SelectedColour1 = clear;
                    _themeSaved = true;
                }
            }
            catch { _themeSaved = false; }

            _colorsActive = true;
            _rubberShown = false;
        }

        private static void RestoreColors()
        {
            if (!_colorsActive) return;

            if (_savedSkin != null && _fields != null)
            {
                for (int i = 0; i < _fields.Length; i++)
                {
                    try { _fields[i].SetValue(null, _savedSkin[i]); }
                    catch { }
                }
            }

            if (_themeSaved)
            {
                try
                {
                    GH_WireSettings wires = GH_Theme.DefaultTheme != null ? GH_Theme.DefaultTheme.Wires : null;
                    if (wires != null)
                    {
                        wires.DefaultColour = _savedDefault;
                        wires.EmptyColour = _savedEmpty;
                        wires.SelectedColour0 = _savedSel0;
                        wires.SelectedColour1 = _savedSel1;
                    }
                }
                catch { }
                _themeSaved = false;
            }

            _colorsActive = false;
        }

        private static void Remember(Color current, ref Color slot)
        {
            if (current.A > 0) slot = current;
        }

        private static Color Fallback(string name)
        {
            if (name == null) return Color.Black;
            if (name.IndexOf("empty", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return Color.FromArgb(180, 90, 90);
            if (name.IndexOf("selected_a", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return Color.FromArgb(125, 190, 70);
            if (name.IndexOf("selected_b", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return Color.FromArgb(70, 145, 210);
            if (name.IndexOf("faint", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return Color.FromArgb(80, 0, 0, 0);
            if (name.IndexOf("new", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return Color.FromArgb(40, 180, 40);
            return Color.Black;
        }

        private static void EnsureOpaqueSkin()
        {
            EnsureFields();
            if (_fields != null)
            {
                for (int i = 0; i < _fields.Length; i++)
                {
                    try
                    {
                        var current = (Color)_fields[i].GetValue(null);
                        if (current.A > 0) continue;
                        Color back = _savedSkin != null && i < _savedSkin.Length && _savedSkin[i].A > 0
                            ? _savedSkin[i]
                            : Fallback(_fields[i].Name);
                        _fields[i].SetValue(null, back);
                    }
                    catch { }
                }
            }
            try
            {
                GH_WireSettings wires = GH_Theme.DefaultTheme != null ? GH_Theme.DefaultTheme.Wires : null;
                if (wires == null) return;
                if (wires.DefaultColour.A == 0) wires.DefaultColour = _savedDefault.A > 0 ? _savedDefault : Color.Black;
                if (wires.EmptyColour.A == 0) wires.EmptyColour = _savedEmpty.A > 0 ? _savedEmpty : Color.FromArgb(180, 90, 90);
                if (wires.SelectedColour0.A == 0) wires.SelectedColour0 = _savedSel0.A > 0 ? _savedSel0 : Color.FromArgb(125, 190, 70);
                if (wires.SelectedColour1.A == 0) wires.SelectedColour1 = _savedSel1.A > 0 ? _savedSel1 : Color.FromArgb(70, 145, 210);
            }
            catch { }
        }

        private static void EnsureFields()
        {
            if (_fields != null) return;
            var list = new System.Collections.Generic.List<FieldInfo>();
            try
            {
                // Именованные поля + любой public static Color с "wire" в имени (Faint и т.п.).
                var seen = new System.Collections.Generic.HashSet<string>();
                foreach (string name in Names)
                {
                    FieldInfo field = typeof(GH_Skin).GetField(name, BindingFlags.Public | BindingFlags.Static);
                    if (field != null && field.FieldType == typeof(Color) && seen.Add(field.Name))
                        list.Add(field);
                }
                foreach (FieldInfo field in typeof(GH_Skin).GetFields(BindingFlags.Public | BindingFlags.Static))
                {
                    if (field.FieldType != typeof(Color)) continue;
                    string n = field.Name;
                    if (n == null) continue;
                    if (n.IndexOf("wire", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                    if (n.IndexOf("new", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    if (seen.Add(n)) list.Add(field);
                }
            }
            catch { }
            _fields = list.ToArray();
        }
    }
}
