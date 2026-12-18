using UnityEngine;

// Pickup simples: moeda de ouro, esfera vermelha (coração, +24 HP) ou azul (mana, +32 MP)
// flutuando; o jogador ativo coleta ao chegar perto (raio 1.8 m).
// Some após 26 s. Valores do HTML v15 (updatePickups / pickups do game-rules).
public class Pickup : MonoBehaviour
{
    public string Type = "heart"; // "heart" | "mana" | "gold"
    public int Amount; // ouro, quando Type == "gold"
    public float Life = 26f;

    float _t;

    public static Pickup SpawnGold(int amount, Vector3 pos)
    {
        Pickup p = Spawn("gold", pos);
        p.Amount = Mathf.Max(1, amount);
        return p;
    }

    public static Pickup Spawn(string type, Vector3 pos)
    {
        bool gold = type == "gold";
        GameObject go = GameObject.CreatePrimitive(gold ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
        go.name = gold ? "Moeda de ouro" : "Pickup " + type;
        go.transform.position = new Vector3(pos.x, 0.8f, pos.z);
        go.transform.localScale = gold ? new Vector3(0.55f, 0.07f, 0.55f) : Vector3.one * 0.56f;
        if (gold) go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        var rend = go.GetComponent<Renderer>();
        if (rend != null)
            rend.material = CombatSystem.FxMaterial(
                gold ? new Color(1f, 0.78f, 0.15f)
                : type == "heart" ? new Color(1f, 0.29f, 0.35f) : new Color(0.29f, 0.66f, 1f));
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        Pickup p = go.AddComponent<Pickup>();
        p.Type = type;
        GameRules rules = GameData.LoadRules();
        if (rules != null && rules.pickups != null) p.Life = rules.pickups.lifeSeconds;
        return p;
    }

    public static void ClearAll()
    {
        foreach (Pickup p in Object.FindObjectsByType<Pickup>())
            if (p != null) Object.Destroy(p.gameObject);
    }

    void Update()
    {
        _t += Time.deltaTime;
        Life -= Time.deltaTime;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, 0.8f + Mathf.Sin(_t * 3f) * 0.18f, p.z);
        if (Type == "gold") transform.Rotate(0f, 180f * Time.deltaTime, 0f, Space.World);
        if (Life <= 0f) { Destroy(gameObject); return; }

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.ActivePlayer == null || gm.ActivePlayer.Dead) return;
        float radius = 1.8f;
        GameRules rules = GameData.LoadRules();
        if (rules != null && rules.pickups != null) radius = rules.pickups.radius;
        if (Vector3.Distance(gm.ActivePlayer.transform.position, transform.position) >= radius) return;

        PlayerStats a = gm.ActivePlayer;
        if (Type == "gold")
        {
            gm.AddGold(Amount);
            UiBridge.Toast("+" + Amount + " de ouro");
        }
        else if (Type == "heart")
        {
            int heal = rules != null && rules.pickups != null ? rules.pickups.heartHeal : 24;
            a.Heal(heal);
        }
        else
        {
            int mana = rules != null && rules.pickups != null ? rules.pickups.manaRestore : 32;
            a.RestoreMana(mana);
        }
        Destroy(gameObject);
    }
}
