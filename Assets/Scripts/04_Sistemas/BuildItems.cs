using System.Collections.Generic;
using UnityEngine;

// Raridade + itens de build dropáveis (paridade com o navegador v17/v18).
// Raridades: 0 Comum, 1 Incomum, 2 Raro, 3 Épico, 4 Lendário.
// No inventário, um item de build é guardado como texto "id|raridade"
// (ex.: "adaga_critica|3"); itens antigos em português continuam valendo
// pelo mapa de nomes legados abaixo. Os afixos equipados são somados em
// BuildItems.Stats() e aplicados de verdade no combate/movimento.
public static class Rarity
{
    public static readonly string[] Names = { "Comum", "Incomum", "Raro", "Épico", "Lendário" };
    public static readonly float[] Mult = { 1f, 1.35f, 1.8f, 2.5f, 3.6f };
    public static readonly Color[] Colors =
    {
        new Color(0.79f, 0.79f, 0.79f), new Color(0.29f, 0.87f, 0.5f),
        new Color(0.23f, 0.63f, 1f), new Color(0.75f, 0.29f, 1f),
        new Color(1f, 0.82f, 0.25f)
    };
    public static string Name(int r) { return Names[Mathf.Clamp(r, 0, 4)]; }
    public static Color ColorOf(int r) { return Colors[Mathf.Clamp(r, 0, 4)]; }
    public static int Roll(float bonus = 0f)
    {
        float r = Random.value - bonus;
        if (r < 0.02f) return 4;
        if (r < 0.09f) return 3;
        if (r < 0.24f) return 2;
        if (r < 0.50f) return 1;
        return 0;
    }
}

public class BuildItemDef
{
    public string id, name, kind, build, desc; // kind: arma|anel|armadura|amuleto|botas|capacete|calcas|use|material
    public float dmg, def, crit, lifesteal, magic, phys, cdr, speed, summon, burn, frost, gold, xp;
    public int hpMax, mpMax, sell;
}

public class BuildStats
{
    public float Dmg, Def, Crit, Lifesteal, Magic, Phys, Cdr, Speed, Summon, Burn, Frost, Gold, Xp;
    public int HpMax, MpMax;
}

public static class BuildItems
{
    static readonly Dictionary<string, BuildItemDef> Catalog = new Dictionary<string, BuildItemDef>();
    static readonly List<string> BuildIds = new List<string>();
    static readonly List<string> BaseIds = new List<string>();
    static bool _built;

    static void Add(BuildItemDef d, bool isBuild)
    {
        Catalog[d.id] = d;
        if (isBuild) BuildIds.Add(d.id); else if (d.kind != "use" && d.kind != "material") BaseIds.Add(d.id);
    }

