using System;
using System.Collections.Generic;
using UnityEngine;

namespace BagOfTricks.UI
{
    // Created once from OnGUI. All backgrounds live in memory and belong to this window.
    internal sealed class Styles : IDisposable
    {
        public static readonly Color Base = Rgb(22, 21, 30);
        public static readonly Color Rail = Rgb(30, 28, 41);
        public static readonly Color Card = Rgb(37, 35, 49);
        public static readonly Color Edge = Rgb(61, 57, 77);
        public static readonly Color Ink = Rgb(244, 242, 250);
        public static readonly Color Muted = Rgb(186, 180, 204);
        public static readonly Color Purple = Rgb(196, 166, 255);
        public static readonly Color Mint = Rgb(140, 230, 208);
        public static readonly Color Warning = Rgb(255, 192, 132);
        public static readonly Color Error = Rgb(255, 142, 148);

        private readonly List<Texture2D> textures = new List<Texture2D>();
        public readonly GUIStyle Window, Title, Brand, Caption, Label, Bold, Detail, Paragraph, Description;
        public readonly GUIStyle Center, Number, LongNumber, Tab, SelectedTab, Button, Accent, Active, Field, Search;

        public Styles()
        {
            var panel = Fill(Card);
            var hover = Fill(Rgb(65, 57, 85));
            var pressed = Fill(Rgb(83, 66, 110));
            var selected = Fill(Rgb(62, 47, 88));
            Window = new GUIStyle();
            Window.normal.background = Window.onNormal.background = Fill(Base);
            Title = Text(23, Ink, true);
            Brand = Text(21, Ink, true);
            Caption = Text(12, Purple, true);
            Label = Text(15, Ink);
            Bold = Text(15, Ink, true);
            Detail = Text(13, Muted);
            Paragraph = new GUIStyle(Detail) { wordWrap = true };
            Description = new GUIStyle(Paragraph) { richText = true, fontSize = 14 };
            Center = Text(16, Ink, true, TextAnchor.MiddleCenter);

            Tab = Clickable(Muted, null, panel, hover);
            Tab.padding.left = 17;
            Tab.alignment = TextAnchor.MiddleLeft;
            Tab.fontSize = 15;
            SelectedTab = new GUIStyle(Tab);
            SelectedTab.normal.background = selected;
            SelectedTab.normal.textColor = Purple;
            Button = Clickable(Ink, Fill(Rgb(53, 50, 69)), hover, pressed);
            Accent = Clickable(Base, Fill(Purple), Fill(Rgb(218, 200, 255)), Fill(Rgb(177, 139, 249)));
            Active = Clickable(Mint, Fill(Rgb(34, 66, 64)), Fill(Rgb(38, 79, 76)), hover);

            Field = Text(16, Ink, false, TextAnchor.MiddleCenter);
            Field.padding = new RectOffset(8, 8, 2, 2);
            Field.normal.background = Fill(Rgb(17, 16, 24));
            Field.focused.background = selected;
            Field.hover.background = hover;
            Field.focused.textColor = Field.hover.textColor = Ink;
            Number = new GUIStyle(Field) { fontSize = 15, padding = new RectOffset(2, 2, 1, 1) };
            Number.normal.textColor = Purple;
            LongNumber = new GUIStyle(Number) { fontSize = 10 };
            Search = new GUIStyle(Field) { alignment = TextAnchor.MiddleLeft };
        }

        private static Color Rgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        private Texture2D Fill(Color color)
        {
            var texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            textures.Add(texture);
            return texture;
        }

        public static void Box(Rect rect, Color color)
        {
            var saved = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = saved;
        }

        private static GUIStyle Text(int size, Color color, bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var style = new GUIStyle
            {
                alignment = align, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                clipping = TextClipping.Clip, richText = false
            };
            style.normal.textColor = color;
            return style;
        }

        private static GUIStyle Clickable(Color text, Texture2D normal, Texture2D hover, Texture2D active)
        {
            var style = Text(14, text, true, TextAnchor.MiddleCenter);
            style.normal.background = normal;
            style.hover.background = hover;
            style.active.background = active;
            style.hover.textColor = style.active.textColor = text;
            return style;
        }

        public void Dispose()
        {
            foreach (var texture in textures)
                UnityEngine.Object.Destroy(texture);
            textures.Clear();
        }
    }
}
