using BagOfTricks.Core;
using BagOfTricks.Keybinds;
using BagOfTricks.Storage;
using BagOfTricks.UI;
using BepInEx.Configuration;
using Game;
using System;
using System.Globalization;
using System.Threading;
using UnityEngine;

public static partial class OfflineTests
{
    private static int count;

    private static void Check(bool pass, string scenario)
    {
        if (!pass) throw new InvalidOperationException(scenario);
        count++;
    }

    public static int Run(string configPath)
    {
        count = 0;
        BagOfTricks.Debug.Log.Source = null;
        var previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            var commaCulture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            commaCulture.NumberFormat.NumberDecimalSeparator = ",";
            Thread.CurrentThread.CurrentCulture = commaCulture;
            var config = new ConfigFile(configPath, false) { SaveOnConfigSet = false };
            var settings = new Settings(config);
            var cheats = new Cheats(settings);
            Check(!settings.GodMode.Value && !settings.Invisible.Value && !settings.BlockTelemetry.Value, "fresh config");
            Check(Settings.TrySpeed("2,5", out float speed) && speed == 2.5f, "decimal comma");
            Check(Settings.TrySpeed("2.5", out speed) && speed == 2.5f, "decimal point");
            foreach (string text in new[] { "", null, "abc", "NaN", "Infinity", "26", "-1", "1,2.3" })
                Check(!Settings.TrySpeed(text, out speed), "invalid speed " + text);

            GameState.s_playerCharacter = null;
            cheats.KillAllEnemies();
            cheats.ApplyCopper(50);
            GameState.s_playerCharacter = new Actor();
            CheckParty(settings, cheats);
            CheckActions(settings, cheats);
            CheckStats();
            CheckAchievements();
            CheckMenuInput();
            CheckKeys(config);
            CheckWindow(config, settings, cheats);
            return count;
        }
        finally { Thread.CurrentThread.CurrentCulture = previous; }
    }

    private static void CheckParty(Settings settings, Cheats cheats)
    {
        var party = new Party();
        var first = new PartyMemberAI();
        var health = first.Add(new Health());
        var mover = first.Add(new Mover());
        var summon = new PartyMemberAI { Summoner = first };
        var summonedHealth = summon.Add(new Health());
        var second = new PartyMemberAI();
        var protectedHealth = second.Add(new Health { TakesDamage = false });
        PartyMemberAI.PartyMembers = new[] { first, null, new PartyMemberAI { Secondary = true }, summon, second };
        party.Refresh(settings, true);
        Check(party.Members.Count == 2 && mover.RunSpeed == 7, "primary party only, native speed preserved");
        cheats.ToggleGodMode();
        cheats.ToggleInvisibility();
        settings.Run.Value = 11;
        settings.Walk.Value = 6;
        settings.Stealth.Value = 3.25f;
        party.Refresh(settings, false);
        Check(!health.TakesDamage && !health.CanBeTargeted && summonedHealth.TakesDamage, "party effects, no summons");
        Check(mover.RunSpeed == 11 && mover.WalkSpeed == 6 && mover.StealthSpeed == 3.25f, "all speeds");
        mover.RunSpeed = 9;
        party.Refresh(settings, false);
        Check(mover.RunSpeed == 11, "game changed speed");
        var third = new PartyMemberAI();
        PartyMemberAI.PartyMembers = new[] { second, third };
        party.Refresh(settings, false);
        var newHealth = third.Add(new Health());
        var lateMover = third.Add(new Mover());
        party.Refresh(settings, false);
        Check(lateMover.RunSpeed == 11, "components created after joining the party");
        Check(!newHealth.TakesDamage && !newHealth.CanBeTargeted, "late join");
        Check(health.TakesDamage && health.CanBeTargeted, "departed member");
        Check(mover.RunSpeed == 9 && mover.WalkSpeed == 3 && mover.StealthSpeed == 2, "restore per-character speeds");
        GameState.IsTransitionInProgress = true;
        party.Refresh(settings, false);
        Check(party.Members.Count == 0 && newHealth.TakesDamage, "release when loading");
        GameState.IsTransitionInProgress = false;
        party.Refresh(settings, false);
        Check(!newHealth.TakesDamage, "reapply after load");
        cheats.ToggleGodMode();
        cheats.ToggleInvisibility();
        party.Refresh(settings, false);
        Check(newHealth.TakesDamage && !protectedHealth.TakesDamage, "preserve existing invulnerability");
        party.Clear();
    }

    private static void CheckActions(Settings settings, Cheats cheats)
    {
        var player = GameState.s_playerCharacter;
        var inventory = player.Add(new PlayerInventory());
        cheats.ApplyCopper(600);
        cheats.ApplyCopper(-200);
        cheats.ApplyCopper(-401);
        cheats.ApplyCopper(int.MaxValue);
        Check(inventory.currencyTotalValue.amount == 400 && settings.Copper.Value == -200, "signed currency, reject overdraft/overflow");
        Check(!Cheats.ValidAmount(16777216, 1) && !Cheats.ValidAmount(0, 0), "precision loss and zero");
        Check(!Cheats.ValidAmount(1, 16777219) && !Cheats.ValidAmount(2147483648f, int.MinValue), "avoid rounded deltas and negation overflow");
        var friendly = player.Add(new Faction());
        var enemy = new Faction { Hostile = true };
        var bystander = new Faction();
        var survivor = bystander.Add(new Health());
        var target = enemy.Add(new Health());
        TestScene.Factions = new[] { friendly, enemy, bystander, null, new Faction { Hostile = true } };
        cheats.KillAllEnemies();
        Check(target.Dead && !survivor.Dead, "only hostile actors with health");
        FogOfWar.Instance = new FogOfWar();
        cheats.ClearFog();
        Check(FogOfWar.Instance.Cleared, "fog request");
    }

    private static void CheckStats()
    {
        var stats = new CharacterStats();
        Check(Stats.GeneralSkills.Length == 11 && Stats.Attributes.Length == 6, "UMM editor parity");
        Check(Stats.MagicSkills.Length == 11, "all shared magic skills");
        foreach (var type in Stats.Attributes)
        {
            var score = new Stats.Score(stats, type);
            score.Apply(null, 1);
            Check(stats.GetBaseAttributeScore(type) == 11, "attribute " + type);
            score.Apply("1");
            score.Apply(null, -1);
            Check(stats.GetBaseAttributeScore(type) == 1, "attribute minimum " + type);
            score.Apply("0");
            Check(score.Value == 1 && !score.TryParse("0", out _), "reject zero for " + type);
        }
        foreach (var group in new[] { Stats.GeneralSkills, Stats.MagicSkills, new[] { Stats.Tidecasting } })
        foreach (var entry in group)
        {
            var type = entry.Type;
            var score = new Stats.Score(stats, entry);
            score.Apply(null, -1);
            score.Apply(null, 1);
            Check(stats.GetSkillRank(type) == 1, "skill " + type);
            score.Apply("0");
            Check(stats.GetSkillRank(type) == 0, "set skill to zero " + type);
        }
        var rank = new Stats.Score(stats, Stats.MagicSkills[0]);
        rank.Apply("2147483647", 1);
        Check(rank.Value == int.MaxValue, "increment at the integer limit");
        foreach (var invalid in new[] { "", " ", "-1", "2.5", "2,5", "1a", "2147483648", "10000000000", "00000000001" })
        {
            rank.Apply(invalid);
            Check(rank.Value == int.MaxValue && !rank.TryParse(invalid, out _), "invalid entry '" + invalid + "'");
        }
        Check(stats.GetSkillRank(CharacterStats.SkillType.Spell_Fear) == 0, "unused Control Emotions field untouched");
    }

    private static void CheckAchievements()
    {
        var list = new Achievements();
        var tracker = AchievementTracker.Instance = new AchievementTracker
        {
            Achievements = new[] { null, new AchievementTracker.Achievement
                { AchievementAPIName = "offline", AchievementName = "[bwound] Choose Reef-Talon for position" },
                new AchievementTracker.Achievement { AchievementAPIName = "base", AchievementName = "Raw name" } }
        };
        list.Refresh();
        var row = list.Entries[0];
        Check(row.Title == "The Bastard Tribe" && row.Matches("REEF"), "DLC fallback and search");
        Check(list.Entries[1].Title == "English title" && list.Entries[1].Description == "English description",
            "English achievement strings");
        Check(Achievements.Highlight("Ab*c", "b*") == "A<color=#8CE6D0>b*</color>c", "literal search");
        Check(Achievements.Describe("id", null, "", null).Title == "id", "missing text");
        list.Select(row);
        Check(tracker.Unlocked == null, "explicit confirmation required");
        AchievementTracker.Instance = null;
        Check(!list.Confirm() && tracker.Unlocked == null, "stale tracker");
        AchievementTracker.Instance = tracker;
        list.Select(row);
        Check(list.Confirm() && tracker.Unlocked == "offline" && !list.Confirm(), "one request per confirmation");
    }

    private static void CheckMenuInput()
    {
        var input = new MenuInput();
        var camera = UICamera.eventHandler;
        GameInput.Instance.enabled = true;
        camera.useMouse = camera.useController = true;
        input.Capture();
        Check(GameInput.DisableInput && !camera.useMouse && TimeController.Instance.Paused, "menu captures input");
        input.Release();
        Check(GameInput.Instance.enabled && !GameInput.DisableInput && camera.useMouse && !camera.useKeyboard &&
            camera.useController && !TimeController.Instance.Paused, "menu releases input");
        GameInput.Instance.enabled = false;
        GameInput.DisableInput = TimeController.Instance.UiPaused = true;
        input.Capture();
        input.Release();
        Check(!GameInput.Instance.enabled && GameInput.DisableInput && TimeController.Instance.Paused, "existing input lock and pause");
    }

    private static void CheckKeys(ConfigFile config)
    {
        var keys = new KeybindHandler(config);
        TestInput.Pressed = KeyCode.Keypad1;
        Check(keys.Pressed(false, false) == Shortcut.KillAllEnemies, "default shortcut");
        Check(keys.Pressed(false, true) == null && keys.Pressed(true, false) == null, "typing or menu suppresses cheats");
        keys.Edit(1);
        keys.Capture(KeyCode.Keypad0);
        Check(keys.Editing == 1 && keys[1] == KeyCode.Keypad1, "collision");
        keys.Capture(KeyCode.Escape);
        Check(keys.Editing == -1 && keys[1] == KeyCode.Keypad1, "cancel");
        keys.Edit(1);
        keys.Capture(KeyCode.Delete);
        Check(keys[1] == KeyCode.None, "unbind");
        keys.Edit(0);
        keys.Capture(KeyCode.F6);
        TestInput.Pressed = KeyCode.F8;
        TestInput.Control = true;
        Check(keys.Pressed(false, true) == Shortcut.Menu, "emergency shortcut");
        TestInput.Pressed = KeyCode.Keypad2;
        Check(keys.Pressed(false, false) == null, "Ctrl combinations do not fire cheats");
        TestInput.Control = false;

        config.Save();
        var loaded = new ConfigFile(config.ConfigFilePath, false) { SaveOnConfigSet = false };
        var restored = new Settings(loaded);
        var restoredKeys = new KeybindHandler(loaded);
        Check(restoredKeys[0] == KeyCode.F6 && restoredKeys[1] == KeyCode.None, "persist bindings");
        Check(restored.Stealth.Value == 3.25f && restored.Copper.Value == -200, "persist signed and decimal values");
        restoredKeys.Reset();
        Check(restoredKeys[0] == KeyCode.Keypad0 && restoredKeys[1] == KeyCode.Keypad1, "reset defaults");

        System.IO.File.WriteAllText(config.ConfigFilePath,
            "[Interface]\nPortuguese = true\n[Movement]\nRun = NaN\nWalk = -1\nStealth = 26\n" +
            "[Keys]\nMenu = F1\nKillAllEnemies = F1\nGodMode = Escape\n");
        var bad = new ConfigFile(config.ConfigFilePath, false) { SaveOnConfigSet = false };
        var fixedSettings = new Settings(bad);
        var fixedKeys = new KeybindHandler(bad);
        Check(fixedSettings.Run.Value == Settings.DefaultRun && fixedSettings.Walk.Value == Settings.DefaultWalk &&
            fixedSettings.Stealth.Value == Settings.DefaultStealth, "invalid speeds fall back to game defaults");
        Check(fixedKeys[0] == KeyCode.F1 && fixedKeys[1] == KeyCode.None && fixedKeys[2] == KeyCode.None,
            "duplicate and reserved shortcuts in config");
        bad.Save();
        var saved = System.IO.File.ReadAllText(config.ConfigFilePath);
        Check(!saved.Contains("[Interface]") && !saved.Contains("Portuguese") && saved.Contains("Menu = F1"),
            "omit language selection without resetting other preferences");
    }
}