    static void Build()
    {
        if (_built) return;
        _built = true;
        // Consumíveis e materiais
        Add(new BuildItemDef { id = "pocao_vida", name = "Poção de Vida", kind = "use", desc = "+80 HP" }, false);
        Add(new BuildItemDef { id = "pocao_mana", name = "Poção de Mana", kind = "use", desc = "+60 Mana" }, false);
        Add(new BuildItemDef { id = "pocao_revive", name = "Poção de Ressurreição", kind = "use", desc = "Revive aliados caídos (50% HP)" }, false);
        Add(new BuildItemDef { id = "elixir_forca", name = "Elixir de Força", kind = "use", desc = "Dano x1.5 por 20s" }, false);
        Add(new BuildItemDef { id = "cristal", name = "Cristal", kind = "material", sell = 30, desc = "Vende por 30 ouro" }, false);
        Add(new BuildItemDef { id = "osso", name = "Osso", kind = "material", sell = 12, desc = "Vende por 12 ouro" }, false);
        Add(new BuildItemDef { id = "pele", name = "Pele", kind = "material", sell = 18, desc = "Vende por 18 ouro" }, false);
        Add(new BuildItemDef { id = "gema", name = "Gema Rara", kind = "material", sell = 150, desc = "Vende por 150 ouro" }, false);
        // Equipamentos base
        Add(new BuildItemDef { id = "espada_ferro", name = "Espada de Ferro", kind = "arma", dmg = 0.10f }, false);
        Add(new BuildItemDef { id = "cajado_arcano", name = "Cajado Arcano", kind = "arma", dmg = 0.15f }, false);
        Add(new BuildItemDef { id = "espada_gelo", name = "Espada de Gelo", kind = "arma", dmg = 0.18f, frost = 0.1f }, false);
        Add(new BuildItemDef { id = "arco_luz", name = "Arco de Luz", kind = "arma", dmg = 0.22f }, false);
        Add(new BuildItemDef { id = "lamina_vulcao", name = "Lâmina do Vulcão", kind = "arma", dmg = 0.30f, burn = 4f }, false);
        Add(new BuildItemDef { id = "lamina_sombria", name = "Lâmina Sombria", kind = "arma", dmg = 0.30f, crit = 0.05f }, false);
        Add(new BuildItemDef { id = "armadura_couro", name = "Armadura de Couro", kind = "armadura", def = 0.08f }, false);
        Add(new BuildItemDef { id = "armadura_aco", name = "Armadura de Aço", kind = "armadura", def = 0.15f }, false);
        Add(new BuildItemDef { id = "armadura_gelo", name = "Armadura de Gelo", kind = "armadura", def = 0.20f }, false);
        Add(new BuildItemDef { id = "amuleto_sorte", name = "Amuleto da Sorte", kind = "amuleto", dmg = 0.10f, def = 0.05f }, false);
        Add(new BuildItemDef { id = "capacete_couro", name = "Capacete de Couro", kind = "capacete", def = 0.05f }, false);
        Add(new BuildItemDef { id = "calcas_couro", name = "Calças de Couro", kind = "calcas", def = 0.05f }, false);
        Add(new BuildItemDef { id = "botas_couro", name = "Botas de Couro", kind = "botas", def = 0.03f, speed = 0.04f }, false);
        // Build Crítico
        Add(new BuildItemDef { id = "adaga_critica", name = "Adaga do Assassino", kind = "arma", build = "Crítico", dmg = 0.08f, crit = 0.10f }, true);
        Add(new BuildItemDef { id = "anel_critico", name = "Anel da Mira Certeira", kind = "anel", build = "Crítico", crit = 0.08f }, true);
        Add(new BuildItemDef { id = "capa_sombria", name = "Capa do Predador", kind = "armadura", build = "Crítico", def = 0.06f, crit = 0.06f, speed = 0.05f }, true);
        // Build Vampírico
        Add(new BuildItemDef { id = "lamina_vampirica", name = "Lâmina Vampírica", kind = "arma", build = "Vampírico", dmg = 0.10f, lifesteal = 0.06f }, true);
        Add(new BuildItemDef { id = "amuleto_sangue", name = "Amuleto de Sangue", kind = "amuleto", build = "Vampírico", lifesteal = 0.05f, hpMax = 15 }, true);
        // Build Mago
        Add(new BuildItemDef { id = "cajado_supremo", name = "Cajado do Arquimago", kind = "arma", build = "Mago", magic = 0.16f, mpMax = 20 }, true);
        Add(new BuildItemDef { id = "anel_mana", name = "Anel de Mana Infinita", kind = "anel", build = "Mago", magic = 0.08f, mpMax = 25, cdr = 0.05f }, true);
        Add(new BuildItemDef { id = "manto_arcano", name = "Manto Arcano", kind = "armadura", build = "Mago", def = 0.08f, magic = 0.08f, mpMax = 15 }, true);
        // Build Tanque
        Add(new BuildItemDef { id = "escudo_muralha", name = "Escudo Muralha", kind = "arma", build = "Tanque", def = 0.12f, hpMax = 30 }, true);
        Add(new BuildItemDef { id = "armadura_tita", name = "Armadura do Titã", kind = "armadura", build = "Tanque", def = 0.16f, hpMax = 40 }, true);
        Add(new BuildItemDef { id = "amuleto_vida", name = "Coração de Pedra", kind = "amuleto", build = "Tanque", hpMax = 35, def = 0.04f }, true);
        // Build Velocidade / cooldown
        Add(new BuildItemDef { id = "botas_vento", name = "Botas do Vento", kind = "botas", build = "Velocidade", speed = 0.12f, cdr = 0.04f }, true);
        Add(new BuildItemDef { id = "anel_tempo", name = "Anel do Tempo", kind = "anel", build = "Velocidade", cdr = 0.10f, speed = 0.04f }, true);
        Add(new BuildItemDef { id = "laminas_gemeas", name = "Lâminas Gêmeas", kind = "arma", build = "Velocidade", dmg = 0.08f, cdr = 0.06f, speed = 0.05f }, true);
        // Build Invocador
        Add(new BuildItemDef { id = "cajado_mortos", name = "Cajado dos Mortos", kind = "arma", build = "Invocador", magic = 0.08f, summon = 0.25f }, true);
        Add(new BuildItemDef { id = "amuleto_almas", name = "Amuleto das Almas", kind = "amuleto", build = "Invocador", summon = 0.20f, mpMax = 15 }, true);
        // Build Gelo
        Add(new BuildItemDef { id = "cajado_glacial", name = "Cajado Glacial", kind = "arma", build = "Gelo", magic = 0.10f, frost = 0.25f }, true);
        Add(new BuildItemDef { id = "anel_geada", name = "Anel da Geada", kind = "anel", build = "Gelo", frost = 0.15f, magic = 0.05f }, true);
        // Build Fogo
        Add(new BuildItemDef { id = "espada_chamas", name = "Espada das Chamas", kind = "arma", build = "Fogo", dmg = 0.10f, burn = 6f }, true);
        Add(new BuildItemDef { id = "amuleto_brasa", name = "Amuleto da Brasa", kind = "amuleto", build = "Fogo", burn = 4f, dmg = 0.05f }, true);
        // Build Guerreiro / Caçador
        Add(new BuildItemDef { id = "machado_guerra", name = "Machado de Guerra", kind = "arma", build = "Guerreiro", phys = 0.16f, crit = 0.04f }, true);
        Add(new BuildItemDef { id = "botas_cacador", name = "Botas do Caçador", kind = "botas", build = "Caçador", speed = 0.08f, gold = 0.10f, xp = 0.08f }, true);
        Add(new BuildItemDef { id = "anel_fortuna", name = "Anel da Fortuna", kind = "anel", build = "Caçador", gold = 0.15f, xp = 0.10f }, true);
    }

