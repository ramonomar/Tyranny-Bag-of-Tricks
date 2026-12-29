using BagOfTricks.Core;
using System.Globalization;
using UnityEngine;
using static BagOfTricks.UI.Styles;

namespace BagOfTricks.UI
{
    internal sealed partial class WindowControls
    {
        private int selectedMember;
        private bool showMagicSkills;
        private Stats.Score activeScore;
        private int activeScoreIndex = -1;
        private int pendingScoreStep;
        private bool scoreTabHeld;
        private string scoreText;

        private bool EditingScore => activeScoreIndex >= 0;
        private bool EditingSelectedMember => activeScore.Owner != null &&
            selectedMember < party.Members.Count && ReferenceEquals(party.Members[selectedMember].Stats, activeScore.Owner);

        private void CancelScoreEdit()
        {
            activeScore = default;
            activeScoreIndex = -1;
            pendingScoreStep = 0;
            scoreText = null;
        }

        private void CommitScoreEdit()
        {
            if (scoreText != null && EditingSelectedMember)
                activeScore.Apply(scoreText);
            CancelScoreEdit();
        }

        private void LeaveScoreField()
        {
            CommitScoreEdit();
            GUIUtility.keyboardControl = 0;
        }

        // Polling and IMGUI can both report a press. Keep the latch across
        // CommitScoreEdit, even if a layout pass runs before the text event.
        private void QueueScoreTab(bool backwards)
        {
            if (scoreTabHeld)
                return;
            scoreTabHeld = true;
            pendingScoreStep = backwards ? -1 : 1;
        }

        private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        public bool CaptureScoreTab()
        {
            if (!Visible || page != Page.Stats)
                return false;
            // Focus changes can hide the release event. A neutral keyboard
            // sample also rearms navigation for the next editor-only press.
            bool pressed = Input.GetKeyDown(KeyCode.Tab);
            if (!pressed && !Input.GetKey(KeyCode.Tab))
            {
                scoreTabHeld = false;
                return false;
            }
            // LateUpdate runs once per frame. A fresh down edge also proves that
            // the previous press ended, even if both release notifications were lost.
            if (pressed)
                scoreTabHeld = false;
            if (scoreTabHeld)
                return false;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand))
            {
                scoreTabHeld = true;
                return false;
            }

