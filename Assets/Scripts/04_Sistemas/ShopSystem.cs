using System.Collections.Generic;
using UnityEngine;

// Loja da Taverna (tecla L perto da Taverna, em -13, 25).
// Itens e preços de game-rules.json (iguais ao HTML v15, incluindo a
// Poção de Ressurreição de 350 ouro).
public class ShopSystem : MonoBehaviour
{
    public List<ShopItemData> Items = new List<ShopItemData>();

    void Awake() { LoadItems(); }

    public void LoadItems()
    {
        Items.Clear();
        GameRules rules = GameData.LoadRules();
        if (rules != null && rules.shopItems != null)
            Items.AddRange(rules.shopItems);
        if (Items.Count == 0)
        {
            // Fallback (mesmos valores do HTML) caso o JSON não carregue.
            Items.Add(new ShopItemData { id = "pocao-vida", name = "Poção de Vida (+60 HP)", cost = 50, heal = 60 });
            Items.Add(new ShopItemData { id = "pocao-mana", name = "Poção de Mana (mana cheia)", cost = 40, manaFull = true });
            Items.Add(new ShopItemData { id = "armadura", name = "Armadura (+20 HP máx)", cost = 300, maxHpBonus = 20 });
            Items.Add(new ShopItemData { id = "cristal-mana", name = "Cristal de Mana (+20 Mana máx)", cost = 250, maxMpBonus = 20 });
            Items.Add(new ShopItemData { id = "pocao-ressurreicao", name = "Poção de Ressurreição (revive todos os aliados caídos, 50% HP)", cost = 350, reviveAll = true });
        }
    }

    public bool IsNearTavern()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.ActivePlayer == null) return false;
        return IsNearTavern(gm.ActivePlayer.transform.position);
    }

    public bool IsNearTavern(Vector3 playerPos)
    {
        GameManager gm = GameManager.Instance;
        return gm != null ? gm.IsNearTavern(playerPos)
            : Vector3.Distance(new Vector3(playerPos.x, 0f, playerPos.z), new Vector3(-13f, 0f, 25f)) < 10f;
    }

    public bool BuyItem(int index)
    {
        if (index < 0 || index >= Items.Count) return false;
        ShopItemData item = Items[index];
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.ActivePlayer == null) return false;
        if (!gm.SpendGold(item.cost))
        {
            UiBridge.Toast("Ouro insuficiente");
            return false;
        }
        ApplyItem(gm.ActivePlayer, item);
        return true;
    }

    public bool BuyItem(string id)
    {
        for (int i = 0; i < Items.Count; i++)
            if (Items[i].id == id) return BuyItem(i);
        return false;
    }

    void ApplyItem(PlayerStats stats, ShopItemData item)
    {
        if (item.heal > 0) stats.Heal(item.heal);
        if (item.manaFull) stats.RestoreManaFull();
        if (item.maxHpBonus > 0)
        {
            stats.BonusHp += item.maxHpBonus;
            stats.MaxHp += item.maxHpBonus;
            stats.Hp += item.maxHpBonus;
        }
        if (item.maxMpBonus > 0)
        {
            stats.BonusMp += item.maxMpBonus;
            stats.MaxMp += item.maxMpBonus;
            stats.Mp += item.maxMpBonus;
        }
        if (item.reviveAll)
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                int n = gm.ReviveAllies(0.5f);
                UiBridge.Toast(n > 0 ? ("✨ " + n + " aliado(s) revivido(s)!") : "Nenhum aliado caído");
            }
        }
    }

    public bool BuySkill(PlayerStats stats, int i)
    {
        if (stats == null) return false;
        return stats.BuySkill(i);
    }

    public bool BuyAllSkills(PlayerStats stats)
    {
        if (stats == null) return false;
        return stats.BuyAllSkills();
    }
}
