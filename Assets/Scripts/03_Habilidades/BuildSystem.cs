using System.Collections.Generic;
using UnityEngine;

// 🛠 Build: monta o Loadout (5 slots Q/E/R/F/G) de cada herói a partir do
// pool de 63 poderes (characters.json) + poderes comprados na loja (PowerShop).
public class BuildSystem : MonoBehaviour
{
    public List<PowerData> Pool = new List<PowerData>();

    void Awake() { LoadPool(); }

    public void LoadPool()
    {
        Pool.Clear();
        PowerData[] pool = GameData.LoadPool();
        if (pool != null) Pool.AddRange(pool);
    }

    public PowerData FindPower(string name)
    {
        foreach (PowerData p in Pool)
            if (p != null && p.name == name) return p;
        return null;
    }

    public bool EquipPower(PlayerStats stats, int slot, PowerData power)
    {
        if (stats == null || slot < 0 || slot >= 5) return false;
        if (stats.Loadout == null) stats.Loadout = new PowerData[5];
        stats.Loadout[slot] = power;
        return true;
    }

    // Overload pedido pela UI (contrato antigo): equipa no 1º slot vazio.
    // Retorna false se não houver slot vazio.
    public bool EquipPower(PlayerStats stats, PowerData power)
    {
        if (stats == null) return false;
        if (stats.Loadout == null) stats.Loadout = new PowerData[5];
        for (int i = 0; i < 5; i++)
            if (stats.Loadout[i] == null) return EquipPower(stats, i, power);
        return false;
    }

    public bool RemovePower(PlayerStats stats, int slot)
    {
        return EquipPower(stats, slot, null);
    }

    // 5 poderes aleatórios distintos do pool.
    public void RandomEquip(PlayerStats stats)
    {
        if (stats == null || Pool.Count == 0) return;
        List<PowerData> copy = new List<PowerData>(Pool);
        for (int slot = 0; slot < 5 && copy.Count > 0; slot++)
        {
            int i = Random.Range(0, copy.Count);
            EquipPower(stats, slot, copy[i]);
            copy.RemoveAt(i);
        }
    }

    public void ResetToDefault(PlayerStats stats)
    {
        if (stats == null) return;
        stats.Loadout = (PowerData[])stats.DefaultLoadout.Clone();
    }
}