            QueueScoreTab(ShiftHeld);
            return true;
        }

        private bool HandleScoreTabEvent()
        {
            var key = Event.current;
            var type = key.type == EventType.Used ? key.rawType : key.type;
            if ((type != EventType.KeyDown && type != EventType.KeyUp) ||
                (key.keyCode != KeyCode.Tab && key.character != '\t'))
                return false;
            if (type == EventType.KeyUp)
                scoreTabHeld = false;
            if (key.alt || key.control || key.command)
                return false;
            // A focused text field can receive Tab even if GetKeyDown was false.
            if (type == EventType.KeyDown)
                QueueScoreTab(key.shift || ShiftHeld);
            if (key.type != EventType.Used)
                key.Use();
            return true;
        }

        private int HandleScoreKeys(int fieldCount)
        {
            if (pendingScoreStep != 0)
            {
                int next = EditingScore
                    ? (activeScoreIndex + pendingScoreStep + fieldCount) % fieldCount
                    : (pendingScoreStep < 0 ? fieldCount - 1 : 0);
                LeaveScoreField();
                return next;
            }

            var key = Event.current;
            if (EditingScore && key.type == EventType.KeyDown &&
                (key.keyCode == KeyCode.Return || key.keyCode == KeyCode.KeypadEnter))
            {
                key.Use();
                LeaveScoreField();
            }
            return -1;
        }

        private void DrawStats()
        {
            // A slot can be reused when the party changes while the menu is open.
            if (EditingScore && !EditingSelectedMember)
            {
                CancelScoreEdit();
                GUIUtility.keyboardControl = 0;
            }

            int count = party.Members.Count;
            if (count == 0)
            {
                pendingScoreStep = 0;
                GUI.Label(new Rect(0, 0, BodyWidth, 90), "Load a game to edit your party.", style.Center);
                return;
            }

            selectedMember = Mathf.Clamp(selectedMember, 0, count - 1);
            if (GUI.Button(new Rect(0, 0, 48, 42), "<", style.Button))
            {
                LeaveScoreField();
                selectedMember = (selectedMember + count - 1) % count;
            }
            if (GUI.Button(new Rect(604, 0, 48, 42), ">", style.Button))
            {
                LeaveScoreField();
                selectedMember = (selectedMember + 1) % count;
            }
            var member = party.Members[selectedMember];
            var stats = member.Stats;
            if (stats == null)
            {
                pendingScoreStep = 0;
                return;
            }
            GUI.Label(new Rect(52, 0, 548, 42), $"{stats.Name()}    ({selectedMember + 1}/{count})", style.Center);

            GUI.Label(new Rect(0, 50, 310, 30), "ATTRIBUTES", style.Caption);
            if (GUI.Button(new Rect(334, 50, 155, 30), "General Skills", showMagicSkills ? style.Button : style.Active))
            {
                LeaveScoreField();
                showMagicSkills = false;
            }
            if (GUI.Button(new Rect(497, 50, 155, 30), "Magic Skills", showMagicSkills ? style.Active : style.Button))
            {
                LeaveScoreField();
                showMagicSkills = true;
            }

            var skills = showMagicSkills ? Stats.MagicSkills : Stats.GeneralSkills;
            int firstSkill = Stats.Attributes.Length;
            bool includeTidecasting = showMagicSkills && member.IsTidecaster;
            int focusIndex = HandleScoreKeys(firstSkill + skills.Length + (includeTidecasting ? 1 : 0));
            for (int i = 0; i < firstSkill; i++)
                DrawScore(i, focusIndex, new Stats.Score(stats, Stats.Attributes[i]));
            for (int i = 0; i < skills.Length; i++)
                DrawScore(firstSkill + i, focusIndex, new Stats.Score(stats, skills[i]));
            if (includeTidecasting)
                DrawScore(firstSkill + skills.Length, focusIndex, new Stats.Score(stats, Stats.Tidecasting));

            GUI.Label(new Rect(6, 260, 312, 24), "Type a whole number or use + and -.", style.Bold);
            GUI.Label(new Rect(6, 284, 312, 20), "Tab moves forward. Shift+Tab moves back.", style.Detail);
            GUI.Label(new Rect(6, 305, 312, 20), "Press Enter or leave the field to apply. Esc cancels.", style.Detail);
            GUI.Label(new Rect(6, 326, 312, 20), "Minimums are 1 for attributes and 0 for skills.", style.Detail);
            GUI.Label(new Rect(6, 349, 312, 33), "Changes to base values carry over when you save the game.", style.Paragraph);
            if (showMagicSkills)
                GUI.Label(new Rect(6, 384, 312, 34), "You can raise a rank from zero. Changing a rank does not teach a sigil.", style.Paragraph);
        }

        private void DrawScore(int index, int focusIndex, Stats.Score score)
        {
            bool attribute = index < Stats.Attributes.Length;
            float x = attribute ? 0 : 334;
            int row = attribute ? index : index - Stats.Attributes.Length;
            float y = 86 + row * 28;
            if (row % 2 == 0)
                Box(new Rect(x, y, 318, 26), Card);
            GUI.Label(new Rect(x + 8, y, 182, 26), score.Label, style.Label);

            bool editing = activeScoreIndex == index;
            string value = editing && scoreText != null ? scoreText : score.Value.ToString(CultureInfo.InvariantCulture);
            // Keep one extra digit so a long paste is rejected instead of becoming a valid prefix.
            string text = ScoreField.Draw(new Rect(x + 224, y, 60, 26), score.Label, value, Stats.Score.MaxDigits + 1,
                value.Length <= 6 ? style.Number : style.LongNumber, editing || index == focusIndex, out bool focused);
            // During a move, a stale native focus must not reselect the old row.
            if (focusIndex >= 0 ? index == focusIndex : focused || text != value)
            {
                if (!editing)
                {
                    CommitScoreEdit();
                    activeScore = score;
                    activeScoreIndex = index;
                    // Select on first focus only. Further clicks can place the caret.
                    if (text == value && focused && GUIUtility.keyboardControl != 0)
                    {
                        var editor = (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);
                        editor.SelectAll();
                    }
                }
                if (text != value)
                    scoreText = text;
                Box(new Rect(x + 224, y + 24, 60, 2), score.TryParse(text, out _) ? Mint : Error);
            }

            int step = 0;
            if (GUI.Button(new Rect(x + 192, y, 30, 26), "-", style.Button))
                step = -1;
            if (GUI.Button(new Rect(x + 286, y, 30, 26), "+", style.Button))
                step = 1;
            if (step != 0)
            {
                if (activeScoreIndex != index)
                    CommitScoreEdit();
                score.Apply(scoreText, step);
                CancelScoreEdit();
                GUIUtility.keyboardControl = 0;
            }
        }
    }
}
