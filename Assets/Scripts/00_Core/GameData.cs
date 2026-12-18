using System;
using UnityEngine;

// ---------------------------------------------------------------------------
// GameData — dados carregados dos JSON em Assets/Data (cópias idênticas em
// Assets/Resources/Data/, de onde o runtime lê via Resources.Load).
// NÃO edite os números aqui: edite characters.json / monsters.json /
// game-rules.json e recarregue. Fonte dos números: vila-do-paulo-v15.html.
// ---------------------------------------------------------------------------

[Serializable]
public class PowerData
{
    public string name;
    public string dtype;      // "fisico" ou "magico"
    public int cost;          // custo de mana
    public float cooldown;    // cooldown base (s)
    public float damage;      // dano base (0 quando não dá dano)
    public string type;       // projectile | melee | aoe | heal | shield | summon | blink | dash | charm | buff | reviveAll
    public float range;       // alcance/raio (melee, aoe, shield, charm, projétil)
    public float speed;       // velocidade do projétil
    public float shield;      // valor do escudo
    public float healSelf;    // cura em si mesmo
    public float healAllies;  // cura nos outros aliados
    public int count;         // nº de invocações (summon)
    public float distance;    // distância do blink / dash
    public float duration;    // duração (buff, escudo, charm, vida do esqueleto)
    public float damageMult;  // multiplicador de dano do buff
    public string from;       // dono original no pool ("Paulo", "Nova", ...)
    // Efeitos extras (nem todo poder usa todos):
    public float slow;        // segundos de lentidão
    public float stun;        // segundos de atordoamento
    public float knock;       // força de empurrão
    public int pierce;        // nº de inimigos que o projétil atravessa
    public float arc = 0.25f; // cos mínimo do cone (melee)
    public float resist;      // multiplicador de dano recebido (ex.: 0.25 = -75%)
    public float revivePct;   // % de HP ao reviver (reviveAll)
    public bool strong;
    // Extras da loja de poderes / raridade (v19, paridade com navegador):
    public int rarity;        // 0 comum .. 4 lendário (poderes da loja)
    public float burn;        // dano de queimadura por segundo aplicado
    public float healParty;   // cura o grupo inteiro (aoe)
    public bool resetCooldowns; // buff que zera os cooldowns       // esqueleto forte (summon)
}

[Serializable]
public class CharacterData
{
    public string id;
    public string name;
    public string @class;
    public string color; // "#rrggbb"
    public int hp;
    public int mp;
    public float speed;
    public float damage;
    public float[] start; // [x, z]
    public int unlockLevel;
    public PowerData[] powers; // 5 slots Q/E/R/F/G (todos têm 5 poderes próprios)
}

[Serializable]
public class CharactersFile
{
    public string startCharacter;
    public int unlockEveryLevels;
    public CharacterData[] characters;
    public PowerData[] pool; // 43 poderes (20 dos personagens + 3 novas + 20 do pool)

    public CharacterData GetCharacter(string id)
    {
        if (characters == null) return null;
        foreach (CharacterData c in characters)
            if (c != null && c.id == id) return c;
        return null;
    }
}

[Serializable]
public class MonsterData
{
    public string type;
    public string name;
    public int hp;
    public float speed;
    public int damage;
    public float aggro;
    public float attackRange;
    public float attackCooldown;
    public float windup; // tempo de preparação do ataque
    public float radius; // raio de colisão
    public float height; // altura (barra de HP)
}

[Serializable]
public class BossData
{
    public string type;
    public string name;
    public int hp;
    public float speed;
    public int damage;
    public float[] position; // [x, z]
    public float respawnSeconds = 90f;
    public int dropsHearts = 2;
    public int dropsMana = 2;
}

[Serializable]
public class FixedSpot
{
    public string type;
    public float x;
    public float z;
    public float hpMult = 1f;
}

[Serializable]
public class KnightSpot
{
    public float x;
    public float z;
}

[Serializable]
public class XpGoldEntry
{
    public string type;
    public int xp;
    public int gold;
}

[Serializable]
public class HpTier
{
    public int minLevel;
    public int mult;
}

[Serializable]
public class MonstersFile
{
    public MonsterData[] monsters;
    public BossData[] bosses;
    public XpGoldEntry[] xpGold;
    public XpGoldEntry[] goldBy;
    public HpTier[] hpTiers;
    public FixedSpot[] fixedSpots;
    public KnightSpot[] castleKnights;

    public MonsterData GetMonster(string type)
    {
        if (monsters == null) return null;
        foreach (MonsterData m in monsters)
            if (m != null && m.type == type) return m;
        return null;
    }

    public bool IsBossType(string type)
    {
        if (bosses == null) return false;
        foreach (BossData b in bosses)
            if (b != null && b.type == type) return true;
        return false;
    }

    public int XpFor(string type)
    {
        if (xpGold != null)
            foreach (XpGoldEntry e in xpGold)
                if (e != null && e.type == type) return e.xp;
        return 10;
    }

