using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BattleheartMods;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

/// <summary>Opens a list of every enemy in the game. A click puts one next to the player.</summary>
[BepInPlugin("de.mrkoby07.bhl.enemyspawner", "BHL Enemy Spawner", "1.0.0")]
[BepInDependency(Library.Guid)]
public class EnemyPlugin : BaseUnityPlugin
{
    public static EnemyPlugin Me;

    public ConfigEntry<bool> Loot, Experience, Protect;
    public ConfigEntry<float> Distance;
    public ConfigEntry<int> Limit;
    private ConfigEntry<KeyCode> key;

    // The game explains an option when it is clicked. Crazy Mode also decides about spawned enemies, so it says so.
    public static void AfterOptions(TextMesh ___optionsText)
    {
        if (___optionsText.text.StartsWith("Crazy Mode") && !___optionsText.text.Contains(Warning)) ___optionsText.text += Warning;
    }

    private const string Warning = " Spawned enemies kill too!";

    private readonly List<Traverse> safe = new List<Traverse>();
    private bool toArena;

    private void Awake()
    {
        Me = this;
        key = Config.Bind("General", "Key", KeyCode.F9, "Opens and closes the list.");
        Loot = Config.Bind("Enemies", "Drop loot", true, "Spawned enemies drop gold and items like all others.");
        Experience = Config.Bind("Enemies", "Give experience", true, "Spawned enemies give experience like all others.");
        Protect = Config.Bind("Enemies", "Protect townspeople", true, "Nobody friendly can be hurt while spawned enemies are around. The game never brings the dead back, not even shopkeepers. Crazy Mode in the game's options switches this protection off.");
        Distance = Config.Bind("Enemies", "Distance", 8f, new ConfigDescription("How far from you they appear.", new AcceptableValueRange<float>(3, 20)));
        Limit = Config.Bind("Enemies", "Most at once", 30, new ConfigDescription("Too many slow the game down.", new AcceptableValueRange<int>(1, 100)));
        var harmony = new Harmony(Info.Metadata.GUID);
        harmony.Patch(AccessTools.Method("MotherBrain_Map:optionsMenuAnimation"), postfix: new HarmonyMethod(typeof(EnemyPlugin), nameof(AfterOptions)));
    }

    private void Update()
    {
        if (Input.GetKeyDown(key.Value)) OpenMenu();
        if (toArena) EmptyArena();
        if (safe.Count > 0 && FindObjectsOfType(typeof(Spawned)).Length == 0) Release();
    }

    /// <summary>The mod menu calls this for its "Open" button.</summary>
    public void OpenMenu()
    {
        // There is nobody to fight on the map.
        if (Panel.Playing() && FindObjectOfType(AccessTools.TypeByName("MotherBrain_Ground"))) Panel.Toggle<EnemyPanel>();
    }

    /// <summary>Puts an enemy next to the player, the same way the game's own summoning spells do. False if there are too many.</summary>
    public bool Spawn(string model)
    {
        var brain = Traverse.Create(FindObjectOfType(AccessTools.TypeByName("MotherBrain_Ground")));
        if (GameObject.FindObjectsOfType(typeof(Spawned)).Length >= Limit.Value)
        {
            Logger.LogInfo("Not spawned, because the limit of " + Limit.Value + " is reached: " + model);
            return false;
        }

        var player = brain.Field("playerTransform").GetValue<Transform>();
        var enemy = (GameObject)Instantiate(Resources.Load("NPCs/" + model), Place(player.position, Distance.Value), Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0));
        enemy.AddComponent<Spawned>();

