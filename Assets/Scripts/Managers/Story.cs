using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Сюжет "Печать Рассвета": реплики Старого Хранителя и боссов.
// Тексты пишутся по-английски, перевод в Loc. Диалоги не останавливают игру, Enter пропускает реплику.
public static class Story
{
    public const string Keeper = "Old Keeper";
    public const int ShardsTotal = 4;

    static bool prologueShown;

    // ---------- лобби ----------

    public static void Prologue()
    {
        if (prologueShown) return;
        prologueShown = true;
        Say(Keeper, "So you came, Lantern-bearer. The Seal of Dawn has cracked.");
        Say(Keeper, "Beneath this dungeon sleeps the Void Eye. Its whispers turned the old Keepers into monsters.");
        Say(Keeper, "Break their curse, gather four Seal shards and close the Eye forever.");
        Say(Keeper, "Pick your hero at the Hero Master, then step into the portal.");
    }

    // ---------- этажи ----------

    public static void FloorIntro(int floor)
    {
        Interrupt();
        switch (floor)
        {
            case 1:
                Say(Keeper, "The Forgotten Crypt. The first Keeper fell here, and the dead no longer rest.");
                break;
            case 2:
                Say(Keeper, "Ice swallowed the catacombs the night the Seal cracked. Keep moving or freeze.");
                break;
            case 3:
                Say(Keeper, "The Infernal Citadel burns with the Eye's hunger. Mind the fire.");
                break;
            case 4:
                Say(Keeper, "The Abyss drowned a whole city. Something huge still breathes down here.");
                break;
            default:
                Say(Keeper, "The Void Sanctum. The Eye is waiting beyond these halls.");
                Say(Keeper, "Whatever it whispers to you, do not listen.");
                break;
        }
    }

    // ---------- боссы ----------

    public static void BossIntro(string boss)
    {
        Interrupt();
        string title = RoomManager.BossTitle(boss);
        switch (boss)
        {
            case "CrownedBoar": Say(title, "Who dares enter my kingdom? My crown, my dungeon, MY TRUFFLES!", boss); break;
            case "Necromancer": Say(title, "Another soul for my collection. Don't worry, death is only the beginning.", boss); break;
            case "Dragon": Say(title, "I guarded the Seal for a thousand years. Now I guard only my hunger.", boss); break;
            case "GolemKing": Say(title, "STONE. DOES. NOT. BREAK. You will.", boss); break;
            case "SpiderQueen": Say(title, "Such a pretty little fly... My children are so hungry.", boss); break;
            case "GraveKnight": Say(title, "I was a Keeper once, just like you. The Eye showed me the truth. Kneel.", boss); break;
            case "FrostQueen": Say(title, "Hush. Let the cold take your fear... and then your heart.", boss); break;
            case "Kraken": Say(title, "From the deep I rise. The world above will drown.", boss); break;
            case "DemonLord": Say(title, "The Eye promised me this world. You are just an appetizer.", boss); break;
            case "VoidEye":
                Say(title, "LITTLE LANTERN. I SEE YOU. I HAVE ALWAYS SEEN YOU.", boss);
                break;
        }
    }

    public static void BossPhase(string boss, int phase)
    {
        if (phase < 3) return;
        string title = RoomManager.BossTitle(boss);
        switch (boss)
        {
            case "CrownedBoar": Say(title, "Enough! FEEL MY TUSKS!", boss); break;
            case "Necromancer": Say(title, "Rise, my servants! All of you!", boss); break;
            case "Dragon": Say(title, "Burn! Burn with me!", boss); break;
            case "GolemKing": Say(title, "THE MOUNTAIN... AWAKENS.", boss); break;
            case "SpiderQueen": Say(title, "You will never leave my web!", boss); break;
            case "GraveKnight": Say(title, "Why does the light still burn in you?!", boss); break;
            case "FrostQueen": Say(title, "Then freeze with me, forever!", boss); break;
            case "Kraken": Say(title, "THE DEEP CLAIMS ALL!", boss); break;
            case "DemonLord": Say(title, "I will drag you into the flames myself!", boss); break;
            case "VoidEye": Say(title, "THE DARK IS ETERNAL. YOU ARE NOT.", boss); break;
        }
    }

    public static void BossDefeated(string boss, bool final)
    {
        Interrupt();
        string title = RoomManager.BossTitle(boss);
        switch (boss)
        {
            case "CrownedBoar": Say(title, "My... truffles...", boss); break;
            case "Necromancer": Say(title, "So death... was not the beginning after all...", boss); break;
            case "Dragon": Say(title, "The fire fades... Thank you, Lantern-bearer.", boss); break;
            case "GolemKing": Say(title, "Crumbling... free... at last.", boss); break;
            case "SpiderQueen": Say(title, "My children... run...", boss); break;
            case "GraveKnight": Say(title, "The light... I remember it now. Forgive me.", boss); break;
            case "FrostQueen": Say(title, "Warm... I had forgotten how warm feels.", boss); break;
            case "Kraken": Say(title, "Back... to the deep...", boss); break;
            case "DemonLord": Say(title, "This is not the end! The Eye will...", boss); break;
            case "VoidEye": Say(title, "IMPOSSIBLE... THE LIGHT... IT BURNS...", boss); break;
        }

        if (final) return;
        int shards = DungeonGenerator.Instance != null ? Mathf.Min(ShardsTotal, DungeonGenerator.Instance.usedBosses.Count) : 1;
        if (shards >= ShardsTotal)
            Say(Keeper, "All four Seal shards are yours! The Seal can be restored. Now, to the Eye!");
        else
            Say(Keeper, "The curse is broken. Seal shard " + shards + " of " + ShardsTotal + " is yours. Take the portal.");
    }

