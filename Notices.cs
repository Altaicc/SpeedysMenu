using System.Collections.Generic;
using UnityEngine;

namespace MyModMenu
{
    // ---------- On-screen messages when a hotkey switches something ----------
    internal static class Notices
    {
        private class Notice
        {
            internal string Name;
            internal bool On;
            internal string Word;    // ON, OFF, or something else
            internal float Until;   // when it disappears
        }

        private const float Seconds = 2.5f;   // how long a message stays

        private static readonly List<Notice> list = new List<Notice>();
        private static GUIStyle style;

        internal static void Show(string name, bool on, string word = null)
        {
            list.RemoveAll(n => n.Name == name);   // pressing again replaces the old message
            list.Add(new Notice { Name = name, On = on, Word = word ?? (on ? "ON" : "OFF"), Until = Time.unscaledTime + Seconds });
            Sounds.Switch();
        }

        // Called from the menu's OnGUI, so it works while the menu is closed
        internal static void Draw()
        {
            if (Event.current.type != EventType.Repaint) return;
            list.RemoveAll(n => Time.unscaledTime >= n.Until);
            if (list.Count == 0) return;

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.fontSize = 14;
                style.fontStyle = FontStyle.Bold;
                style.alignment = TextAnchor.MiddleLeft;
                style.normal.textColor = Color.white;   // tinted by GUI.color below
            }

            Color old = GUI.color;
            const float w = 280, h = 34;
            float x = (Screen.width - w) / 2f;

            for (int i = 0; i < list.Count; i++)
            {
                var notice = list[i];
                float y = Screen.height * 0.12f + i * (h + 6);
                float fade = Mathf.Clamp01((notice.Until - Time.unscaledTime) / 0.4f);   // fades out at the end

                Fill(x, y, w, h, Colors.Background.Value, 0.9f * fade);
                Fill(x, y, 4, h, Colors.Highlight.Value, notice.On ? fade : 0.35f * fade);

                Write(new Rect(x + 16, y, 180, h), notice.Name, Colors.Text.Value, fade);
                Write(new Rect(x + w - 80, y, 72, h), notice.Word,
                      notice.On ? Colors.Highlight.Value : Colors.Text.Value, notice.On ? fade : 0.5f * fade);
            }
            GUI.color = old;
        }

        private static void Fill(float x, float y, float w, float h, Color color, float alpha)
        {
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        }

        private static void Write(Rect where, string text, Color color, float alpha)
        {
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.Label(where, text, style);
        }
    }
}