        var target = Traverse.Create(enemy.GetComponent("Target"));
        // Some wait hidden for an ambush, or asleep until the player walks up to them.
        target.Field("hibernate").SetValue(false);
        target.Field("hidden").SetValue(false);
        // Guards and knights are friendly at home.
        target.Field("hostile").SetValue(true);
        // Never touch the list of people who live or died in this save.
        target.Field("myNPCData").SetValue(-1);
        // Bosses call helpers that stand ready in their own level only.
        foreach (var list in new[] { "myAdds", "mySplitAdds" })
        {
            var helpers = target.Field(list);
            var there = ((Array)helpers.GetValue()).Cast<UnityEngine.Object>().Where(h => h).ToArray();
            var kept = Array.CreateInstance(AccessTools.TypeByName("Target"), there.Length);
            for (var i = 0; i < there.Length; i++) kept.SetValue(there[i], i);
            helpers.SetValue(kept);
        }
        target.Field("dropsAllowed").SetValue(Loot.Value);
        if (!Experience.Value) target.Field("xpvalue").SetValue(0);
        if (Protect.Value && !brain.Field("DB").Field("crazyModeAllowed").GetValue<bool>()) Shelter();
        StartCoroutine(Announce(brain));
        Logger.LogInfo("Spawned " + model);
        return true;
    }

    // Makes everyone friendly untouchable, also for stray hits of the player, until the last spawned enemy is gone.
    private void Shelter()
    {
        foreach (var person in FindObjectsOfType(AccessTools.TypeByName("Target")).Select(Traverse.Create))
        {
            if (person.Field("hostile").GetValue<bool>() || person.Field("pet").GetValue<bool>() || person.Field("invincible").GetValue<bool>()) continue;
            person.Field("invincible").SetValue(true);
            safe.Add(person);
        }
    }

    private void Release()
    {
        foreach (var person in safe.Where(p => p.GetValue<UnityEngine.Object>())) person.Field("invincible").SetValue(false);
        safe.Clear();
    }

    /// <summary>Travels to the game's own arena, the way the map enters a place.</summary>
    public void GoToArena()
    {
        var database = Traverse.Create(FindObjectOfType(AccessTools.TypeByName("Database")));
        database.Field("levelToLoad").SetValue("Arena");
        database.Field("doorToEnter").SetValue("Exit_Main");
        safe.Clear();
        toArena = true;
        Application.LoadLevel("middleman");
    }

    // Sends the arena's own fights home, so that only what the player picks turns up and it drops loot as usual.
    private void EmptyArena()
    {
        var ground = FindObjectOfType(AccessTools.TypeByName("MotherBrain_Ground"));
        if (!ground) return;
        var brain = Traverse.Create(ground);
        if (!brain.Field("arenaManager").GetValue<UnityEngine.Object>() || brain.Field("autoPilot").GetValue<bool>()) return;
        toArena = false;
        foreach (var fighter in FindObjectsOfType(AccessTools.TypeByName("Target")).Cast<Component>()) fighter.gameObject.SetActive(false);
        brain.Field("arenaManager").GetValue<Behaviour>().enabled = false;
        brain.Field("arenaManager").SetValue(null);
        StartCoroutine(Announce(brain));
    }

    // The game keeps a list of everyone in the level. New ones are in it after their first frame.
    private static IEnumerator Announce(Traverse brain)
    {
        yield return null;
        var type = AccessTools.TypeByName("Target");
        var all = FindObjectsOfType(type);
        var list = Array.CreateInstance(type, all.Length);
        for (var i = 0; i < all.Length; i++) list.SetValue(all[i], i);
        brain.Field("targetArray").SetValue(list);
    }

    // A free spot on walkable ground, tried in a circle around the player.
    private static Vector3 Place(Vector3 player, float distance)
    {
        var start = UnityEngine.Random.Range(0, 360);
        for (var i = 0; i < 12; i++)
        {
            UnityEngine.AI.NavMeshHit hit;
            var spot = player + Quaternion.Euler(0, start + i * 30, 0) * Vector3.forward * distance;
            // Reachable in a straight line, so nobody ends up behind a wall or on a roof.
            if (!UnityEngine.AI.NavMesh.Raycast(player, spot, out hit, UnityEngine.AI.NavMesh.AllAreas)) return spot;
        }
        return player;
    }
}

/// <summary>Marks what this mod made, for the limit and for clearing up.</summary>
public class Spawned : MonoBehaviour
{
}

