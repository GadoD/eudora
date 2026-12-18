using System.Collections.Generic;
using UnityEngine;

// Loja de poderes com gold (paridade com o navegador v17/v18):
// 14 poderes temáticos por raridade (150/250/400/1000/2500 ouro).
// Comprou -> entra no pool da Build (B) para equipar em qualquer slot
// Q/E/R/F/G de qualquer personagem. A UI da loja fica no UIManager.
public static class PowerShop
{
    public class ShopPower
    {
        public string id, desc;
        public int price;
        public PowerData power;
    }

    static List<ShopPower> _catalog;
    static readonly HashSet<string> Owned = new HashSet<string>();

    public static List<ShopPower> Catalog
    {
        get { if (_catalog == null) Build(); return _catalog; }
    }

    public static bool IsOwned(string id) { return Owned.Contains(id); }

    public static void ResetOwned()
    {
        Owned.Clear();
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.Build != null) gm.Build.LoadPool();
    }

    static PowerData P(string name, string dtype, int cost, float cd, float dmg, string type)
    {
        return new PowerData
        {
            name = name, dtype = dtype, cost = cost, cooldown = cd,
            damage = dmg, type = type, from = "Loja"
        };
    }

    static void Add(string id, int rarity, int price, string desc, PowerData power)
    {
        power.rarity = rarity;
        power.from = "Loja · " + Rarity.Name(rarity);
        _catalog.Add(new ShopPower { id = id, price = price, desc = desc, power = power });
    }

    static void Build()
    {
        _catalog = new List<ShopPower>();
        PowerData p;

        p = P("Bola de Fogo", "magico", 9, 0.8f, 26f, "projectile");
        p.speed = 24f; p.range = 30f; p.burn = 5f;
        Add("bola_fogo", 0, 150, "Projétil de fogo que queima", p);

        p = P("Estilhaço de Gelo", "magico", 8, 0.7f, 20f, "projectile");
        p.speed = 27f; p.range = 30f; p.slow = 2.5f;
        Add("estilhaco_gelo", 0, 150, "Projétil de gelo que desacelera", p);

        p = P("Corte Veloz", "fisico", 6, 0.6f, 32f, "melee");
        p.range = 3.2f; p.arc = 0.1f; p.knock = 1f;
        Add("corte_veloz", 0, 150, "Corte rápido em arco", p);

        p = P("Raízes da Natureza", "magico", 16, 9f, 18f, "aoe");
        p.range = 6f; p.slow = 5f; p.stun = 1.2f;
        Add("raizes", 1, 250, "Raízes prendem e desaceleram em área", p);

        p = P("Lança de Raio", "magico", 14, 5f, 34f, "projectile");
        p.speed = 36f; p.range = 32f; p.pierce = 2; p.stun = 0.7f;
        Add("lanca_raio", 1, 250, "Raio perfurante que atordoa", p);

        p = P("Lança de Lava", "magico", 22, 8f, 55f, "aoe");
        p.range = 6.5f; p.knock = 3f; p.burn = 8f;
        Add("lanca_lava", 2, 400, "Explosão de lava em área", p);

        p = P("Prisão Glacial", "magico", 24, 13f, 38f, "aoe");
        p.range = 7f; p.slow = 6f; p.stun = 2.2f;
        Add("prisao_glacial", 2, 400, "Congela os inimigos em área", p);

        p = P("Sombra Cortante", "fisico", 18, 7f, 42f, "aoe");
        p.range = 4.5f; p.knock = 2f; p.distance = 8f;
        Add("sombra_cortante", 2, 400, "Avança e corta em volta", p);

        p = P("Chuva de Luz", "magico", 26, 14f, 40f, "aoe");
        p.range = 7f; p.healParty = 26f;
        Add("chuva_luz", 2, 400, "Dano em área + cura o grupo", p);

        p = P("Dreno de Sangue", "magico", 30, 16f, 55f, "aoe");
        p.range = 8f; p.slow = 2f; p.healSelf = 35f;
        Add("dreno_sangue", 3, 1000, "Drena vida dos inimigos em área", p);

        p = P("Fúria Temporal", "magico", 28, 30f, 0f, "buff");
        p.damageMult = 2f; p.duration = 6f; p.range = 5f; p.resetCooldowns = true;
        Add("furia_temporal", 3, 1000, "Zera seus cooldowns e dobra o dano por 6s", p);

        p = P("Exército Sombrio", "magico", 38, 26f, 0f, "summon");
        p.count = 4; p.strong = true; p.duration = 20f;
        Add("exercito_sombrio", 3, 1000, "Invoca 4 esqueletos fortes", p);

        p = P("Apocalipse Elemental", "magico", 55, 38f, 170f, "aoe");
        p.range = 13f; p.stun = 2.5f; p.slow = 4f; p.knock = 5f; p.burn = 12f;
        Add("apocalipse", 4, 2500, "Fogo, gelo e raio numa explosão gigante", p);

        p = P("Renascimento da Fênix", "magico", 60, 45f, 90f, "aoe");
        p.range = 12f; p.knock = 4f; p.stun = 1.5f; p.healParty = 120f; p.revivePct = 0.7f; p.burn = 8f;
        Add("fenix", 4, 2500, "Revive e cura o grupo + explosão de fogo", p);
    }

    public static void UnlockAll()
    {
        foreach (ShopPower s in Catalog) Owned.Add(s.id);
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.Build != null) gm.Build.LoadPool();
    }

    public static bool Buy(string id)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return false;
        ShopPower sp = null;
        foreach (ShopPower s in Catalog) if (s.id == id) sp = s;
        if (sp == null) return false;
        if (Owned.Contains(id))
        {
            UiBridge.Toast("Você já tem " + sp.power.name + " — equipe no 🛠 Build (B)");
            return false;
        }
        if (!gm.SpendGold(sp.price))
        {
            UiBridge.Toast("Ouro insuficiente — " + sp.power.name + " custa " + sp.price);
            return false;
        }
        Owned.Add(id);
        if (gm.Build != null && gm.Build.FindPower(sp.power.name) == null)
            gm.Build.Pool.Add(sp.power);
        UiBridge.Toast("⚡ Poder comprado: " + sp.power.name + " (" +
            Rarity.Name(sp.power.rarity) + ")! Equipe no 🛠 Build (B)");
        if (CombatSystem.Instance != null && gm.ActivePlayer != null)
            CombatSystem.Instance.SpawnRingFx(gm.ActivePlayer.transform.position, 3.5f,
                Rarity.ColorOf(sp.power.rarity), 0.8f);
        return true;
    }
}
