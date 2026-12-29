using BagOfTricks.Debug;
using BepInEx.Configuration;
using System;
using UnityEngine;

namespace BagOfTricks.Keybinds
{
    internal enum Shortcut { Menu, KillAllEnemies, GodMode, ClearFog, Invisibility, Copper }

    internal sealed class KeybindHandler
    {
        private static readonly KeyCode[] Defaults =
        {
            KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4, KeyCode.Keypad5
        };

        private readonly ConfigEntry<KeyCode>[] entries = new ConfigEntry<KeyCode>[Defaults.Length];
        public int Editing { get; private set; } = -1;
        public int Count => entries.Length;
        public KeyCode this[int index] => entries[index].Value;

        public KeybindHandler(ConfigFile config)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                entries[i] = config.Bind("Keys", ((Shortcut)i).ToString(), Defaults[i],
                    "Keyboard key or None. Ctrl+F8 always opens the menu.");
                var key = this[i];
                if (key != KeyCode.None && (!IsBindable(key) || Find(key, i) != -1))
                {
                    Log.Warn($"Duplicate or invalid shortcut: {key}");
                    entries[i].Value = KeyCode.None;
                }
            }
        }

        public void Edit(int index) => Editing = Editing == index ? -1 : index;
        public void Cancel() => Editing = -1;

        public void Reset()
        {
            Cancel();
            for (int i = 0; i < entries.Length; i++)
                entries[i].Value = Defaults[i];
        }

        private static bool IsBindable(KeyCode key) =>
            key > KeyCode.None && key < KeyCode.Mouse0 && key != KeyCode.Escape &&
            key != KeyCode.Delete && key != KeyCode.LeftControl && key != KeyCode.RightControl &&
            Enum.IsDefined(typeof(KeyCode), key);

        private int Find(KeyCode key, int end)
        {
            for (int i = 0; i < end; i++)
                if (this[i] == key)
                    return i;
            return -1;
        }

        // Called only for KeyDown events from OnGUI. No Event.current access from coroutines.
        public void Capture(KeyCode key)
        {
            if (Editing < 0 || key == KeyCode.None)
                return;
            if (key == KeyCode.Escape)
            {
                Cancel();
                return;
            }
            if (key == KeyCode.Delete)
                key = KeyCode.None;
            else
            {
                if (!IsBindable(key))
                    return;
                int other = Find(key, Count);
                if (other >= 0 && other != Editing)
                {
                    Log.Warn($"{key} is already in use");
                    return;
                }
            }

            entries[Editing].Value = key;
            Cancel();
            Log.Info("Shortcut updated");
        }

        public Shortcut? Pressed(bool menuOpen, bool typing)
        {
            if (Editing >= 0)
                return null;
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                return Input.GetKeyDown(KeyCode.F8) ? Shortcut.Menu : null;
            if (typing)
                return null;

            int count = menuOpen ? 1 : Count;
            for (int i = 0; i < count; i++)
                if (this[i] != KeyCode.None && Input.GetKeyDown(this[i]))
                    return (Shortcut)i;
            return null;
        }
    }
}
