using BagOfTricks.Core;
using BagOfTricks.Debug;
using BagOfTricks.Keybinds;
using BagOfTricks.Meta;
using BagOfTricks.Storage;
using BagOfTricks.UI;
using BepInEx;
using HarmonyLib;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BagOfTricks
{
    [BepInPlugin(ProjectInfo.PLUGIN_GUID, ProjectInfo.PLUGIN_NAME, ProjectInfo.PLUGIN_VERSION)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private readonly Harmony harmony = new Harmony(ProjectInfo.PLUGIN_GUID);
        private readonly Party party = new Party();
        private Settings settings;
        private KeybindHandler keys;
        private Cheats cheats;
        private WindowControls window;
        private bool dirty;

        private void Awake()
        {
            Log.Source = Logger;
            // The BepInEx plugin itself is persistent. Creating a new controller on
            // every visit to MainMenu would register the same shortcuts repeatedly.
            Config.SaveOnConfigSet = false;
            Config.SettingChanged += (_, _) => dirty = true;
            settings = new Settings(Config);
            keys = new KeybindHandler(Config);
            cheats = new Cheats(settings);
            window = new WindowControls(settings, keys, cheats, party);
            SceneManager.activeSceneChanged += OnSceneChanged;
            settings.BlockTelemetry.SettingChanged += (_, _) => Telemetry.Blocked = settings.BlockTelemetry.Value;

            try
            {
                Telemetry.Blocked = settings.BlockTelemetry.Value;
                harmony.PatchAll(typeof(Telemetry).Assembly);
                Telemetry.Available = true;
            }
            catch (Exception ex)
            {
                Telemetry.Available = false;
                Log.Error("Telemetry filter unavailable", ex);
            }

            dirty = true;
            Save();
            Log.Info("Bag of Tricks ready. Open with Ctrl+F8.");
        }

        private void Update()
        {
            if (window == null)
                return;
            try
            {
                if (window.Visible && Game.GameState.IsLoading)
                    window.Close();
                party.Refresh(settings, window.Visible);
            }
            catch (Exception ex)
            {
                Log.Error("Bag of Tricks could not update the party. Disabling for this session.", ex);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (window == null)
                return;
            try
            {
                HandleInput();
                if (!window.Visible && dirty)
                    Save();
            }
            catch (Exception ex)
            {
                window.Close();
                Log.Error("Command failed", ex);
            }
        }

        private void HandleInput()
        {
            if (window.Visible && Input.GetKeyDown(KeyCode.Escape))
            {
                window.Back();
                return;
            }
            if (window.Visible && window.CaptureScoreTab())
                return;

            bool typing = window.Visible ? window.Typing : UICamera.inputHasFocus || GameInput.DisableInput;
            var action = keys.Pressed(window.Visible, typing);
            if (action == Shortcut.Menu)
            {
                if (window.Visible)
                    window.Close();
                else if (!Game.GameState.IsLoading)
                {
                    party.Refresh(settings, true);
                    window.Open();
                }
                return;
            }

            if (action == null || !Party.InGame)
                return;

            switch (action)
            {
                case Shortcut.KillAllEnemies: cheats.KillAllEnemies(); break;
                case Shortcut.GodMode: cheats.ToggleGodMode(); break;
                case Shortcut.ClearFog: cheats.ClearFog(); break;
                case Shortcut.Invisibility: cheats.ToggleInvisibility(); break;
                case Shortcut.Copper: cheats.ApplyCopper(settings.Copper.Value); break;
            }
            party.Refresh(settings, false);
        }

        private void OnGUI()
        {
            if (window == null || !window.Visible)
                return;
            try
            {
                window.Draw();
            }
            catch (ExitGUIException) { throw; }
            catch (Exception ex)
            {
                window.Close();
                Log.Error("Could not draw the menu", ex);
            }
        }

        private void Save()
        {
            if (!dirty)
                return;
            dirty = false;
            try { Config.Save(); }
            catch (Exception ex) { Log.Error("Failed to save settings", ex); }
        }

        private void OnSceneChanged(Scene previous, Scene current) => ResetScene();

        private void ResetScene()
        {
            window?.Close();
            party.Clear();
            Save();
        }

        private void OnDisable() => ResetScene();

        private void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            ResetScene();
            window?.Dispose();
            Telemetry.Blocked = false;
            harmony.UnpatchSelf();
        }
    }
}
