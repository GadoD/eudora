using UnityEngine;

// Vida, mana e habilidades de um herói. Os poderes 3 e 4 começam bloqueados
// (comprar na loja: slot 3 = 200 ouro, slot 4 = 400) e sobem até o nível 10
// (+20% dano e -8% cooldown por nível; upar custa 100 × nível atual).
// 5 slots de poder Q/E/R/F/G; o 5º (assinatura) já vem liberado.
public class PlayerStats : MonoBehaviour
{
    public CharacterData Data;
    public int Hp;
    public int MaxHp;
    public int Mp;
    public int MaxMp;
    public int BaseMaxHp; // HP base do JSON (sem bônus de nível/loja)
    public int BaseMaxMp;
    public int BonusHp;   // +HP máx da loja (Armadura)
    public int BonusMp;   // +Mana máx da loja (Cristal de Mana)

    public int[] SkillLevels = { 1, 1, 0, 0, 1 };
    public PowerData[] Loadout = new PowerData[5];
    public PowerData[] DefaultLoadout = new PowerData[5];
    public float[] Cooldowns = new float[5];

    public float Shield;      // escudo temporário (absorve dano)
    public float ShieldT;     // tempo restante do escudo
    public float DamageMult = 1f; // buff de dano (Grito de Guerra x1.6)
    public float DamageT;
    public float ResistMult = 1f; // reduz dano recebido (Força Sobre-humana 0.25)
    public float ResistT;
    public float InvulnT;     // invulnerabilidade curta (dash/blink)

    public bool Locked;       // ainda não liberado pelo nível
    public bool Dead => Hp <= 0;

