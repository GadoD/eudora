using System.Collections.Generic;
using UnityEngine;

// Inventário (paridade com navegador v16-v18): 5 espaços de armadura
// (capacete/peitoral/calças/botas/amuleto), arma principal + ANEL e
// mochila de 20 slots. Itens de build guardados como "id|raridade"
// (ver BuildItems); nomes antigos em português continuam funcionando.
// Clicar usa/equipa/vende material; clicar no equipado desequipa.
public class InventorySystem : MonoBehaviour
{
    public static readonly string[] ArmorSlots =
        { "Capacete", "Peitoral", "Calças", "Botas", "Amuleto" };
    public static readonly string[] WeaponSlots =
        { "Arma principal", "Anel" };

    public string[] Armor = new string[5];
    public string[] Weapons = new string[2];
    public string[] Items = new string[20];

    void Awake() { ResetInventory(); }

    public void ResetInventory()
    {
        Armor = new string[5];
        Weapons = new string[2];
        Items = new string[20];
        Weapons[0] = BuildItems.Encode("espada_ferro", 0);
        Items[0] = BuildItems.Encode("pocao_vida", 0);
        Items[1] = BuildItems.Encode("pocao_mana", 0);
        Items[2] = BuildItems.Encode("pocao_revive", 0);
        Items[3] = BuildItems.Encode("elixir_forca", 0);
        Items[4] = BuildItems.Encode("armadura_couro", 0);
        Items[5] = BuildItems.Encode("amuleto_sorte", 0);
        Items[6] = BuildItems.Encode("botas_cacador", 0);
        Items[7] = BuildItems.Encode("anel_critico", 0);
        BuildItems.OnEquipChanged();
    }


