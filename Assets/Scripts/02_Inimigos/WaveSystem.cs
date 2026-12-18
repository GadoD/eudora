using System.Collections.Generic;
using UnityEngine;

// Ondas por mapa (paridade com o navegador v17/v18):
// em cada mapa, mate todos os monstros da onda -> surgem 3 mini-bosses
// temáticos -> depois deles vem o CHEFÃO do mapa. Matou o chefão:
// recompensa grande + item lendário e a onda recomeça mais forte.
// Só monstros marcados (WaveTag) contam; spawns ambiente/admin não quebram.
public class WaveSystem : MonoBehaviour
{
    public static WaveSystem Instance;

    class MiniDef { public string name, type; public Color tint; public float hp, dmg, scale; }
    class MapDef
    {
        public string id;
        public int quota, tier;
        public string[] types;
        public MiniDef[] mini;
        public string bossName, bossType, legName, legType;
        public Color legTint;
        public float legScale = 1.9f;
        public Color bossTint;
        public float bossHp, bossDmg, bossScale;
    }
    class WaveState
    {
        public int wave = 1;
        public string phase = "monstros"; // monstros | mini | chefao | lendario
        public bool forceLegendary;
        public int killed, miniKilled;
        public bool started;
        public string pending;
        public float pendingT;
    }