/// <summary>The list of enemies, by kind.</summary>
public class EnemyPanel : Panel
{
    // Left out: helpers that only work together with their boss, and everyone who isn't an enemy.
    private static readonly string[][] Kinds =
    {
        new[] { "Goblins", "goblin:Goblin", "goblinarcher:Goblin Archer", "goblinshaman:Goblin Shaman", "goblin_heavy:Goblin Brute", "goblinarcher2:Elite Goblin Archer", "goblinshaman2:Elite Goblin Shaman", "goblin_heavy2:Elite Goblin Brute" },
        new[] { "Humans", "bandit:Bandit", "bandit_archer:Bandit Archer", "bandit_mage:Bandit Mage", "bandit_leader:Bandit Leader", "bandit2:Elite Bandit", "bandit_archer2:Elite Bandit Archer", "bandit_mage2:Elite Bandit Mage", "bandit_leader2:Elite Bandit Leader", "ninja_enemyadd:Ninja", "villagesoldier:Guard", "villageknight:Knight" },
        new[] { "Undead", "enemyskeleton:Skeleton", "enemyskeleton_mace:Skeleton with Mace", "enemyskeletonarcher:Skeleton Archer", "enemyskeletonmage:Skeleton Mage", "enemyskeleton_heavy:Heavy Skeleton", "skeletonhealer:Skeleton Healer", "blackskeleton:Black Skeleton", "blackskeletonarcher:Black Skeleton Archer", "blackskeletonhealer:Black Skeleton Healer", "blackskeleton_heavy:Heavy Black Skeleton", "mummy:Mummy" },
        new[] { "Beasts", "enemywolf:Wolf", "enemywolf2:Dire Wolf", "bat:Bat", "bat2:Cave Bat", "bat3:Giant Bat", "scorpion:Scorpion", "spider_jumperwebber:Web Spider", "spider_poisonspitter:Poison Spider", "spider_jumperwebber2:Elite Web Spider", "spider_poisonspitter2:Elite Poison Spider", "lizardman:Lizardman" },
        new[] { "Monsters", "slime:Slime", "slime_divider:Splitting Slime", "slime_dividerflame:Flame Slime", "wyrm:Wyrm", "wyrm_babyfrost:Young Frost Wyrm", "cyclops:Cyclops", "cyclops2:Elder Cyclops", "frostgiant:Frost Giant", "frostgiant_archer:Frost Giant Archer" },
        new[] { "Bosses", "boarrider:Boar Rider", "slime_boss:Giant Slime", "spider_boss:Spider Queen", "wyrm_frost:Frost Wyrm", "golem:Golem", "frostgiant_mage:Frost Giant Mage", "trainingdummy:Training Dummy" }
    };

    private static int kind;
    private string note = "Click an enemy to fight it. Click again for more of them.";

    private void Start()
    {
        Title = "Enemies";
    }

    /// <summary>Every model in the list, for tests.</summary>
    public static string[] Models()
    {
        return Kinds.SelectMany(k => k.Skip(1)).Select(e => e.Split(':')[0]).ToArray();
    }

    protected override void Draw()
    {
        for (var i = 0; i < Kinds.Length; i++)
            if (Tab(new Rect(170 + i * 128, 4, 124, 36), Kinds[i][0], i % 3, i == kind)) kind = i;

        var names = Kinds[kind].Skip(1).ToArray();
        const int columns = 3;
        float width = (Width - 68) / columns;
        for (var i = 0; i < names.Length; i++)
        {
            var name = names[i].Split(':');
            if (!Button(new Rect(34 + i % columns * width, 78 + i / columns * 84, width - 12, 70), name[1], false, 26)) continue;
            note = EnemyPlugin.Me.Spawn(name[0]) ? name[1] + " is waiting. Close this window to fight." : "That is enough for now. The limit is in the settings.";
        }
        if (Button(new Rect(Width - 270, 556, 220, 56), "Go to the arena", false, 24))
        {
            Close();
            EnemyPlugin.Me.GoToArena();
            return;
        }
        Write(new Rect(40, 548, Width - 330, 140), note, 26, Ink, TextAnchor.MiddleLeft, true);

        var spawned = FindObjectsOfType(typeof(Spawned)).Cast<Spawned>().ToArray();
        if (!Button(new Rect(Width - 270, 624, 220, 56), "Remove all (" + spawned.Length + ")", false, 24, spawned.Length > 0)) return;
        foreach (var one in spawned)
        {
            // The way the game itself takes someone out of the level: with shadow, and off its list.
            var target = one.GetComponent("Target");
            ((MonoBehaviour)target).StartCoroutine((IEnumerator)AccessTools.Method(target.GetType(), "despawn").Invoke(target, null));
        }
        note = "All gone.";
    }
}
