using UnityEngine;

// v24: rotulo flutuante de quem espera na base (nome + classe, ou
// cadeado com o nivel que libera). Some no personagem ativo.
public class ParkedLabel : MonoBehaviour
{
    public PlayerStats Stats;
    TextMesh _tm;

    void Awake() { _tm = GetComponent<TextMesh>(); }

    void LateUpdate()
    {
        if (_tm == null) _tm = GetComponent<TextMesh>();
        if (_tm == null || Stats == null || Stats.Data == null) return;
        GameManager gm = GameManager.Instance;
        bool active = gm != null && gm.ActivePlayer == Stats;
        _tm.gameObject.SetActive(!active);
        if (active) return;
        _tm.text = Stats.Locked
            ? "🔒 " + Stats.Data.name + " (Nv. " + Stats.Data.unlockLevel + ")"
            : Stats.Data.name + " · " + Stats.Data.@class;
        _tm.color = Stats.Locked ? new Color(0.65f, 0.65f, 0.65f)
            : CombatSystem.ColorFromHex(Stats.Data.color);
        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;
    }
}