    public int GoldFor(string type)
    {
        if (goldBy != null)
            foreach (XpGoldEntry e in goldBy)
                if (e != null && e.type == type) return e.gold;
        return 5;
    }

    // HP por nível (só monstros normais): nv>=50 x4, nv>=25 x3, nv>=10 x2.
    public int HpTierForLevel(int level)
    {
        int tier = 1;
        if (hpTiers != null)
            foreach (HpTier t in hpTiers)
                if (t != null && level >= t.minLevel && t.mult > tier) tier = t.mult;
        return tier;
    }
}

[Serializable]
public class WorldRule
{
    public float bound = 76f;
    public float safeRadius = 38f;
    public float[] tavern = { -13f, 25f };
    public float[] castle = { 0f, -62f };
    public CastleRect castleRect;
}

[Serializable]
public class CastleRect
{
    public float xMin = -16f;
    public float xMax = 16f;
    public float zMin = -74f;
    public float zMax = -50f;
}

[Serializable]
public class LevelsRule
{
    public int max = 999;
    public int xpNeedBase = 40;
    public int xpNeedPerLevel = 15;
}

[Serializable]
public class SkillsRule
{
    public int maxSkillLevel = 10;
    public int unlockSlot3Cost = 200;
    public int unlockSlot4Cost = 400;
    public int upgradeCostPerLevel = 100;
    public float damagePerLevel = 0.2f;
    public float cooldownPerLevel = 0.08f;
}

[Serializable]
public class ShopItemData
{
    public string id;
    public string name;
    public int cost;
    public int heal;        // Poção de Vida: +HP
    public bool manaFull;   // Poção de Mana: mana cheia
    public int maxHpBonus;  // Armadura: +HP máx
    public int maxMpBonus;  // Cristal de Mana: +Mana máx
    public bool reviveAll;  // Poção de Ressurreição
}

[Serializable]
public class DifficultyRule
{
    public string mode;
    public float playerMult = 1f;
    public float monsterHp = 1f;
    public float monsterDamage = 1f;
    public bool resets;
}

[Serializable]
public class CastleReward
{
    public int needKills = 10;
    public int rewardGold = 1000;
    public int rewardXp = 300;
    public float[] chestPosition = { 0f, -58f };
    public bool healFull = true;
}

[Serializable]
public class DamageScaling
{
    public float fisico = 0.03f;
    public float magico = 0.04f;
}

[Serializable]
public class ReviveRule
{
    public int tavernCost = 150;
    public float tavernPct = 0.5f;
    public float timoteoPct = 0.4f;
}

[Serializable]
public class PickupsRule
{
    public int heartHeal = 24;
    public int manaRestore = 32;
    public float radius = 1.8f;
    public float lifeSeconds = 26f;
}

[Serializable]
public class GameRules
{
    public WorldRule world;
    public LevelsRule levels;
    public SkillsRule skills;
    public ShopItemData[] shopItems;
    public DifficultyRule[] difficulties;
    public CastleReward castleReward;
    public DamageScaling damageScaling;
    public ReviveRule revive;
    public PickupsRule pickups;

    public DifficultyRule DifficultyFor(string mode)
    {
        if (difficulties != null)
            foreach (DifficultyRule d in difficulties)
                if (d != null && d.mode == mode) return d;
        return null;
    }
}

public static class GameData
{
    static CharactersFile _chars;
    static MonstersFile _mons;
    static GameRules _rules;

    public static void ClearCache() { _chars = null; _mons = null; _rules = null; }

    static TextAsset LoadText(string path)
    {
        TextAsset t = Resources.Load<TextAsset>(path);
        if (t == null)
            Debug.LogError("[GameData] JSON não encontrado em Resources/" + path +
                ". Copie Assets/Data/*.json para Assets/Resources/Data/.");
        return t;
    }

    public static CharactersFile LoadCharacters()
    {
        if (_chars != null) return _chars;
        TextAsset t = LoadText("Data/characters");
        if (t == null) return null;
        try { _chars = JsonUtility.FromJson<CharactersFile>(t.text); }
        catch (Exception e) { Debug.LogError("[GameData] characters.json inválido: " + e.Message); }
        return _chars;
    }

    public static MonstersFile LoadMonsters()
    {
        if (_mons != null) return _mons;
        TextAsset t = LoadText("Data/monsters");
        if (t == null) return null;
        try { _mons = JsonUtility.FromJson<MonstersFile>(t.text); }
        catch (Exception e) { Debug.LogError("[GameData] monsters.json inválido: " + e.Message); }
        return _mons;
    }

    public static GameRules LoadRules()
    {
        if (_rules != null) return _rules;
        TextAsset t = LoadText("Data/game-rules");
        if (t == null) return null;
        try { _rules = JsonUtility.FromJson<GameRules>(t.text); }
        catch (Exception e) { Debug.LogError("[GameData] game-rules.json inválido: " + e.Message); }
        return _rules;
    }

    // Pool de 43 poderes (characters.json, campo "pool").
    public static PowerData[] LoadPool()
    {
        CharactersFile c = LoadCharacters();
        return c != null ? c.pool : null;
    }
}