    public void Setup(CharacterData data)
    {
        Data = data;
        BaseMaxHp = data.hp;
        BaseMaxMp = data.mp;
        BonusHp = 0;
        BonusMp = 0;
        MaxHp = data.hp;
        MaxMp = data.mp;
        Hp = MaxHp;
        Mp = MaxMp;
        // Herói Base já nasce com os 4 slots "comprados"; os outros, só 1 e 2.
        SkillLevels = data.id == "base" ? new[] { 1, 1, 1, 1, 1 } : new[] { 1, 1, 0, 0, 1 };
        Loadout = new PowerData[5];
        if (data.powers != null)
            for (int i = 0; i < 5 && data.powers != null && i < data.powers.Length; i++) Loadout[i] = data.powers[i];
        DefaultLoadout = (PowerData[])Loadout.Clone();
        Cooldowns = new float[5];
        Shield = 0f; ShieldT = 0f;
        DamageMult = 1f; DamageT = 0f;
        ResistMult = 1f; ResistT = 0f;
        InvulnT = 0f;
        Locked = false;
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < Cooldowns.Length; i++)
            if (Cooldowns[i] > 0f) Cooldowns[i] = Mathf.Max(0f, Cooldowns[i] - dt);
        if (ShieldT > 0f)
        {
            ShieldT -= dt;
            if (ShieldT <= 0f) Shield = 0f;
        }
        if (DamageT > 0f) { DamageT -= dt; if (DamageT <= 0f) DamageMult = 1f; }
        if (ResistT > 0f) { ResistT -= dt; if (ResistT <= 0f) ResistMult = 1f; }
        if (InvulnT > 0f) InvulnT -= dt;
    }

    // Recalcula HP/Mana máx para um nível (base + 8/5 por nível + bônus loja).
    public void RecalcMaxStats(int level)
    {
        BuildStats bs = BuildItems.Stats();
        MaxHp = BaseMaxHp + (level - 1) * 8 + BonusHp + bs.HpMax;
        MaxMp = BaseMaxMp + (level - 1) * 5 + BonusMp + bs.MpMax;
        Hp = Mathf.Min(Hp, MaxHp);
        Mp = Mathf.Min(Mp, MaxMp);
    }

    public void ResetToLevel(int level)
    {
        RecalcMaxStats(level);
        Hp = MaxHp;
        Mp = MaxMp;
    }

    // Chamado pelo LevelSystem a cada level-up do grupo.
    public void ApplyLevelUp()
    {
        GameManager gm = GameManager.Instance;
        int lvl = gm != null && gm.Levels != null ? gm.Levels.Level : 1;
        RecalcMaxStats(lvl);
        Hp = Mathf.Min(MaxHp, Hp + 25);
        Mp = MaxMp;
    }

    // Custo da habilidade: -1 = nível máximo (10); 200/400 se travada;
    // senão 100 × nível atual. -2 = slot vazio (sem poder equipado).
    public int SkillCost(int i)
    {
        if (i < 0 || i >= 5) return -2;
        if (Loadout == null || Loadout[i] == null) return -2;
        int lvl = SkillLevels[i];
        if (lvl == 0) return i == 2 ? 200 : 400;
        if (lvl >= 10) return -1;
        return 100 * lvl;
    }

    public float SkillDamageMult(int i)
    {
        if (i < 0 || i >= 5 || SkillLevels[i] <= 0) return 1f;
        return 1f + 0.2f * (SkillLevels[i] - 1);
    }

    public float SkillCooldownMult(int i)
    {
        if (i < 0 || i >= 5 || SkillLevels[i] <= 0) return 1f;
        return Mathf.Max(0.2f, 1f - 0.08f * (SkillLevels[i] - 1));
    }

    public bool BuySkill(int i)
    {
        int cost = SkillCost(i);
        if (cost < 0) return false; // -1 máx, -2 vazio
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.SpendGold(cost)) return false;
        SkillLevels[i]++;
        return true;
    }

    // "Comprar TODAS as habilidades" (HTML v15): só as TRAVADAS (nível 0)
    // com poder equipado. Cobra só o custo delas e põe o nível em 1.
    // (A versão anterior somava também o up das já compradas e ainda as
    // rebaixava para o nível 1.)
    public bool BuyAllSkills()
    {
        int total = 0;
        for (int i = 0; i < 5; i++)
        {
            if (SkillLevels[i] != 0) continue; // só as travadas
            int c = SkillCost(i);
            if (c > 0) total += c;
        }
        if (total <= 0) return false;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.SpendGold(total)) return false;
        for (int i = 0; i < 5; i++)
            if (SkillLevels[i] == 0 && SkillCost(i) > 0) SkillLevels[i] = 1;
        return true;
    }

    public void ResetSkills()
    {
        SkillLevels = Data != null && Data.id == "base"
            ? new[] { 1, 1, 1, 1, 1 } : new[] { 1, 1, 0, 0, 1 };
        Loadout = (PowerData[])DefaultLoadout.Clone();
        Cooldowns = new float[5];
        Shield = 0f; ShieldT = 0f;
        DamageMult = 1f; DamageT = 0f;
        ResistMult = 1f; ResistT = 0f;
        InvulnT = 0f;
    }

    public void TakeDamage(float amount)
    {
        if (Dead || amount <= 0f) return;
        // v24: personagem parado na base e invulneravel (so o ativo luta).
        GameManager gm0 = GameManager.Instance;
        if (gm0 != null && gm0.ActivePlayer != null && gm0.ActivePlayer != this) return;
        if (AdminPanel.HpLock) { Hp = MaxHp; return; }
        if (InvulnT > 0f) return;
        GameManager gm = GameManager.Instance;
        amount *= ResistMult * (1f - BuildItems.Stats().Def);
        if (Shield > 0f)
        {
            float absorbed = Mathf.Min(Shield, amount);
            Shield -= absorbed;
            amount -= absorbed;
            if (Shield <= 0f) { Shield = 0f; ShieldT = 0f; }
        }
        int dmg = Mathf.RoundToInt(amount);
        if (dmg > 0) Hp = Mathf.Max(0, Hp - dmg);
        if (Hp <= 0 && gm != null) gm.OnPlayerDied(this);
    }

    public void Heal(float amount)
    {
        if (Dead || amount <= 0f) return;
        Hp = Mathf.Min(MaxHp, Hp + Mathf.RoundToInt(amount));
    }

    public void RestoreMana(float amount)
    {
        if (Dead) return;
        Mp = Mathf.Min(MaxMp, Mp + Mathf.RoundToInt(amount));
    }

    public void HealFull() { if (!Dead) Hp = MaxHp; }
    public void RestoreManaFull() { if (!Dead) Mp = MaxMp; }

    public void Revive(float pct)
    {
        Hp = Mathf.Max(1, Mathf.RoundToInt(MaxHp * pct));
        transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, 0.1f, p.z);
    }
}
