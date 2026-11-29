using System.Collections;
using System.IO;
using UnityEngine;

// Режим разработчика: запуск билда с ключом "-autoshots <папка>" сам проходит короткий сценарий
// (лобби, этаж, бой, боссы) и сохраняет скриншоты для README, затем закрывает игру.
public class AutoShots : MonoBehaviour
{
    static bool started;
    string dir;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (started) return;
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] != "-autoshots") continue;
            started = true;
            GameObject go = new GameObject("AutoShots");
            DontDestroyOnLoad(go);
            AutoShots a = go.AddComponent<AutoShots>();
            a.dir = i + 1 < args.Length ? args[i + 1] : "Screenshots";
            Directory.CreateDirectory(a.dir);
            a.StartCoroutine(a.Run());
            return;
        }
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
        yield return null;
    }

    PlayerController Pc { get { return PlayerController.Instance; } }

    void God()
    {
        if (Pc == null) return;
        Pc.invulnerableUntil = float.MaxValue;
        Pc.currentHealth = Pc.maxHealth;
        Pc.currentEnergy = Pc.maxEnergy;
    }

    void Give(string weapon)
    {
        Inventory inv = Inventory.Instance;
        if (inv == null) return;
        inv.AddWeapon(weapon, true);
        int idx = inv.weapons.IndexOf(weapon);
        if (idx >= 0) inv.EquipWeapon(idx);
    }

    DungeonGenerator.RoomData FindRoom(System.Func<DungeonGenerator.RoomData, bool> pred)
    {
        foreach (var kv in DungeonGenerator.Instance.rooms)
            if (pred(kv.Value)) return kv.Value;
        return null;
    }

    void TeleportTo(DungeonGenerator.RoomData room, Vector2 offset)
    {
        if (room == null || Pc == null) return;
        Vector3 p = room.worldCenter + (Vector3)offset;
        Pc.transform.position = p;
        Pc.StopDash();
        Rigidbody2D rb = Pc.GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = p;
    }

    // стрельба текущим оружием по ближайшему врагу (имитация ЛКМ)
    IEnumerator FireFor(float seconds)
    {
        float t = 0f, cd = 0f;
        while (t < seconds)
        {
            t += Time.deltaTime;
            cd -= Time.deltaTime;
            God();
            Enemy target = null;
            float best = float.MaxValue;
            foreach (Enemy e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(e.transform.position, Pc.transform.position);
                if (d < best) { best = d; target = e; }
            }
            if (target != null && cd <= 0f && Inventory.Instance != null)
            {
                string w = Inventory.Instance.weapons[Inventory.Instance.currentWeaponIndex];
                WeaponData data = GameData.Weapons[w];
                WeaponProfile prof = WeaponProfile.Get(w);
                Vector2 dir = ((Vector2)target.transform.position - (Vector2)Pc.transform.position).normalized;
                for (int i = 0; i < Mathf.Max(1, data.projectiles); i++)
                {
                    Vector2 d = Quaternion.Euler(0, 0, Random.Range(-1f, 1f) * data.spread * 60f) * dir;
                    GameSetup.Instance.SpawnPlayerBullet((Vector2)Pc.transform.position + dir * 0.6f, d, data.damage, data, prof);
                }
                if (WeaponAnimator.Instance != null) WeaponAnimator.Instance.SetWeapon(w);
                cd = Mathf.Max(0.08f, data.fireRate);
            }
            yield return null;
        }
    }

    IEnumerator BossScene(string boss, string shotName, bool kill)
    {
        RoomManager.ForceBoss = boss;
        var bossRoom = FindRoom(r => r.isBossRoom);
        TeleportTo(bossRoom, new Vector2(0, -3f));
        yield return new WaitForSeconds(2.4f);
        God();
        yield return Shot(shotName + "_intro");
        yield return new WaitForSeconds(2.6f);
        yield return FireFor(1.2f);
        yield return Shot(shotName + "_fight");
        if (!kill) yield break;
        // разводим босса и игрока, чтобы портал не появился прямо под игроком
        TeleportTo(bossRoom, new Vector2(0, -3.5f));
        foreach (Boss b in FindObjectsByType<Boss>(FindObjectsSortMode.None))
        {
            b.transform.position = bossRoom.worldCenter + new Vector3(0, 2.5f, 0);
            Enemy e = b.GetComponent<Enemy>();
            if (e != null) e.TakeDamage(99999999);
        }
        yield return new WaitForSeconds(1.6f);
    }

    IEnumerator NextFloor()
    {
        DungeonGenerator.Instance.StartNextFloor();
        yield return new WaitForSeconds(4.6f);
        God();
    }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(3.2f);
        yield return Shot("01_lobby");

        DungeonGenerator.Instance.StartRun();
        yield return new WaitForSeconds(4.8f);
        God();
        yield return Shot("02_floor_intro");

        Give("Tesla");
        var room = FindRoom(r => !r.isStartRoom && !r.isBossRoom && !r.isShopRoom);
        TeleportTo(room, new Vector2(-4f, -2.5f));
        yield return new WaitForSeconds(1.4f);
        yield return FireFor(2.2f);
        yield return Shot("03_combat");

        foreach (WeaponPickup old in FindObjectsByType<WeaponPickup>(FindObjectsSortMode.None)) Destroy(old.gameObject);
        GameObject drop = new GameObject("ShotDrop");
        drop.transform.position = Pc.transform.position + new Vector3(2.2f, 0.4f, 0);
        drop.AddComponent<SpriteRenderer>();
        drop.AddComponent<WeaponPickup>().weaponName = "BlackHole";
        yield return new WaitForSeconds(0.6f);
        yield return Shot("04_weapon_info");
        Destroy(drop);

        Give("Kunai");
        yield return BossScene("GraveKnight", "05_grave_knight", true);
        yield return Shot("06_boss_defeated");

        yield return NextFloor();
        Give("Longbow");
        yield return BossScene("FrostQueen", "07_frost_queen", true);

        yield return NextFloor();
        Give("Halberd");
        yield return BossScene("DemonLord", "08_demon_lord", true);

        yield return NextFloor();
        Give("Tesla");
        yield return BossScene("Kraken", "09_kraken", false);

        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }
}
