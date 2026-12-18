using System.Collections.Generic;
using UnityEngine;

// Spawner de monstros: pontos fixos, cavaleiros do castelo, spawn aleatório
// fora da vila, spawn em massa / elite / lendário. Prefabs em
// Resources/Prefabs/Monsters/<tipo>; sem prefab, usa um placeholder
// (cápsula/esfera com a cor do tipo) para o jogo não travar.
public class SpawnSystem : MonoBehaviour
{
    public List<EnemyAI> Enemies = new List<EnemyAI>();

    public static readonly string[] NormalTypes =
        { "slime", "goblin", "morcego", "lobo", "orc", "golem", "esqueleto", "bruxa", "aranha", "troll", "knight",
          "javali", "serpente", "minotauro", "necromante", "golemgelo", "vampiro" };

    // Pesos do spawn aleatório (HTML v15): slime .22, goblin .16, morcego .10,
    // lobo .10, orc .08, golem .06, esqueleto .08, bruxa .08, aranha .07, troll .05.
    static readonly string[] RandomTypes =
        { "slime", "goblin", "morcego", "lobo", "orc", "golem", "esqueleto", "bruxa", "aranha", "troll",
          "javali", "serpente", "minotauro", "necromante", "golemgelo", "vampiro" };
    static readonly float[] RandomWeights =
        { 0.16f, 0.12f, 0.08f, 0.08f, 0.07f, 0.05f, 0.07f, 0.07f, 0.06f, 0.04f,
          0.05f, 0.04f, 0.03f, 0.03f, 0.02f, 0.03f };