    // Nomes antigos (inventário/baús/armas no chão) -> id do catálogo.
    static readonly Dictionary<string, string> Legacy = new Dictionary<string, string>
    {
        { "Pocao de Vida", "pocao_vida" }, { "Poção de Vida", "pocao_vida" },
        { "Pocao de Mana", "pocao_mana" }, { "Poção de Mana", "pocao_mana" },
        { "Pocao de Ressurreicao", "pocao_revive" }, { "Poção de Ressurreição", "pocao_revive" },
        { "Espada de Ferro", "espada_ferro" }, { "Espada de Aco", "espada_ferro" },
        { "Espada Real", "arco_luz" }, { "Cajado Arcano", "cajado_arcano" },
        { "Cajado do Lago", "cajado_supremo" }, { "Cajado de Madeira", "cajado_arcano" },
        { "Arco de Caca", "arco_luz" }, { "Armadura de Couro", "armadura_couro" },
        { "Amuleto de Sorte", "amuleto_sorte" },
        { "Capacete de Couro", "capacete_couro" }, { "Calcas de Couro", "calcas_couro" },
        { "Calças de Couro", "calcas_couro" }, { "Botas de Couro", "botas_couro" },
        { "Escudo de Madeira", "escudo_muralha" }, { "Espada inicial", "espada_ferro" },
    };

