using System;
using System.Reflection;
using UnityEngine;

namespace BagOfTricks.UI
{
    internal static class ScoreField
    {
        // Tyranny's Unity 5 GUI.TextField allocates its keyboard ID internally.
        // Use the same single-line editor with an explicit ID so Tab can assign
        // focus before the editor handles input, including the very next digit.
        private delegate void DrawText(Rect rect, int id, GUIContent content, bool multiline, int limit, GUIStyle style);
        private static readonly DrawText drawText = BindEditor();
        private static readonly GUIContent content = new GUIContent();

        private static DrawText BindEditor()
        {
            var method = typeof(GUI).GetMethod("DoTextField", BindingFlags.Static | BindingFlags.NonPublic,
                null, new[] { typeof(Rect), typeof(int), typeof(GUIContent), typeof(bool), typeof(int), typeof(GUIStyle) }, null);
            if (method != null)
            {
                try
                {
                    var draw = (DrawText)Delegate.CreateDelegate(typeof(DrawText), method, false);
                    if (draw != null)
                        return draw;
                }
                catch (MemberAccessException) { }
            }
            Debug.Log.Warn("Unity text editor binding unavailable. Using named focus for character fields.");
            return null;
        }

        public static string Draw(Rect rect, string name, string value, int limit, GUIStyle style,
            bool requestFocus, out bool focused)
        {
            GUI.SetNextControlName(name);
            if (drawText == null)
            {
                // Keep mouse editing available if a different Unity build changes the internal overload.
                string text = GUI.TextField(rect, value, limit, style);
                if (requestFocus && GUI.GetNameOfFocusedControl() != name)
                    GUI.FocusControl(name);
                focused = GUI.GetNameOfFocusedControl() == name;
                return text;
            }

            int id = GUIUtility.GetControlID(FocusType.Keyboard, rect);
            if (requestFocus && id != 0 && GUIUtility.keyboardControl != id)
                GUIUtility.keyboardControl = id;
            content.text = value;
            drawText(rect, id, content, false, limit, style);
            focused = id != 0 && GUIUtility.keyboardControl == id;
            return content.text;
        }
    }
}