    // ---------- конец забега ----------

    public const string Epilogue =
        "The Seal of Dawn is whole again. The Void Eye sleeps, and the Keepers finally rest.\n" +
        "But the dungeon remembers... and one day it will call you back.";

    public const string DeathLine = "The lantern flickers, but it does not go out. Rise again, Lantern-bearer.";

    // ---------- очередь ----------

    public static void Say(string speaker, string line, string portrait = null)
    {
        StoryUI.Get().Enqueue(speaker, line, portrait);
    }

    // важная реплика перебивает всё, что ещё висит в очереди
    public static void Interrupt()
    {
        if (StoryUI.Exists) StoryUI.Get().Clear();
    }

    public static bool Busy { get { return StoryUI.Exists && StoryUI.Get().Busy; } }
}

// Панель диалога внизу экрана: портрет, имя, текст с эффектом печатной машинки
public class StoryUI : MonoBehaviour
{
    class Line { public string speaker, text, portrait; }

    private static StoryUI instance;
    public static bool Exists { get { return instance != null; } }

    private readonly Queue<Line> queue = new Queue<Line>();
    private GameObject panel;
    private Text nameText, bodyText, hintText;
    private Image portrait;
    private Line current;
    private string fullText;
    private float shown;        // сколько символов уже напечатано
    private float holdTimer;    // сколько реплика висит после печати

    public bool Busy { get { return current != null || queue.Count > 0; } }

    public static StoryUI Get()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("StoryUI");
            instance = go.AddComponent<StoryUI>();
            instance.Build();
        }
        return instance;
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        panel = new GameObject("DialogPanel");
        panel.transform.SetParent(transform, false);
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.04f, 0.04f, 0.09f, 0.9f);
        bg.raycastTarget = false;
        RectTransform r = panel.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.anchoredPosition = new Vector2(0, -150);
        r.sizeDelta = new Vector2(1100, 150);

        Image frame = UiKit.MakeImage(panel.transform, "Accent", new Color(1f, 0.8f, 0.35f, 0.9f), 0, 0, 1100, 4);
        frame.raycastTarget = false;

        Image pbg = UiKit.MakeImage(panel.transform, "PortraitBg", new Color(0.12f, 0.1f, 0.2f, 1f), 16, 16, 118, 118);
        pbg.raycastTarget = false;
        portrait = UiKit.MakeImage(panel.transform, "Portrait", Color.white, 22, 22, 106, 106);
        portrait.preserveAspect = true;

        nameText = UiKit.MakeText(panel.transform, "Name", 24, new Color(1f, 0.82f, 0.35f), TextAnchor.UpperLeft, 152, 14, 900, 32);
        nameText.fontStyle = FontStyle.Bold;
        bodyText = UiKit.MakeText(panel.transform, "Body", 22, Color.white, TextAnchor.UpperLeft, 152, 50, 920, 90);
        hintText = UiKit.MakeText(panel.transform, "Hint", 15, new Color(1f, 1f, 1f, 0.45f), TextAnchor.LowerRight, 700, 118, 385, 24);
        hintText.text = "Enter - next";
        panel.SetActive(false);
    }

    public void Enqueue(string speaker, string text, string portraitId)
    {
        queue.Enqueue(new Line { speaker = speaker, text = text, portrait = portraitId });
        if (current == null) Next();
    }

    void Next()
    {
        if (queue.Count == 0)
        {
            current = null;
            panel.SetActive(false);
            return;
        }
        current = queue.Dequeue();
        // перевод заранее: при печати Localizer видит только кусок фразы
        fullText = Loc.Ukrainian ? Loc.T(current.text) : current.text;
        nameText.text = current.speaker;
        bodyText.text = "";
        shown = 0f;
        holdTimer = Mathf.Clamp(fullText.Length * 0.03f, 1.6f, 3.2f);
        portrait.sprite = PortraitFor(current.portrait);
        nameText.color = current.portrait == null ? new Color(1f, 0.82f, 0.35f) : new Color(1f, 0.45f, 0.4f);
        panel.SetActive(true);
    }

    public void Clear()
    {
        queue.Clear();
        current = null;
        if (panel != null) panel.SetActive(false);
    }

    static Sprite PortraitFor(string id)
    {
        if (string.IsNullOrEmpty(id)) return PixelArt.Lantern();
        Color tint;
        return PixelArt.Enemy(id, out tint);
    }

    void Update()
    {
        if (current == null) return;

        bool skip = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        int total = fullText.Length;

        if (shown < total)
        {
            shown += Time.unscaledDeltaTime * 55f;
            if (skip) { shown = total; skip = false; }
            bodyText.text = fullText.Substring(0, Mathf.Min(total, Mathf.FloorToInt(shown)));
            return;
        }

        bodyText.text = fullText;
        holdTimer -= Time.unscaledDeltaTime;
        if (skip || holdTimer <= 0f) Next();
    }
}