    float _spawnT = 2f;
    float _knightT = 30f;

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsPaused || gm.IsGameOver) return;
        // Spawn ambiente só na Vila; nas ilhas quem manda é a onda do mapa.
        if (gm.ActivePlayer != null && Islands.MapIdAt(gm.ActivePlayer.transform.position) != "vila") return;
        _spawnT -= Time.deltaTime;
        if (_spawnT <= 0f)
        {
            _spawnT = 3.5f;
            int n = 0;
            foreach (EnemyAI e in Enemies)
                if (e != null && !e.IsDying && e.Data != null && e.Data.type != "knight" && !e.IsFriendly) n++;
            if (n < 14) SpawnRandom();
        }
        _knightT -= Time.deltaTime;
        if (_knightT <= 0f)
        {
            _knightT = 35f;
            int k = 0;
            foreach (EnemyAI e in Enemies)
                if (e != null && !e.IsDying && e.Data != null && e.Data.type == "knight") k++;
            if (k < 3)
            {
                MonstersFile mf = GameData.LoadMonsters();
                if (mf != null && mf.castleKnights != null && mf.castleKnights.Length > 0)
                {
                    KnightSpot s = mf.castleKnights[Random.Range(0, mf.castleKnights.Length)];
                    SpawnEnemy("knight", new Vector3(s.x, 0f, s.z));
                }
            }
        }
    }

    public static int TierForLevel(int level)
    {
        if (level >= 50) return 4;
        if (level >= 25) return 3;
        if (level >= 10) return 2;
        return 1;
    }

    public GameObject SpawnEnemy(string type, Vector3 pos, float hpMult = 1f, int tierOverride = 0)
    {
        MonstersFile mf = GameData.LoadMonsters();
        MonsterData data = mf != null ? mf.GetMonster(type) : null;
        if (data == null) { type = "lobo"; data = mf != null ? mf.GetMonster(type) : null; }
        if (data == null)
        {
            Debug.LogError("[SpawnSystem] monsters.json não carregado; não dá para spawnar " + type);
            return null;
        }

        bool isBoss = mf.IsBossType(type);
        int level = GameManager.Instance != null && GameManager.Instance.Levels != null
            ? GameManager.Instance.Levels.Level : 1;
        int tier = tierOverride > 0 ? tierOverride : (isBoss ? 1 : TierForLevel(level));

        GameObject prefab = Resources.Load<GameObject>("Prefabs/Monsters/" + type);
        GameObject go = prefab != null
            ? Instantiate(prefab, pos, Quaternion.identity)
            : CreatePlaceholder(type, data, pos);
        go.name = data.name + " (" + type + ")";
        MaterialAudit.FixHierarchy(go); // v24: textura bugada nunca magenta

        EnemyAI ai = go.GetComponent<EnemyAI>();
        if (ai == null) ai = go.AddComponent<EnemyAI>();
        ai.Setup(data, hpMult, tier, isBoss);
        // Bosses grandes (HTML): dragão, rainha e rei troll com escala 1.6.
        if (type == "dragao" || type == "rainha" || type == "reitroll")
            go.transform.localScale *= 1.6f;
        if (!Enemies.Contains(ai)) Enemies.Add(ai);
        return go;
    }

    // Mini-boss/chefão temático das ondas: maior, tingido, nome flutuante.
    public EnemyAI SpawnThemed(string type, Vector3 pos, float hpMult, int tier,
        float scale, Color tint, string displayName, float dmgMult, bool bossBar)
    {
        GameObject go = SpawnEnemy(type, pos, hpMult, tier);
        if (go == null) return null;
        EnemyAI ai = go.GetComponent<EnemyAI>();
        if (ai == null) return null;
        ai.IsBoss = bossBar;
        ai.SetThemed(tint, scale, displayName, dmgMult);
        go.name = displayName;
        return ai;
    }

    GameObject CreatePlaceholder(string type, MonsterData data, Vector3 pos)
    {
        GameObject go = GameObject.CreatePrimitive(
            type == "slime" ? PrimitiveType.Sphere : PrimitiveType.Capsule);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(
            Mathf.Max(0.6f, data.radius * 2f), data.height * 0.6f, Mathf.Max(0.6f, data.radius * 2f));
        Color c = Color.gray;
        switch (type)
        {
            case "slime": c = new Color(0.3f, 0.85f, 0.4f); break;
            case "goblin": c = new Color(0.47f, 0.71f, 0.25f); break;
            case "knight": c = new Color(0.25f, 0.25f, 0.3f); break;
            case "morcego": c = new Color(0.35f, 0.2f, 0.5f); break;
            case "lobo": c = new Color(0.55f, 0.55f, 0.6f); break;
            case "orc": c = new Color(0.3f, 0.55f, 0.3f); break;
            case "golem": c = new Color(0.5f, 0.5f, 0.55f); break;
            case "colosso": c = new Color(0.35f, 0.35f, 0.4f); break;
            case "dragao": c = new Color(0.9f, 0.3f, 0.15f); break;
            case "rainha": c = new Color(0.6f, 0.2f, 0.6f); break;
            case "reitroll": c = new Color(0.4f, 0.55f, 0.35f); break;
            case "esqueleto": c = new Color(0.9f, 0.9f, 0.85f); break;
            case "bruxa": c = new Color(0.5f, 0.2f, 0.7f); break;
            case "aranha": c = new Color(0.2f, 0.2f, 0.2f); break;
            case "troll": c = new Color(0.35f, 0.5f, 0.3f); break;
            case "javali": c = new Color(0.45f, 0.3f, 0.2f); break;
            case "serpente": c = new Color(0.2f, 0.65f, 0.35f); break;
            case "minotauro": c = new Color(0.55f, 0.35f, 0.25f); break;
            case "necromante": c = new Color(0.25f, 0.15f, 0.4f); break;
            case "golemgelo": c = new Color(0.65f, 0.85f, 1f); break;
            case "vampiro": c = new Color(0.35f, 0.1f, 0.2f); break;
            case "hidra": c = new Color(0.15f, 0.6f, 0.5f); break;
            case "lich": c = new Color(0.7f, 0.75f, 0.85f); break;
            case "fenix": c = new Color(1f, 0.5f, 0.1f); break;
            case "tita": c = new Color(0.4f, 0.35f, 0.3f); break;
        }
        var rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            Shader s = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (s == null) s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            rend.material = new Material(s) { color = c };
        }
        return go;
    }

    public void SpawnFixedSpots()
    {
        MonstersFile mf = GameData.LoadMonsters();
        if (mf == null || mf.fixedSpots == null) return;
        foreach (FixedSpot s in mf.fixedSpots)
            SpawnEnemy(s.type, new Vector3(s.x, 0f, s.z), s.hpMult);
    }

    // Cavaleiros iniciais do castelo (HTML: 3 — (-10,-56), (10,-56), (0,-56)).
    public void SpawnCastleKnights()
    {
        SpawnEnemy("knight", new Vector3(-10f, 0f, -56f));
        SpawnEnemy("knight", new Vector3(10f, 0f, -56f));
        SpawnEnemy("knight", new Vector3(0f, 0f, -56f));
    }

    // População inicial aleatória (HTML: 12).
    public void InitialRandom(int count = 12)
    {
        for (int i = 0; i < count; i++) SpawnRandom();
    }

    public bool SpawnRandom()
    {
        GameManager gm = GameManager.Instance;
        Vector3 playerPos = gm != null && gm.ActivePlayer != null
            ? gm.ActivePlayer.transform.position : Vector3.zero;
        float world = gm != null ? gm.WorldBound : 76f;
        float safe = gm != null ? gm.SafeRadius : 38f;
        for (int t = 0; t < 30; t++)
        {
            float x = Random.Range(-world + 3f, world - 3f);
            float z = Random.Range(-world + 3f, world - 3f);
            if (new Vector2(x, z).magnitude < safe + 4f) continue;
            if (x > -22f && x < 22f && z < -44f) continue; // não dentro do castelo
            if (Vector2.Distance(new Vector2(x, z), new Vector2(playerPos.x, playerPos.z)) < 26f) continue;
            SpawnEnemy(PickRandomType(), new Vector3(x, 0f, z));
            return true;
        }
        return false;
    }

    static string PickRandomType()
    {
        float r = Random.value;
        float acc = 0f;
        for (int i = 0; i < RandomTypes.Length; i++)
        {
            acc += RandomWeights[i];
            if (r < acc) return RandomTypes[i];
        }
        return "troll";
    }

    // Spawn em massa: tipos aleatórios entre os 11 normais, raio 45-70 fora da vila.
    public int SpawnMass(int n, string type = null, int tierOverride = 0)
    {
        n = Mathf.Max(1, n);
        int made = 0;
        GameManager gm = GameManager.Instance;
        float world = gm != null ? gm.WorldBound : 76f;
        float safe = gm != null ? gm.SafeRadius : 38f;
        MonstersFile mf = GameData.LoadMonsters();
        for (int i = 0; i < n; i++)
        {
            string t = (type != null && mf != null && mf.GetMonster(type) != null)
                ? type : NormalTypes[Random.Range(0, NormalTypes.Length)];
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = 45f + Random.Range(0f, 25f);
            float x = Mathf.Clamp(Mathf.Cos(a) * r, -world + 3f, world - 3f);
            float z = Mathf.Clamp(Mathf.Sin(a) * r, -world + 3f, world - 3f);
            if (new Vector2(x, z).magnitude < safe + 4f) continue;
            SpawnEnemy(t, new Vector3(x, 0f, z), 1f, tierOverride);
            made++;
        }
        return made;
    }

    public int SpawnElite(int n = 5) => SpawnMass(n, null, 3);      // 5 de tier 3
    public int SpawnLegendary(int n = 3) => SpawnMass(n, null, 4);  // 3 de tier 4

    public void RemoveEnemy(EnemyAI e)
    {
        if (e != null) Enemies.Remove(e);
    }

    // awardRewards=false no RestartGame (limpeza silenciosa, sem XP/ouro).
    public void KillAll(bool awardRewards = true)
    {
        foreach (EnemyAI e in new List<EnemyAI>(Enemies))
        {
            if (e == null) continue;
            if (awardRewards) e.Die(true);
            else Object.Destroy(e.gameObject);
        }
        if (!awardRewards) Enemies.Clear();
    }
}