    public static string Encode(string id, int rar) { return id + "|" + Mathf.Clamp(rar, 0, 4); }

    public static bool TryParse(string entry, out BuildItemDef def, out int rar)
    {
        Build();
        def = null; rar = 0;
        if (string.IsNullOrEmpty(entry)) return false;
        string id = entry;
        int bar = entry.LastIndexOf('|');
        if (bar > 0 && int.TryParse(entry.Substring(bar + 1), out int r))
        {
            id = entry.Substring(0, bar);
            rar = Mathf.Clamp(r, 0, 4);
        }
        if (Catalog.TryGetValue(id, out def)) return true;
        if (Legacy.TryGetValue(entry, out string legacyId) && Catalog.TryGetValue(legacyId, out def)) return true;
        return false;
    }

    public static string DisplayName(string entry)
    {
        if (string.IsNullOrEmpty(entry)) return "";
        if (TryParse(entry, out BuildItemDef d, out int rar))
            return d.name + " [" + Rarity.Name(rar) + "]";
        return entry;
    }

    public static Color EntryColor(string entry)
    {
        return TryParse(entry, out _, out int rar) ? Rarity.ColorOf(rar) : Color.white;
    }

    static string Pc(float v) { return Mathf.RoundToInt(v * 100f) + "%"; }

    public static string Describe(string entry)
    {
        if (!TryParse(entry, out BuildItemDef d, out int rar)) return "";
        if (d.kind == "use" || d.kind == "material") return d.desc;
        float m = Rarity.Mult[rar];
        List<string> parts = new List<string>();
        if (d.dmg > 0) parts.Add("+" + Pc(d.dmg * m) + " dano");
        if (d.magic > 0) parts.Add("+" + Pc(d.magic * m) + " dano mágico");
        if (d.phys > 0) parts.Add("+" + Pc(d.phys * m) + " dano físico");
        if (d.def > 0) parts.Add("-" + Pc(Mathf.Min(0.6f, d.def * m)) + " dano recebido");
        if (d.crit > 0) parts.Add("+" + Pc(Mathf.Min(0.65f, d.crit * m)) + " crítico (x2)");
        if (d.lifesteal > 0) parts.Add("+" + Pc(d.lifesteal * m) + " roubo de vida");
        if (d.cdr > 0) parts.Add("-" + Pc(Mathf.Min(0.5f, d.cdr * m)) + " cooldown");
        if (d.speed > 0) parts.Add("+" + Pc(d.speed * m) + " velocidade");
        if (d.summon > 0) parts.Add("+" + Pc(d.summon * m) + " dano dos invocados");
        if (d.burn > 0) parts.Add("queimadura " + Mathf.RoundToInt(d.burn * m) + "/s");
        if (d.frost > 0) parts.Add(Pc(Mathf.Min(0.9f, d.frost * m)) + " chance de congelar");
        if (d.hpMax > 0) parts.Add("+" + Mathf.RoundToInt(d.hpMax * m) + " HP máx");
        if (d.mpMax > 0) parts.Add("+" + Mathf.RoundToInt(d.mpMax * m) + " Mana máx");
        if (d.gold > 0) parts.Add("+" + Pc(d.gold * m) + " ouro");
        if (d.xp > 0) parts.Add("+" + Pc(d.xp * m) + " XP");
        string s = string.Join(" · ", parts);
        if (!string.IsNullOrEmpty(d.build)) s = "Build " + d.build + " — " + s;
        return s;
    }