    static readonly Dictionary<string, MapDef> Maps = new Dictionary<string, MapDef>
    {
        { "vila", new MapDef { id = "vila", quota = 12, tier = 1,
            types = new[] { "slime", "goblin", "lobo", "orc", "esqueleto", "morcego", "aranha", "bruxa", "javali", "serpente" },
            mini = new[]
            {
                new MiniDef { name = "Goblin Rei da Estrada", type = "goblin", tint = new Color(0.47f, 0.71f, 0.25f), hp = 6f, dmg = 1.6f, scale = 1.7f },
                new MiniDef { name = "Lobo Alfa da Vila", type = "lobo", tint = new Color(0.67f, 0.67f, 0.67f), hp = 6f, dmg = 1.6f, scale = 1.7f },
                new MiniDef { name = "Orc Capitão", type = "orc", tint = new Color(0.35f, 0.54f, 0.23f), hp = 7f, dmg = 1.7f, scale = 1.8f },
            },
            bossName = "👑 Rei Troll Ancestral", bossType = "reitroll",
            bossTint = new Color(0.48f, 0.35f, 0.23f), bossHp = 1.6f, bossDmg = 1.4f, bossScale = 1.25f, legName = "⭐ Colosso Ancestral Dourado", legType = "colosso", legTint = new Color(1f, 0.82f, 0.25f), legScale = 1.7f } },
        { "gelo", new MapDef { id = "gelo", quota = 10, tier = 2,
            types = new[] { "lobo", "golemgelo", "morcego", "esqueleto" },
            mini = new[]
            {
                new MiniDef { name = "Lobo Glacial Alfa", type = "lobo", tint = new Color(0.62f, 0.85f, 1f), hp = 7f, dmg = 1.7f, scale = 1.8f },
                new MiniDef { name = "Golem de Gelo Ancião", type = "golemgelo", tint = new Color(0.81f, 0.92f, 1f), hp = 6f, dmg = 1.7f, scale = 1.7f },
                new MiniDef { name = "Esqueleto Congelado", type = "esqueleto", tint = new Color(0.75f, 0.9f, 1f), hp = 8f, dmg = 1.8f, scale = 1.9f },
            },
            bossName = "❄ Titã de Gelo", bossType = "golemgelo",
            bossTint = new Color(0.62f, 0.88f, 1f), bossHp = 9f, bossDmg = 2.2f, bossScale = 2.6f, legName = "⭐ Dragão de Gelo Eterno", legType = "dragao", legTint = new Color(0.7f, 0.95f, 1f), legScale = 1.9f } },
        { "vulcao", new MapDef { id = "vulcao", quota = 10, tier = 3,
            types = new[] { "orc", "golem", "troll", "bruxa", "minotauro" },
            mini = new[]
            {
                new MiniDef { name = "Orc das Brasas", type = "orc", tint = new Color(1f, 0.42f, 0.16f), hp = 7f, dmg = 1.8f, scale = 1.8f },
                new MiniDef { name = "Bruxa da Lava", type = "bruxa", tint = new Color(1f, 0.54f, 0.23f), hp = 8f, dmg = 1.9f, scale = 1.9f },
                new MiniDef { name = "Troll de Obsidiana", type = "troll", tint = new Color(0.18f, 0.13f, 0.13f), hp = 6f, dmg = 1.8f, scale = 1.7f },
            },
            bossName = "🌋 Dragão de Cinzas", bossType = "dragao",
            bossTint = new Color(1f, 0.35f, 0.1f), bossHp = 1.8f, bossDmg = 1.5f, bossScale = 1.3f, legName = "⭐ Fênix de Brasas Primordial", legType = "fenix", legTint = new Color(1f, 0.55f, 0.1f), legScale = 2.2f } },
        { "sombria", new MapDef { id = "sombria", quota = 10, tier = 3,
            types = new[] { "esqueleto", "bruxa", "aranha", "knight", "necromante", "vampiro" },
            mini = new[]
            {
                new MiniDef { name = "Cavaleiro Sem Cabeça", type = "knight", tint = new Color(0.69f, 0.24f, 1f), hp = 6f, dmg = 1.8f, scale = 1.8f },
                new MiniDef { name = "Aranha Viúva Sombria", type = "aranha", tint = new Color(0.43f, 0.2f, 0.84f), hp = 8f, dmg = 1.9f, scale = 2f },
                new MiniDef { name = "Bruxa da Névoa", type = "bruxa", tint = new Color(0.48f, 0.16f, 1f), hp = 8f, dmg = 1.9f, scale = 1.9f },
            },
            bossName = "🌑 Lich Sombrio", bossType = "lich",
            bossTint = new Color(0.69f, 0.24f, 1f), bossHp = 5f, bossDmg = 2.3f, bossScale = 2.2f, legName = "⭐ Lich Rei das Sombras", legType = "lich", legTint = new Color(0.85f, 0.3f, 1f), legScale = 2.6f } },
        { "floresta", new MapDef { id = "floresta", quota = 10, tier = 2,
            types = new[] { "lobo", "javali", "serpente", "aranha", "bruxa" },
            mini = new[]
            {
                new MiniDef { name = "Javali Rei da Mata", type = "javali", tint = new Color(0.4f, 0.7f, 0.3f), hp = 7f, dmg = 1.7f, scale = 1.9f },
                new MiniDef { name = "Serpente Anciã", type = "serpente", tint = new Color(0.2f, 0.85f, 0.45f), hp = 8f, dmg = 1.8f, scale = 1.9f },
                new MiniDef { name = "Bruxa da Floresta", type = "bruxa", tint = new Color(0.3f, 0.9f, 0.5f), hp = 8f, dmg = 1.9f, scale = 1.9f },
            },
            bossName = "🌳 Hidra da Floresta", bossType = "hidra",
            bossTint = new Color(0.2f, 0.8f, 0.4f), bossHp = 3.5f, bossDmg = 2f, bossScale = 1.8f,
            legName = "⭐ Guardião Primordial da Mata", legType = "tita", legTint = new Color(0.4f, 1f, 0.5f), legScale = 2.2f } },
        { "deserto", new MapDef { id = "deserto", quota = 10, tier = 3,
            types = new[] { "esqueleto", "serpente", "minotauro", "goblin" },
            mini = new[]
            {
                new MiniDef { name = "Minotauro das Dunas", type = "minotauro", tint = new Color(0.9f, 0.7f, 0.35f), hp = 7f, dmg = 1.9f, scale = 1.9f },
                new MiniDef { name = "Esqueleto Faraó", type = "esqueleto", tint = new Color(1f, 0.85f, 0.4f), hp = 8f, dmg = 1.9f, scale = 1.9f },
                new MiniDef { name = "Serpente do Deserto", type = "serpente", tint = new Color(0.95f, 0.75f, 0.3f), hp = 8f, dmg = 2f, scale = 2f },
            },
            bossName = "🏜 Titã das Areias", bossType = "tita",
            bossTint = new Color(0.9f, 0.72f, 0.4f), bossHp = 3.5f, bossDmg = 2.2f, bossScale = 1.9f,
            legName = "⭐ Faraó Eterno", legType = "lich", legTint = new Color(1f, 0.85f, 0.3f), legScale = 2.6f } },
        { "cristal", new MapDef { id = "cristal", quota = 10, tier = 3,
            types = new[] { "golem", "golemgelo", "morcego", "necromante" },
            mini = new[]
            {
                new MiniDef { name = "Golem de Cristal", type = "golem", tint = new Color(0.4f, 0.95f, 0.95f), hp = 7f, dmg = 1.9f, scale = 1.9f },
                new MiniDef { name = "Necromante Prismático", type = "necromante", tint = new Color(0.75f, 0.5f, 1f), hp = 8f, dmg = 2f, scale = 1.9f },
                new MiniDef { name = "Morcego de Vidro", type = "morcego", tint = new Color(0.6f, 0.95f, 1f), hp = 9f, dmg = 2f, scale = 2.1f },
            },
            bossName = "💎 Colosso de Cristal", bossType = "colosso",
            bossTint = new Color(0.4f, 0.95f, 0.95f), bossHp = 3f, bossDmg = 2.2f, bossScale = 1.7f,
            legName = "⭐ Dragão Prisma", legType = "dragao", legTint = new Color(0.6f, 0.95f, 1f), legScale = 1.9f } },
        { "cemiterio", new MapDef { id = "cemiterio", quota = 10, tier = 4,
            types = new[] { "esqueleto", "vampiro", "necromante", "bruxa", "morcego" },
            mini = new[]
            {
                new MiniDef { name = "Vampiro Ancião", type = "vampiro", tint = new Color(0.8f, 0.2f, 0.3f), hp = 8f, dmg = 2f, scale = 1.9f },
                new MiniDef { name = "Necromante Supremo", type = "necromante", tint = new Color(0.5f, 1f, 0.6f), hp = 8f, dmg = 2.1f, scale = 1.9f },
                new MiniDef { name = "Cavaleiro da Morte", type = "knight", tint = new Color(0.4f, 0.9f, 0.5f), hp = 7f, dmg = 2.1f, scale = 2f },
            },
            bossName = "⚰ Rainha dos Mortos", bossType = "rainha",
            bossTint = new Color(0.5f, 0.95f, 0.6f), bossHp = 4f, bossDmg = 2.4f, bossScale = 1.8f,
            legName = "⭐ Ceifador Ancestral", legType = "lich", legTint = new Color(0.5f, 1f, 0.6f), legScale = 2.8f } },
    };

