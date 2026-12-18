using UnityEngine;

// Fácil / Normal / Difícil / Extrema (game-rules.json).
// Só a Extrema reseta tudo (nível 1, ouro 0, habilidades e personagens) e
// deixa o jogador bem mais forte, mas os monstros também:
// dano do jogador x1.8, HP dos monstros x3, dano dos monstros x2.2.
// A Extrema pede confirmação via UI (UiBridge); sem UI, aplica direto
// com aviso no log.
public class DifficultySystem : MonoBehaviour
{
    public static DifficultySystem Instance;

    public string CurrentMode = "facil";
    public float PlayerMult = 1f;
    public float MonsterHpMult = 1f;
    public float MonsterDamageMult = 1f;

    void Awake() { Instance = this; }

    public void SetDifficulty(string mode)
    {
        SetDifficulty(mode, false);
    }

    // skipConfirmation=true: pula a confirmação (2º clique na Extrema).
    public void SetDifficulty(string mode, bool skipConfirmation)
    {
        if (string.IsNullOrEmpty(mode)) return;
        mode = mode.ToLowerInvariant();
        GameRules rules = GameData.LoadRules();
        DifficultyRule rule = rules != null ? rules.DifficultyFor(mode) : null;
        if (rule == null && mode != "facil" && mode != "normal" && mode != "dificil" && mode != "extrema")
        {
            Debug.LogWarning("[Difficulty] Modo desconhecido: " + mode);
            return;
        }

        if (mode == "extrema" && CurrentMode != "extrema" && !skipConfirmation)
        {
            // Pede confirmação à UI; o callback aplica a Extrema.
            bool handled = UiBridge.TryConfirmExtreme(() => ApplyExtreme());
            if (handled) return;
            Debug.LogWarning("[Difficulty] Sem UI para confirmar a Extrema — aplicando direto.");
            ApplyExtreme();
            return;
        }
        if (mode == "extrema" && CurrentMode != "extrema")
        {
            ApplyExtreme();
            return;
        }
        ApplyMode(mode, rule);
    }

    // Aplica um modo sem reset (usado também pelo RestartGame -> facil).
    public void ApplyMode(string mode)
    {
        GameRules rules = GameData.LoadRules();
        ApplyMode(mode, rules != null ? rules.DifficultyFor(mode) : null);
    }

    void ApplyMode(string mode, DifficultyRule rule)
    {
        if (rule != null)
        {
            PlayerMult = rule.playerMult;
            MonsterHpMult = rule.monsterHp;
            MonsterDamageMult = rule.monsterDamage;
        }
        else
        {
            switch (mode)
            {
                case "normal": PlayerMult = 1f; MonsterHpMult = 1.3f; MonsterDamageMult = 1.2f; break;
                case "dificil": PlayerMult = 1f; MonsterHpMult = 1.8f; MonsterDamageMult = 1.5f; break;
                case "extrema": PlayerMult = 1.8f; MonsterHpMult = 3f; MonsterDamageMult = 2.2f; break;
                default: PlayerMult = 1f; MonsterHpMult = 1f; MonsterDamageMult = 1f; break;
            }
        }
        CurrentMode = mode;
        UiBridge.Toast("Dificuldade: " + ModeLabel(mode));
    }

    void ApplyExtreme()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null) gm.RestartGame();
        ApplyMode("extrema");
        UiBridge.Toast("🔥 EXTREMA! Começando do zero — dano x1.8, monstros x3 HP e x2.2 dano");
    }

    public static string ModeLabel(string mode)
    {
        switch (mode)
        {
            case "facil": return "Fácil";
            case "normal": return "Normal";
            case "dificil": return "Difícil";
            case "extrema": return "Extrema";
            default: return mode;
        }
    }
}
