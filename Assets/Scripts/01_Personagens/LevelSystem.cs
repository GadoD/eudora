using UnityEngine;

// Níveis 1 a 999, igual ao jogo HTML (v15).
// XP para o próximo nível: 40 + nível * 15. Ao subir: +8 HP máx, +5 Mana máx.
// Ao cruzar o nível 100, o painel de dificuldade aparece UMA vez (flag,
// resetada no RestartGame). Null-safe se não houver UIManager / GameManager.
public class LevelSystem : MonoBehaviour
{
    public int Level = 1;
    public int Xp = 0;
    public int MaxLevel = 999;
    public bool DifficultyPanelShown;
    public event System.Action<int> OnLevelUp;

    public static int XpNeed(int level) => 40 + level * 15;

    // Multiplicador de dano por tipo (HTML v15): físico +3%/nível, mágico +4%.
    public static float LevelDamageMult(string dtype, int level)
    {
        if (dtype == "fisico") return 1f + (level - 1) * 0.03f;
        return 1f + (level - 1) * 0.04f;
    }

    public float DamageMultiplier => 1f + (Level - 1) * 0.03f;

    public void GainXp(int amount)
    {
        if (Level >= MaxLevel || amount <= 0) return;
        int prev = Level;
        Xp += amount;
        while (Level < MaxLevel && Xp >= XpNeed(Level))
        {
            Xp -= XpNeed(Level);
            Level++;
            // +8 HP máx / +5 Mana máx para TODO o grupo (como no HTML).
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Party != null)
                foreach (PlayerStats s in gm.Party)
                    if (s != null) s.ApplyLevelUp();
            UiBridge.Toast("Nivel " + Level + "! +8 HP max, +5 Mana max");
            OnLevelUp?.Invoke(Level);
        }
        if (prev < 100 && Level >= 100 && !DifficultyPanelShown)
        {
            DifficultyPanelShown = true;
            UiBridge.ShowDifficultyPanel();
        }
        if (GameManager.Instance != null) GameManager.Instance.CheckUnlocks();
    }

    public void AddLevels(int n)
    {
        if (n <= 0) return;
        SetLevel(Level + n);
    }

    public void SetLevel(int target)
    {
        target = Mathf.Clamp(target, 1, MaxLevel);
        if (target == Level) return;
        if (target > Level)
        {
            while (Level < target) GainXp(XpNeed(Level));
        }
        else
        {
            Level = target;
            Xp = 0;
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Party != null)
                foreach (PlayerStats s in gm.Party)
                    if (s != null) s.ResetToLevel(Level);
            if (gm != null) gm.CheckUnlocks();
        }
    }

    public void ResetAll()
    {
        Level = 1;
        Xp = 0;
        DifficultyPanelShown = false;
    }
}