    // Soma dos afixos de tudo que está equipado (armadura + armas/anel).
    public static BuildStats Stats()
    {
        Build();
        BuildStats s = new BuildStats();
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Inventory == null) return s;
        foreach (string entry in gm.Inventory.Armor) AddEntry(s, entry);
        foreach (string entry in gm.Inventory.Weapons) AddEntry(s, entry);
        s.Crit = Mathf.Min(0.75f, s.Crit);
        s.Cdr = Mathf.Min(0.6f, s.Cdr);
        s.Def = Mathf.Min(0.65f, s.Def);
        s.Frost = Mathf.Min(0.9f, s.Frost);
        return s;
    }

    static void AddEntry(BuildStats s, string entry)
    {
        if (!TryParse(entry, out BuildItemDef d, out int rar)) return;
        float m = Rarity.Mult[rar];
        s.Dmg += d.dmg * m; s.Def += d.def * m; s.Crit += d.crit * m;
        s.Lifesteal += d.lifesteal * m; s.Magic += d.magic * m; s.Phys += d.phys * m;
        s.Cdr += d.cdr * m; s.Speed += d.speed * m; s.Summon += d.summon * m;
        s.Burn += d.burn * m; s.Frost += d.frost * m; s.Gold += d.gold * m; s.Xp += d.xp * m;
        s.HpMax += Mathf.RoundToInt(d.hpMax * m);
        s.MpMax += Mathf.RoundToInt(d.mpMax * m);
    }

    public static string Summary()
    {
        BuildStats s = Stats();
        List<string> parts = new List<string>();
        if (s.Dmg > 0) parts.Add("dano +" + Pc(s.Dmg));
        if (s.Magic > 0) parts.Add("mágico +" + Pc(s.Magic));
        if (s.Phys > 0) parts.Add("físico +" + Pc(s.Phys));
        if (s.Crit > 0) parts.Add("crítico " + Pc(s.Crit));
        if (s.Lifesteal > 0) parts.Add("roubo de vida " + Pc(s.Lifesteal));
        if (s.Def > 0) parts.Add("defesa -" + Pc(s.Def));
        if (s.Cdr > 0) parts.Add("cooldown -" + Pc(s.Cdr));
        if (s.Speed > 0) parts.Add("velocidade +" + Pc(s.Speed));
        if (s.Summon > 0) parts.Add("invocados +" + Pc(s.Summon));
        if (s.Burn > 0) parts.Add("queimadura " + Mathf.RoundToInt(s.Burn) + "/s");
        if (s.Frost > 0) parts.Add("congelar " + Pc(s.Frost));
        if (s.HpMax > 0) parts.Add("+" + s.HpMax + " HP máx");
        if (s.MpMax > 0) parts.Add("+" + s.MpMax + " Mana máx");
        if (s.Gold > 0) parts.Add("ouro +" + Pc(s.Gold));
        if (s.Xp > 0) parts.Add("XP +" + Pc(s.Xp));
        return parts.Count == 0 ? "Build: nenhum bônus equipado" : "Build: " + string.Join(" · ", parts);
    }

    // Depois de equipar/desequipar: HP/Mana máx do grupo acompanham.
    public static void OnEquipChanged()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Party == null) return;
        int lvl = gm.Levels != null ? gm.Levels.Level : 1;
        foreach (PlayerStats p in gm.Party)
            if (p != null) p.RecalcMaxStats(lvl);
    }

    public static System.Collections.Generic.List<string> AllBuildIds()
    {
        Build();
        return new System.Collections.Generic.List<string>(BuildIds);
    }

    public static string RandomBuildId()
    {
        Build();
        return BuildIds[Random.Range(0, BuildIds.Count)];
    }

    public static string RandomBaseId()
    {
        Build();
        return BaseIds[Random.Range(0, BaseIds.Count)];
    }

    // Drop físico no chão com brilho/feixe da cor da raridade.
    public static void DropItem(Vector3 pos, string id, int rar)
    {
        Build();
        if (!Catalog.TryGetValue(id, out BuildItemDef d)) return;
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Drop " + d.name;
        go.transform.position = new Vector3(pos.x, 0.8f, pos.z);
        go.transform.localScale = Vector3.one * 0.42f;
        go.transform.rotation = Quaternion.Euler(45f, 45f, 0f);
        go.GetComponent<Renderer>().material = CombatSystem.FxMaterial(Rarity.ColorOf(rar));
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        if (rar >= 2)
        {
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "Feixe";
            beam.transform.SetParent(go.transform, false);
            beam.transform.localPosition = new Vector3(0f, 6f, 0f);
            beam.transform.localScale = new Vector3(0.5f, 6f, 0.5f);
            Color c = Rarity.ColorOf(rar); c.a = 0.35f;
            beam.GetComponent<Renderer>().material = CombatSystem.FxMaterial(c);
            Collider bc = beam.GetComponent<Collider>();
            if (bc != null) Object.Destroy(bc);
        }
        ItemDrop drop = go.AddComponent<ItemDrop>();
        drop.Entry = Encode(id, rar);
    }

    // Rolagem de drop ao matar um monstro normal/mini-boss/chefão.
    public static void RollKillDrop(EnemyAI enemy)
    {
        if (enemy == null || enemy.IsFriendly) return;
        Vector3 p = enemy.transform.position;
        if (enemy.WaveTag == "lendario")
        {
            DropItem(p, RandomBuildId(), 4);
            DropItem(p + new Vector3(1.4f, 0f, 0f), RandomBuildId(), 4);
            DropItem(p + new Vector3(-1.4f, 0f, 0f), RandomBuildId(), 3);
            UiBridge.Toast("⭐🎁 O LENDÁRIO dropou 2 itens LENDÁRIOS + 1 épico!");
            return;
        }
        if (enemy.WaveTag == "chefao")
        {
            DropItem(p, RandomBuildId(), 4);
            DropItem(p + new Vector3(1.2f, 0f, 0f), RandomBuildId(), 3);
            UiBridge.Toast("🎁 O CHEFÃO dropou item LENDÁRIO (feixe dourado)! Passe por cima para pegar");
            return;
        }
        if (enemy.WaveTag == "mini")
        {
            DropItem(p, RandomBuildId(), Random.value < 0.7f ? 3 : 2);
            return;
        }
        float bonus = enemy.HpTier >= 3 ? 0.05f : enemy.HpTier == 2 ? 0.02f : 0f;
        float r = Random.value / Mathf.Max(0.01f, AdminPanel.DropMult);
        if (r < 0.16f)
        {
            string id = Random.value < 0.6f ? RandomBuildId() : RandomBaseId();
            DropItem(p, id, Rarity.Roll(bonus));
        }
        else if (r < 0.30f)
        {
            string[] mats = { "cristal", "osso", "pele", "gema" };
            DropItem(p, mats[Random.Range(0, mats.Length)], 0);
        }
    }
}

// Item dropado no chão: gira/flutua e é coletado ao passar por cima.
public class ItemDrop : MonoBehaviour
{
    public string Entry;
    public float Life = 60f;
    float _t;
    float _fullToastT;

    void Update()
    {
        _t += Time.deltaTime;
        Life -= Time.deltaTime;
        if (Life <= 0f) { Destroy(gameObject); return; }
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, 0.8f + Mathf.Sin(_t * 3f) * 0.18f, p.z);
        transform.Rotate(0f, 140f * Time.deltaTime, 0f, Space.World);
        _fullToastT -= Time.deltaTime;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.ActivePlayer == null || gm.ActivePlayer.Dead || gm.Inventory == null) return;
        if (Vector3.Distance(gm.ActivePlayer.transform.position, transform.position) >= 1.8f) return;
        if (gm.Inventory.AddItem(Entry))
        {
            UiBridge.Toast("🎁 " + BuildItems.DisplayName(Entry) + " — " + BuildItems.Describe(Entry));
            Destroy(gameObject);
        }
        else if (_fullToastT <= 0f)
        {
            _fullToastT = 2f;
            UiBridge.Toast("Mochila cheia");
        }
    }
}