    readonly Dictionary<string, WaveState> _waves = new Dictionary<string, WaveState>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<WaveSystem>() == null)
            new GameObject("WaveSystem").AddComponent<WaveSystem>();
    }

    void Awake()
    {
        Instance = this;
        ResetAll();
    }

    void Start()
    {
        // A onda da Vila já começa com o jogo.
        EnsureWave("vila");
    }

    public void ResetAll()
    {
        _waves.Clear();
        foreach (string id in Maps.Keys) _waves[id] = new WaveState();
    }

    WaveState State(string mapId)
    {
        if (!_waves.TryGetValue(mapId, out WaveState w))
        {
            w = new WaveState();
            _waves[mapId] = w;
        }
        return w;
    }

    public void EnsureWave(string mapId)
    {
        if (!Maps.ContainsKey(mapId)) return;
        WaveState w = State(mapId);
        if (w.started) return;
        w.started = true;
        SpawnWaveMonsters(mapId);
    }

    Vector3 SpawnPos(string mapId)
    {
        if (mapId == "vila")
        {
            for (int t = 0; t < 30; t++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(46f, 68f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (p.x > -22f && p.x < 22f && p.z < -44f) continue; // fora do castelo
                return p;
            }
            return new Vector3(55f, 0f, 55f);
        }
        IslandDef d = Islands.Get(mapId);
        float ang = Random.Range(0f, Mathf.PI * 2f);
        float rr = Random.Range(18f, 36f);
        return d.center + new Vector3(Mathf.Cos(ang) * rr, 0f, Mathf.Sin(ang) * rr);
    }

    void SpawnWaveMonsters(string mapId)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Spawner == null) return;
        MapDef map = Maps[mapId];
        WaveState w = State(mapId);
        float hpMult = 1f + (w.wave - 1) * 0.35f;
        for (int i = 0; i < map.quota; i++)
        {
            string type = map.types[Random.Range(0, map.types.Length)];
            GameObject go = gm.Spawner.SpawnEnemy(type, SpawnPos(mapId), hpMult, map.tier);
            EnemyAI ai = go != null ? go.GetComponent<EnemyAI>() : null;
            if (ai != null) { ai.MapId = mapId; ai.WaveTag = "monstros"; }
        }
        UiBridge.Toast("🎯 " + Islands.MapName(mapId) + " — Onda " + w.wave +
            ": derrote " + map.quota + " monstros!");
    }

    void SpawnMiniBosses(string mapId)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Spawner == null) return;
        MapDef map = Maps[mapId];
        WaveState w = State(mapId);
        w.phase = "mini";
        float hpMult = 1f + (w.wave - 1) * 0.35f;
        foreach (MiniDef m in map.mini)
        {
            EnemyAI ai = gm.Spawner.SpawnThemed(m.type, SpawnPos(mapId), m.hp * hpMult,
                map.tier, m.scale, m.tint, m.name, m.dmg, true);
            if (ai != null) { ai.MapId = mapId; ai.WaveTag = "mini"; }
        }
        UiBridge.Toast("⚔ 3 MINI-BOSSES surgiram em " + Islands.MapName(mapId) + "!");
    }

    void SpawnMapBoss(string mapId)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Spawner == null) return;
        MapDef map = Maps[mapId];
        WaveState w = State(mapId);
        w.phase = "chefao";
        float hpMult = 1f + (w.wave - 1) * 0.35f;
        Vector3 pos = mapId == "vila" ? new Vector3(0f, 0f, -48f)
            : Islands.Get(mapId).center + new Vector3(0f, 0f, -18f);
        EnemyAI ai = gm.Spawner.SpawnThemed(map.bossType, pos, map.bossHp * hpMult,
            map.tier, map.bossScale, map.bossTint, map.bossName, map.bossDmg, true);
        if (ai != null) { ai.MapId = mapId; ai.WaveTag = "chefao"; }
        UiBridge.Toast("👑 CHEFÃO de " + Islands.MapName(mapId) + ": " + map.bossName + "!");
    }

    // Chamado pelo GameManager quando qualquer inimigo morre.
    public void OnKill(EnemyAI e)
    {
        if (e == null || string.IsNullOrEmpty(e.WaveTag) || string.IsNullOrEmpty(e.MapId)) return;
        if (!Maps.TryGetValue(e.MapId, out MapDef map)) return;
        WaveState w = State(e.MapId);
        GameManager gm = GameManager.Instance;

        if (e.WaveTag == "monstros" && w.phase == "monstros")
        {
            w.killed++;
            if (w.killed >= map.quota && w.pending == null)
            {
                w.pending = "mini"; w.pendingT = 2.5f;
                UiBridge.Toast("⚔ Monstros da onda derrotados! Os mini-bosses estão vindo…");
            }
        }
        else if (e.WaveTag == "mini" && w.phase == "mini")
        {
            w.miniKilled++;
            if (w.miniKilled >= 3 && w.pending == null)
            {
                w.pending = "chefao"; w.pendingT = 2.5f;
                UiBridge.Toast("👑 O CHEFÃO de " + Islands.MapName(e.MapId) + " está vindo…");
            }
        }
        else if (e.WaveTag == "chefao" && w.phase == "chefao")
        {
            int goldBonus = 800 * w.wave;
            int xpBonus = 600 * w.wave;
            if (gm != null) { gm.AddGold(goldBonus); gm.GainXP(xpBonus); }
            UiBridge.Toast("🏆 " + map.bossName + " derrotado! +" + goldBonus +
                " ouro, +" + xpBonus + " XP");
            // 15% de chance: nasce o MONSTRO LENDÁRIO (HP = 5x o do chefão).
            if (w.forceLegendary || Random.value < 0.15f)
            {
                w.forceLegendary = false;
                w.pending = "lendario"; w.pendingT = 3f;
                UiBridge.Toast("⭐⭐⭐ A terra treme… algo LENDÁRIO despertou em " +
                    Islands.MapName(e.MapId) + "! (15% de chance — aconteceu!)");
            }
            else
            {
                UiBridge.Toast("🍀 Sem lendário desta vez (15% de chance após o chefão).");
                FinishWave(w);
            }
        }
        else if (e.WaveTag == "lendario" && w.phase == "lendario")
        {
            int goldBonus = 3000 * w.wave;
            int xpBonus = 2500 * w.wave;
            if (gm != null) { gm.AddGold(goldBonus); gm.GainXP(xpBonus); }
            UiBridge.Toast("⭐🏆 LENDÁRIO derrotado! +" + goldBonus + " ouro, +" + xpBonus + " XP!");
            FinishWave(w);
        }
    }

    void FinishWave(WaveState w)
    {
        w.wave++;
        w.phase = "monstros";
        w.killed = 0;
        w.miniKilled = 0;
        w.pending = "onda"; w.pendingT = 4f;
    }

    // HP exato do chefão do mapa na onda atual (para o lendário = 5x).
    float BossHpValue(MapDef map, WaveState w)
    {
        MonstersFile mf = GameData.LoadMonsters();
        MonsterData data = mf != null ? mf.GetMonster(map.bossType) : null;
        float baseHp = data != null ? data.hp : 1000f;
        GameManager gm = GameManager.Instance;
        float diff = gm != null && gm.Difficulty != null ? gm.Difficulty.MonsterHpMult : 1f;
        return baseHp * map.bossHp * (1f + (w.wave - 1) * 0.35f) * diff * map.tier;
    }

    public void SpawnLegendary(string mapId)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Spawner == null || !Maps.TryGetValue(mapId, out MapDef map)) return;
        WaveState w = State(mapId);
        w.started = true;
        w.phase = "lendario";
        Vector3 pos = mapId == "vila" ? new Vector3(0f, 0f, -48f)
            : Islands.Get(mapId).center + new Vector3(0f, 0f, -18f);
        EnemyAI ai = gm.Spawner.SpawnThemed(map.legType, pos, 1f, map.tier,
            map.legScale, map.legTint, map.legName, map.bossDmg * 1.6f, true);
        if (ai != null)
        {
            ai.MapId = mapId; ai.WaveTag = "lendario";
            ai.MaxHp = ai.Hp = Mathf.Round(BossHpValue(map, w) * 5f); // 5x HP do chefão
            ai.CreateHpBar();
            ai.AddLegendaryAura(map.legTint);
        }
        UiBridge.Toast("⭐ MONSTRO LENDÁRIO: " + map.legName + " — HP 5x o do chefão!");
    }

    // ---- API para o Admin (F9) ----
    public void AdminSpawnMini(string mapId)
    {
        if (!Maps.ContainsKey(mapId)) return;
        State(mapId).started = true;
        SpawnMiniBosses(mapId);
    }
    public void AdminSpawnBoss(string mapId)
    {
        if (!Maps.ContainsKey(mapId)) return;
        State(mapId).started = true;
        SpawnMapBoss(mapId);
    }
    public void AdminForceLegendary(string mapId)
    {
        if (!Maps.ContainsKey(mapId)) return;
        State(mapId).forceLegendary = true;
        SpawnLegendary(mapId);
    }
    public void AdminSkipPhase(string mapId)
    {
        if (!Maps.TryGetValue(mapId, out MapDef map)) return;
        WaveState w = State(mapId);
        w.started = true;
        if (w.phase == "monstros") { w.killed = map.quota; SpawnMiniBosses(mapId); }
        else if (w.phase == "mini") { w.miniKilled = 3; SpawnMapBoss(mapId); }
        else if (w.phase == "chefao") SpawnLegendary(mapId);
        else FinishWave(w);
    }
    public void AdminSetWave(string mapId, int wave)
    {
        if (!Maps.ContainsKey(mapId)) return;
        WaveState w = State(mapId);
        w.wave = Mathf.Max(1, wave);
        w.phase = "monstros"; w.killed = 0; w.miniKilled = 0; w.started = true;
        SpawnWaveMonsters(mapId);
    }
    public void AdminResetWave(string mapId)
    {
        if (!Maps.ContainsKey(mapId)) return;
        _waves[mapId] = new WaveState { started = true };
        SpawnWaveMonsters(mapId);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.IsGameOver)) return;
        foreach (KeyValuePair<string, WaveState> kv in _waves)
        {
            WaveState w = kv.Value;
            if (w.pending == null) continue;
            w.pendingT -= Time.deltaTime;
            if (w.pendingT > 0f) continue;
            string pending = w.pending;
            w.pending = null;
            if (pending == "mini") SpawnMiniBosses(kv.Key);
            else if (pending == "chefao") SpawnMapBoss(kv.Key);
            else if (pending == "lendario") SpawnLegendary(kv.Key);
            else if (pending == "onda" && w.started) SpawnWaveMonsters(kv.Key);
        }
    }

    public string ObjectiveText(string mapId)
    {
        if (!Maps.TryGetValue(mapId, out MapDef map)) return "";
        WaveState w = State(mapId);
        string head = "🎯 " + Islands.MapName(mapId) + " · Onda " + w.wave + ": ";
        if (!w.started) return head + "entre no mapa para começar";
        if (w.phase == "monstros")
            return head + "monstros " + Mathf.Min(w.killed, map.quota) + "/" + map.quota +
                " → 3 semi-bosses → CHEFÃO → ⭐15% LENDÁRIO";
        if (w.phase == "mini")
            return head + "⚔ mini-bosses " + Mathf.Min(w.miniKilled, 3) + "/3 → CHEFÃO";
        if (w.phase == "lendario")
            return head + "⭐ LENDÁRIO: " + map.legName + " (HP 5x o chefão)!";
        return head + "👑 CHEFÃO: " + map.bossName + "! (15% de lendário depois)";
    }
}