    // v22: arma separada da malha — equipar/desequipar a arma principal
    // mostra/esconde o modelo no socket (Arma_D / Arma_Costas) do grupo.
    public void RefreshWeaponVisuals()
    {
        bool show = !string.IsNullOrEmpty(Weapons[0]);
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Party == null) return;
        foreach (PlayerStats ps in gm.Party)
        {
            if (ps == null) continue;
            foreach (Transform t in ps.GetComponentsInChildren<Transform>(true))
                if (t.name == "Arma_D" || t.name == "Arma_Costas")
                    t.gameObject.SetActive(show);
        }
    }

    public bool AddItem(string item)
    {
        int empty = FirstEmptyItem();
        if (empty < 0) return false;
        Items[empty] = item;
        return true;
    }

    int FirstEmptyItem()
    {
        for (int i = 0; i < Items.Length; i++)
            if (string.IsNullOrEmpty(Items[i])) return i;
        return -1;
    }

    // Retorna uma mensagem para mostrar na tela.
    public string UseItem(int index, PlayerStats player)
    {
        if (index < 0 || index >= Items.Length) return "";
        string item = Items[index];
        if (string.IsNullOrEmpty(item)) return "";

        if (BuildItems.TryParse(item, out BuildItemDef def, out int rar))
        {
            if (def.kind == "use")
            {
                string msg = UseConsumable(def, player);
                if (msg != null) { Items[index] = ""; return msg; }
                return "Nada para fazer agora";
            }
            if (def.kind == "material")
            {
                int value = Mathf.RoundToInt(def.sell * Rarity.Mult[rar]);
                Items[index] = "";
                if (GameManager.Instance != null) GameManager.Instance.AddGold(value);
                return "💰 " + BuildItems.DisplayName(item) + " vendido por " + value + " ouro";
            }
            string[] arr; int slot;
            switch (def.kind)
            {
                case "arma": arr = Weapons; slot = 0; break;
                case "anel": arr = Weapons; slot = 1; break;
                case "capacete": arr = Armor; slot = 0; break;
                case "armadura": arr = Armor; slot = 1; break;
                case "calcas": arr = Armor; slot = 2; break;
                case "botas": arr = Armor; slot = 3; break;
                case "amuleto": arr = Armor; slot = 4; break;
                default: return BuildItems.DisplayName(item) + " — " + BuildItems.Describe(item);
            }
            string old = arr[slot];
            arr[slot] = item;
            Items[index] = old ?? "";
            BuildItems.OnEquipChanged();
            RefreshWeaponVisuals();
            return "✅ " + BuildItems.DisplayName(item) + " equipado (" + BuildItems.Describe(item) + ")";
        }
        return item;
    }

    string UseConsumable(BuildItemDef def, PlayerStats player)
    {
        GameManager gm = GameManager.Instance;
        switch (def.id)
        {
            case "pocao_vida":
                if (player != null) player.Heal(80f);
                return "🧪 Poção de Vida: +80 HP";
            case "pocao_mana":
                if (player != null) player.RestoreMana(60f);
                return "🧪 Poção de Mana: +60 mana";
            case "pocao_revive":
                int n = gm != null ? gm.ReviveAllies(0.5f) : 0;
                return n > 0 ? "✨ " + n + " aliado(s) revivido(s)!" : null;
            case "elixir_forca":
                if (player != null) { player.DamageMult = 1.5f; player.DamageT = 20f; }
                return "💪 Elixir de Força: dano x1.5 por 20s";
            default:
                return def.name + " usado";
        }
    }

    // Valor de venda: material = sell x raridade; equipamento/consumível =
    // 25% de um preço-base por raridade (Comum 40 ... Lendário 1600).
    public int SellValue(int index)
    {
        if (index < 0 || index >= Items.Length) return 0;
        string item = Items[index];
        if (string.IsNullOrEmpty(item)) return 0;
        if (BuildItems.TryParse(item, out BuildItemDef def, out int rar))
        {
            if (def.kind == "material")
                return Mathf.Max(1, Mathf.RoundToInt(def.sell * Rarity.Mult[rar]));
            int[] basePrice = { 40, 100, 240, 600, 1600 };
            return Mathf.Max(1, Mathf.RoundToInt(basePrice[Mathf.Clamp(rar, 0, 4)] * 0.25f));
        }
        return 5;
    }

    public string SellItem(int index)
    {
        if (index < 0 || index >= Items.Length) return "";
        string item = Items[index];
        if (string.IsNullOrEmpty(item)) return "";
        int value = SellValue(index);
        string name = BuildItems.DisplayName(item);
        Items[index] = "";
        if (GameManager.Instance != null) GameManager.Instance.AddGold(value);
        return "💰 " + name + " vendido por " + value + " ouro";
    }

    // Organiza a mochila: raridade maior primeiro, depois nome; vazios no fim.
    public void SortItems()
    {
        List<string> filled = new List<string>();
        foreach (string item in Items)
            if (!string.IsNullOrEmpty(item)) filled.Add(item);
        filled.Sort((a, b) =>
        {
            BuildItems.TryParse(a, out BuildItemDef da, out int ra);
            BuildItems.TryParse(b, out BuildItemDef db, out int rb);
            int byRarity = rb.CompareTo(ra);
            if (byRarity != 0) return byRarity;
            return string.Compare(BuildItems.DisplayName(a), BuildItems.DisplayName(b),
                System.StringComparison.CurrentCultureIgnoreCase);
        });
        for (int i = 0; i < Items.Length; i++)
            Items[i] = i < filled.Count ? filled[i] : "";
    }

    public string UnequipArmor(int slot)
    {
        if (slot < 0 || slot >= Armor.Length || string.IsNullOrEmpty(Armor[slot])) return "";
        int empty = FirstEmptyItem();
        if (empty < 0) return "Mochila cheia";
        Items[empty] = Armor[slot];
        Armor[slot] = "";
        BuildItems.OnEquipChanged();
        return BuildItems.DisplayName(Items[empty]) + " guardado na mochila";
    }

    public string UnequipWeapon(int slot)
    {
        if (slot < 0 || slot >= Weapons.Length || string.IsNullOrEmpty(Weapons[slot])) return "";
        int empty = FirstEmptyItem();
        if (empty < 0) return "Mochila cheia";
        Items[empty] = Weapons[slot];
        Weapons[slot] = "";
        BuildItems.OnEquipChanged();
        RefreshWeaponVisuals();
        return BuildItems.DisplayName(Items[empty]) + " guardado na mochila";
    }

    // ---------- v24: arrastar e soltar ----------
    // Slot equipado da UI: 0 Arma, 1 Capacete, 2 Peitoral, 3 Calcas,
    // 4 Botas, 5 Amuleto, 6 Anel. Retorna o kind aceito nesse slot.
    public static string KindForEquipUi(int uiSlot)
    {
        switch (uiSlot)
        {
            case 0: return "arma";
            case 1: return "capacete";
            case 2: return "armadura";
            case 3: return "calcas";
            case 4: return "botas";
            case 5: return "amuleto";
            case 6: return "anel";
            default: return "";
        }
    }

    string[] EquipArray(int uiSlot, out int slot)
    {
        if (uiSlot == 0) { slot = 0; return Weapons; }
        if (uiSlot == 6) { slot = 1; return Weapons; }
        slot = uiSlot - 1; return Armor;
    }

    public string EquippedAt(int uiSlot)
    {
        string[] arr = EquipArray(uiSlot, out int slot);
        return slot >= 0 && slot < arr.Length ? arr[slot] : "";
    }

    // Mochila -> mochila: troca de lugar (itens iguais so trocam, sem stack).
    public string MoveItem(int from, int to)
    {
        if (from < 0 || to < 0 || from >= Items.Length || to >= Items.Length || from == to) return "";
        if (string.IsNullOrEmpty(Items[from])) return "";
        string tmp = Items[to];
        Items[to] = Items[from];
        Items[from] = tmp ?? "";
        return "Item movido";
    }

    // Mochila -> equipado (arrastar pra cima do slot): so aceita o tipo
    // certo; o que estava equipado volta pro slot da mochila de origem.
    public string EquipFromBag(int bagIndex, int uiSlot)
    {
        if (bagIndex < 0 || bagIndex >= Items.Length) return "";
        string item = Items[bagIndex];
        if (string.IsNullOrEmpty(item)) return "";
        if (!BuildItems.TryParse(item, out BuildItemDef def, out int rar))
            return "Esse item nao equipa";
        if (def.kind != KindForEquipUi(uiSlot))
            return "Slot errado: " + def.name + " nao vai ai";
        string[] arr = EquipArray(uiSlot, out int slot);
        string old = arr[slot];
        arr[slot] = item;
        Items[bagIndex] = old ?? "";
        BuildItems.OnEquipChanged();
        RefreshWeaponVisuals();
        return "✅ " + BuildItems.DisplayName(item) + " equipado";
    }

    // Equipado -> mochila (arrastar pra um slot): troca se o item da
    // mochila for do mesmo tipo; slot vazio so guarda.
    public string UnequipToBag(int uiSlot, int bagIndex)
    {
        if (bagIndex < 0 || bagIndex >= Items.Length) return "";
        string[] arr = EquipArray(uiSlot, out int slot);
        if (slot < 0 || slot >= arr.Length || string.IsNullOrEmpty(arr[slot])) return "";
        string bagItem = Items[bagIndex];
        if (!string.IsNullOrEmpty(bagItem))
        {
            if (!BuildItems.TryParse(bagItem, out BuildItemDef def, out int rar) ||
                def.kind != KindForEquipUi(uiSlot))
                return "Slot ocupado por outro tipo de item";
        }
        Items[bagIndex] = arr[slot];
        arr[slot] = bagItem ?? "";
        BuildItems.OnEquipChanged();
        RefreshWeaponVisuals();
        return BuildItems.DisplayName(Items[bagIndex]) + " guardado na mochila";
    }
}
