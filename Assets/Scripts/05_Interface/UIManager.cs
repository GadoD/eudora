// UIManager.cs — HUD completa da Vila do Paulo (navegador v15) construída em
// runtime, sem depender de prefabs nem de cena pronta.
//
// Como usar: o MapBuilderEditor cria um Canvas "HUD" com este componente.
// No Awake ele constrói tudo (TopLeft, PowerSlots,
// BossBar, Minimapa, ZoneLabel, KillsLabel, ToastArea, botões e os
// painéis Loja / Build / Dificuldade / Pausa / Fim de jogo).
// Todo texto de UI está em pt-BR. Sem sons, sem mobile.
//
// CONTRATO COM OS SISTEMAS (verificado contra os .cs reais em 08/12):
// GameManager.Instance: Levels (Level, Xp, XpNeed ESTÁTICO em LevelSystem),
// Party, ActiveIndex, ActivePlayer, ActiveController (PlayerController com
// ReleaseCursor()), Gold, Kills, CastleKills/CastleReady/CastleClaimed,
// IsGameOver, IsPaused, SwitchTo(int), CycleNext(), ReviveAlly(PlayerStats,float)
// (SEM custo), ReviveAtTavern(int) (150 ouro, só na Vila — é o que a UI usa),
// ReviveAllies(float)->int, RestartGame(), SetPaused(bool),
// IsInSafeZone(Vector3), IsNearTavern(Vector3), ClaimCastleChest(),
// Difficulty (CurrentMode, SetDifficulty(string) / SetDifficulty(string,bool)),
// Shop (Items List<ShopItemData>, BuyItem(int), BuySkill(PlayerStats,int),
// BuyAllSkills(PlayerStats)), Build (Pool, EquipPower(PlayerStats,int,PowerData)
// e overload EquipPower(PlayerStats,PowerData) = 1º slot vazio, RemovePower,
// RandomEquip, ResetToDefault), Spawner (SpawnMass(int,string,int),
// SpawnElite(int n)=n monstros tier 3, SpawnLegendary(int n)=n tier 4,
// KillAll()), Bosses (SpawnBoss(string,bool), SpawnAllBosses(),
// NearestAliveBoss(Vector3)->EnemyAI),
// Combat (TryCast(PlayerStats,int)->bool).
// PlayerStats: Data (id,name,class,color,hp,mp), Hp/MaxHp/Mp/MaxMp, Dead,
// Locked, SkillLevels int[4], Loadout PowerData[4], SkillCost(int slot)
// (-1 = nível máx, -2 = slot vazio).
// PowerData: name, dtype ("fisico"/"magico"), cost, cooldown, damage, type,
// range, from.
// EnemyAI (retorno de NearestAliveBoss): Data.name, Hp, MaxHp (campos públicos).
//
// MÉTODOS QUE O UiBridge CHAMA POR REFLEXÃO (existem aqui como wrappers):
//   ShowShop/ShowBuild, ClosePanels, ShowGameOver(int),
//   SetPausedUI(bool), OnPartyChanged, OnRestart, Toast,
//   RequestExtremeConfirmation(Action).
// Todas as chamadas aos sistemas são null-safe (?. ou checagem de nulo).
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    // ---------- estado ----------
    bool _gameOverShown, _extremeArmed;
    System.Action _pendingExtremeAction; // confirmação da Extrema pedida via UiBridge
    int _buildChar;
    float _hudTimer, _mmTimer;
    float[] _slotCd = new float[5], _slotCdMax = new float[5];

    // ---------- referências de UI ----------
    Font _font;
    GameObject _panelShop, _panelBuild, _panelInventory, _panelDiff, _panelPause, _panelGameOver, _panelChars;
    Button[] _charBtns = new Button[6];
    Text[] _charInfo = new Text[6];
    Image[] _charStrip = new Image[6];
    Text _nameText, _hpText, _mpText, _xpText, _goldText;
    Text _zoneText, _killsText, _diffBtnText, _shopGoldText, _gameOverText, _objectiveText, _buildSummaryText;
    Image _hpFill, _mpFill, _xpFill;
    GameObject _shopBtn;
    Transform _shopContent, _buildCharRow, _buildSlotsContent, _buildPoolContent, _toastArea;
    Text[] _itemLabels = new Text[20];
    Button _extremeBtn;
    RawImage _mmImage; Texture2D _mmTex; Color32[] _mmPixels;
    Text[] _slotName = new Text[5], _slotCost = new Text[5], _slotLvl = new Text[5], _slotCdText = new Text[5];
    Image[] _slotCdFill = new Image[5];
    Image[] _slotIcon = new Image[5], _slotBg = new Image[5];
    Text[] _slotIconText = new Text[5], _slotLock = new Text[5];
    // chips do grupo (abaixo do card) + prompt de interação
    Button[] _partyBtns = new Button[6];
    Text[] _partyName = new Text[6], _partyStatus = new Text[6];
    Image[] _partyHpFill = new Image[6], _partyBg = new Image[6];
    Outline[] _partyOutline = new Outline[6];
    GameObject _promptGo; Text _promptText;
    static string _promptPending;
    // inventário redesenhado
    int _selectedItem = -1;
    Button[] _equipBtns = new Button[7], _itemBtns = new Button[20];
    Text[] _equipName = new Text[7], _equipIcon = new Text[7], _itemIcon = new Text[20];
    Outline[] _equipOutline = new Outline[7], _itemOutline = new Outline[20];
    Text _invHeaderText, _detailName, _detailInfo;
    Button _useBtn, _sellBtn;
    Vector3 _mmCenter; float _mmRange = 120f;

    class ToastItem { public GameObject go; public float left; }
    List<ToastItem> _toasts = new List<ToastItem>();

    struct ShopRow { public string name; public int cost; }
    struct ShopItemDef { public string name, desc; public int cost; public ShopItemDef(string n, string d, int c) { name = n; desc = d; cost = c; } }
    static readonly ShopItemDef[] FallbackItems =
    {
        new ShopItemDef("🧪 Poção de Vida", "+60 HP", 50),
        new ShopItemDef("🔮 Poção de Mana", "mana cheia", 40),
        new ShopItemDef("🛡 Armadura", "+20 HP máx", 300),
        new ShopItemDef("💎 Cristal de Mana", "+20 Mana máx", 250),
        new ShopItemDef("💚 Poção de Ressurreição", "revive todos os aliados caídos, 50% HP", 350),
    };

    // ---------- ciclo de vida ----------
    void Awake()
    {
        Instance = this;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica" }, 16);
        BuildUI();
    }

    void Start()
    {
        // Play na Unity ja entra jogando: sem painel inicial.
        LockCursor();
        ApplyPrompt(_promptPending);
        RefreshPowers();
        RefreshHud();
    }

    void Update()
    {
        for (int i = 0; i < 5; i++)
        {
            if (_slotCd[i] > 0f) { _slotCd[i] -= Time.deltaTime; if (_slotCd[i] < 0f) _slotCd[i] = 0f; }
            if (_slotCdFill[i] != null)
                _slotCdFill[i].fillAmount = _slotCdMax[i] > 0f ? Mathf.Clamp01(_slotCd[i] / _slotCdMax[i]) : 0f;
            if (_slotCdText[i] != null)
                _slotCdText[i].text = _slotCd[i] > 0f ? Mathf.CeilToInt(_slotCd[i]).ToString() : "";
        }

        for (int i = _toasts.Count - 1; i >= 0; i--)
        {
            _toasts[i].left -= Time.deltaTime;
            if (_toasts[i].left <= 0f) { Destroy(_toasts[i].go); _toasts.RemoveAt(i); }
        }

        // v24: com QUALQUER painel aberto o cursor fica visivel e livre.
        if (AnyPanelOpen() && Cursor.lockState == CursorLockMode.Locked) UnlockCursor();
        if (AdminPanel.IsOpen || MapPanel.IsOpen) return;
        // ÚNICO lugar dos toggles L/B/I/Tab/Esc (GameManager NÃO deve repetir).
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.Escape)) { if (AnyPanelOpen()) HideAllPanels(); else UnlockCursor(); } // Esc solta o cursor p/ clicar no HUD; clique no jogo trava de novo
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.L)) { if (_panelShop.activeSelf) CloseShop(); else OpenShop(); }
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.Tab) || GameInput.KeyDown(UnityEngine.InputSystem.Key.I)) { if (_panelInventory.activeSelf) CloseInventory(); else OpenInventory(); }
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.B)) { if (_panelBuild.activeSelf) CloseBuild(); else OpenBuild(); }
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.C)) { if (_panelChars.activeSelf) CloseChars(); else OpenChars(); }

        _hudTimer += Time.deltaTime;
        if (_hudTimer >= 0.15f) { _hudTimer = 0f; RefreshHud(); }
        _mmTimer += Time.deltaTime;
        if (_mmTimer >= 0.2f) { _mmTimer = 0f; DrawMinimap(); }

        var gm = GameManager.Instance;
        if (gm != null && gm.IsGameOver && !_gameOverShown) ShowGameOver();
    }

    // ---------- API pública (o GameManager chama) ----------
    public void Toast(string msg)
    {
        if (_toastArea == null || string.IsNullOrEmpty(msg)) return;
        while (_toasts.Count >= 5) { Destroy(_toasts[0].go); _toasts.RemoveAt(0); }
        GameObject t = new GameObject("Toast", typeof(RectTransform), typeof(Image));
        t.transform.SetParent(_toastArea, false);
        t.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
        LayoutElement le = t.AddComponent<LayoutElement>();
        le.preferredHeight = 34f; le.minHeight = 34f;
        // Image e Text sao ambos Graphic: nao podem ficar no mesmo
        // GameObject (o AddComponent<Text> voltava null e quebrava aqui).
        // O texto vai num filho que ocupa o fundo inteiro.
        GameObject textGo = new GameObject("Texto", typeof(RectTransform));
        textGo.transform.SetParent(t.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero; textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(8f, 0f); textRt.offsetMax = new Vector2(-8f, 0f);
        Text tx = textGo.AddComponent<Text>();
        tx.font = _font; tx.text = msg; tx.fontSize = 15; tx.color = Color.white;
        tx.alignment = TextAnchor.MiddleCenter;
        tx.horizontalOverflow = HorizontalWrapMode.Wrap;
        _toasts.Add(new ToastItem { go = t, left = 3f });
    }

    // Prompt de interação (E / baú / portal...): IslandSystem, GameManager e
    // WorldLife chamam UIManager.SetPrompt(texto); null/vazio esconde.
    public static void SetPrompt(string text)
    {
        _promptPending = text;
        if (Instance != null) Instance.ApplyPrompt(text);
    }

    void ApplyPrompt(string text)
    {
        if (_promptGo == null) return;
        bool show = !string.IsNullOrEmpty(text);
        _promptGo.SetActive(show);
        if (show && _promptText != null) _promptText.text = text;
    }

    public void ShowDifficultyPanel()
    {
        HideAllPanels();
        _extremeArmed = false;
        if (_extremeBtn != null) SetButtonLabel(_extremeBtn, "Extrema ⚠ reseta tudo");
        _panelDiff.SetActive(true);
        UnlockCursor();
    }

    public void ShowGameOver()
    {
        _gameOverShown = true;
        var gm = GameManager.Instance;
        if (_gameOverText != null)
            _gameOverText.text = "💀 Fim de jogo — todos caíram\nVocê derrotou " + (gm != null ? gm.Kills : 0) + " inimigos.";
        _panelGameOver.SetActive(true);
        UnlockCursor();
    }

    // Overload usado pelo UiBridge (GameManager.GameOver passa o nº de kills).
    public void ShowGameOver(int kills)
    {
        _gameOverShown = true;
        if (_gameOverText != null)
            _gameOverText.text = "💀 Fim de jogo — todos caíram\nVocê derrotou " + kills + " inimigos.";
        if (_panelGameOver != null) _panelGameOver.SetActive(true);
        UnlockCursor();
    }

    // ---------- wrappers do contrato UiBridge (sistemas chamam por reflexão) ----------
    public void ShowShop() => OpenShop();
    public void ShowBuild() => OpenBuild();
    public void ClosePanels() => HideAllPanels();

    public void SetPausedUI(bool paused)
    {
        if (_panelPause != null) _panelPause.SetActive(paused);
    }

    public void OnPartyChanged()
    {
        RefreshPowers();
        RefreshParty();
    }

    public void OnRestart()
    {
        _gameOverShown = false;
        if (_panelGameOver != null) _panelGameOver.SetActive(false);
        RefreshPowers();
        RefreshHud();
    }

    // Confirmação da Extrema pedida pelo DifficultySystem (via UiBridge).
    // Guarda a ação e abre o painel de dificuldade com a Extrema já armada:
    // o jogador confirma clicando em "Extrema" no painel; aí a ação é
    // executada em OnDifficultyChosen. Se o jogador escolher outra
    // dificuldade, a ação pendente é descartada.
    public void RequestExtremeConfirmation(System.Action onConfirmed)
    {
        if (onConfirmed == null) return;
        _pendingExtremeAction = onConfirmed;
        ShowDifficultyPanel();
        _extremeArmed = true;
        if (_extremeBtn != null) SetButtonLabel(_extremeBtn, "Confirmar Extrema?");
        Toast("⚠ A Extrema reseta tudo! Clique em Extrema para confirmar.");
    }

    public void HideAllPanels()
    {
        if (_panelShop != null) _panelShop.SetActive(false);
        if (_panelBuild != null) _panelBuild.SetActive(false);
        if (_panelInventory != null) _panelInventory.SetActive(false);
        if (_panelDiff != null) _panelDiff.SetActive(false);
        if (_panelChars != null) _panelChars.SetActive(false);
        var gm = GameManager.Instance;
        if (gm != null && !gm.IsGameOver && !gm.IsPaused) LockCursor();
    }

    public void OpenShop()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        Vector3 pos = gm.ActivePlayer != null ? gm.ActivePlayer.transform.position : Vector3.zero;
        if (!gm.IsNearTavern(pos)) { Toast("Vá até a Taverna para abrir a loja"); return; }
        HideAllPanels();
        _panelShop.SetActive(true);
        RefreshShop();
        UnlockCursor();
    }
    public void CloseShop() { _panelShop.SetActive(false); if (!AnyPanelOpen()) LockCursorIfPlaying(); }

    public void OpenBuild()
    {
        HideAllPanels();
        _panelBuild.SetActive(true);
        RefreshBuild();
        UnlockCursor();
    }
    public void CloseBuild() { _panelBuild.SetActive(false); if (!AnyPanelOpen()) LockCursorIfPlaying(); }

    public void OpenInventory()
    {
        HideAllPanels();
        _panelInventory.SetActive(true);
        RefreshInventory();
        UnlockCursor();
    }
    public void CloseInventory() { _panelInventory.SetActive(false); if (!AnyPanelOpen()) LockCursorIfPlaying(); }

    // v24: escolher personagem separadamente (tecla C). Quem nao esta
    // ativo fica parado na base; selecionar troca o controle na base.
    public void OpenChars()
    {
        HideAllPanels();
        _panelChars.SetActive(true);
        RefreshChars();
        UnlockCursor();
    }
    public void CloseChars() { _panelChars.SetActive(false); if (!AnyPanelOpen()) LockCursorIfPlaying(); }

    void RefreshChars()
    {
        GameManager gm = GameManager.Instance;
        for (int i = 0; i < 6; i++)
        {
            if (_charBtns[i] == null) continue;
            PlayerStats p = gm != null && gm.Party != null && i < gm.Party.Count ? gm.Party[i] : null;
            _charBtns[i].gameObject.SetActive(p != null);
            if (p == null) continue;
            bool active = gm != null && i == gm.ActiveIndex;
            if (_charStrip[i] != null) _charStrip[i].color = p.Locked ? new Color(0.35f, 0.35f, 0.38f) : ParseColor(p.Data);
            if (_charInfo[i] != null)
                _charInfo[i].text = (i + 1) + " · " + NameOf(p) + "\n" + (p.Data != null ? p.Data.@class : "") +
                    "\nHP " + p.Hp + "/" + p.MaxHp +
                    (p.Locked ? "\n🔒 Libera no nível " + (p.Data != null ? p.Data.unlockLevel : 0)
                     : p.Dead ? "\n💀 Caído (reviva na Vila)"
                     : active ? "\n▶ ATIVO" : "\nNa base — clique p/ jogar");
            _charBtns[i].interactable = !p.Locked && !p.Dead && !active;
            TintButton(_charBtns[i], active ? new Color(0.2f, 0.16f, 0.07f, 0.95f)
                : p.Locked || p.Dead ? new Color(0.08f, 0.08f, 0.09f, 0.92f)
                : new Color(0.13f, 0.12f, 0.2f, 0.95f));
        }
    }

    static string KindEmoji(string kind)
    {
        switch (kind)
        {
            case "arma": return "⚔️";
            case "anel": return "💍";
            case "capacete": return "🪖";
            case "armadura": return "🛡️";
            case "calcas": return "👖";
            case "botas": return "🥾";
            case "amuleto": return "📿";
            case "use": return "🧪";
            case "material": return "💎";
            default: return "📦";
        }
    }

    static string ShortName(string entry)
    {
        if (BuildItems.TryParse(entry, out BuildItemDef def, out int rar))
            return def.name;
        return entry ?? "";
    }

    // Ordem da linha de equipados: Arma, Capacete, Peitoral, Calças, Botas, Amuleto, Anel.
    static string EquippedEntry(InventorySystem inv, int i)
    {
        if (inv == null) return "";
        switch (i)
        {
            case 0: return inv.Weapons[0];
            case 6: return inv.Weapons[1];
            default: return inv.Armor[i - 1];
        }
    }

    void SelectItem(int index)
    {
        _selectedItem = index;
        RefreshInventory();
    }

    void RefreshInventory()
    {
        GameManager gm = GameManager.Instance;
        InventorySystem inv = gm != null ? gm.Inventory : null;
        if (inv == null) return;
        if (_invHeaderText != null)
            _invHeaderText.text = "🪙 Ouro: " + gm.Gold + "    ⭐ Nível " + (gm.Levels != null ? gm.Levels.Level : 1) +
                "    (clique num item para ver os detalhes)";

        for (int i = 0; i < 7; i++)
        {
            string entry = EquippedEntry(inv, i);
            bool empty = string.IsNullOrEmpty(entry);
            if (_equipName[i] != null)
            {
                _equipName[i].text = empty ? "— vazio —" : ShortName(entry);
                _equipName[i].color = empty ? new Color(0.6f, 0.6f, 0.6f) : BuildItems.EntryColor(entry);
            }
            if (_equipIcon[i] != null)
                _equipIcon[i].text = empty ? "·" :
                    (BuildItems.TryParse(entry, out BuildItemDef d, out int r) ? KindEmoji(d.kind) : "📦");
            if (_equipOutline[i] != null)
            {
                _equipOutline[i].effectColor = empty ? new Color(0.35f, 0.35f, 0.4f, 0.8f) : BuildItems.EntryColor(entry);
                _equipOutline[i].effectDistance = new Vector2(2f, 2f);
            }
            if (_equipBtns[i] != null) _equipBtns[i].interactable = true; // v24: alvo de arrastar mesmo vazio
        }

        for (int i = 0; i < 20 && i < inv.Items.Length; i++)
        {
            string entry = inv.Items[i];
            bool empty = string.IsNullOrEmpty(entry);
            if (_itemLabels[i] != null)
            {
                _itemLabels[i].text = empty ? "" : ShortName(entry);
                _itemLabels[i].color = empty ? Color.gray : BuildItems.EntryColor(entry);
            }
            if (_itemIcon[i] != null)
                _itemIcon[i].text = empty ? "" :
                    (BuildItems.TryParse(entry, out BuildItemDef d, out int r) ? KindEmoji(d.kind) : "📦");
            if (_itemOutline[i] != null)
            {
                bool sel = i == _selectedItem && !empty;
                _itemOutline[i].effectColor = sel ? new Color(1f, 0.85f, 0.3f, 1f)
                    : empty ? new Color(0.3f, 0.3f, 0.35f, 0.7f) : BuildItems.EntryColor(entry);
                _itemOutline[i].effectDistance = sel ? new Vector2(3f, 3f) : new Vector2(2f, 2f);
            }
            if (_itemBtns[i] != null)
            {
                Image bg = _itemBtns[i].GetComponent<Image>();
                if (bg != null) bg.color = empty ? new Color(0.07f, 0.07f, 0.1f, 0.6f)
                    : i == _selectedItem ? new Color(0.22f, 0.18f, 0.1f, 0.95f)
                    : new Color(0.13f, 0.12f, 0.2f, 0.92f);
            }
        }

        // Painel de detalhes do item selecionado.
        string selEntry = _selectedItem >= 0 && _selectedItem < inv.Items.Length ? inv.Items[_selectedItem] : "";
        bool hasSel = !string.IsNullOrEmpty(selEntry);
        if (_detailName != null)
        {
            _detailName.text = hasSel ? BuildItems.DisplayName(selEntry) : "Selecione um item";
            _detailName.color = hasSel ? BuildItems.EntryColor(selEntry) : new Color(0.75f, 0.75f, 0.75f);
        }
        if (_detailInfo != null)
        {
            if (hasSel && BuildItems.TryParse(selEntry, out BuildItemDef def, out int rar))
            {
                string kindLabel = def.kind == "use" ? "Consumível" : def.kind == "material" ? "Material"
                    : "Equipamento (" + def.kind + ")";
                _detailInfo.text = "Raridade: " + Rarity.Name(rar) + "\nTipo: " + kindLabel +
                    (string.IsNullOrEmpty(def.build) ? "" : "\nBuild: " + def.build) +
                    "\n\n" + BuildItems.Describe(selEntry) +
                    (string.IsNullOrEmpty(def.desc) || def.kind == "use" || def.kind == "material" ? "" : "\n" + def.desc);
            }
            else _detailInfo.text = hasSel ? selEntry : "Clique num slot da mochila para ver nome, raridade, build e atributos aqui.";
        }
        if (_useBtn != null)
        {
            _useBtn.interactable = hasSel;
            string label = "Usar / Equipar";
            if (hasSel && BuildItems.TryParse(selEntry, out BuildItemDef def2, out int r2))
                label = def2.kind == "use" ? "🧪 Usar" : def2.kind == "material" ? "💰 Vender material" : "✅ Equipar";
            SetButtonLabel(_useBtn, label);
        }
        if (_sellBtn != null)
        {
            _sellBtn.interactable = hasSel;
            SetButtonLabel(_sellBtn, hasSel ? "💰 Vender por " + inv.SellValue(_selectedItem) + " ouro" : "💰 Vender");
        }
        if (_buildSummaryText != null)
            _buildSummaryText.text = "🧩 " + BuildItems.Summary();
    }


    // ---------- v24: cliques e arrastar no inventario ----------
    // kind 0 = mochila, 1 = equipado. Clique seleciona; 2 cliques ou
    // botao direito usa/equipa (mochila) ou guarda (equipado).
    public void OnSlotClicked(int kind, int index, bool rightButton, int clickCount)
    {
        GameManager gm = GameManager.Instance;
        InventorySystem inv = gm != null ? gm.Inventory : null;
        if (inv == null) return;
        UnlockCursor(); // clicar em slot NUNCA trava/esconde o mouse
        if (kind == 0)
        {
            SelectItem(index);
            if ((rightButton || clickCount >= 2) && !string.IsNullOrEmpty(inv.Items[index]))
            {
                string msg = inv.UseItem(index, gm.ActivePlayer);
                if (!string.IsNullOrEmpty(msg)) Toast(msg);
                RefreshInventory(); RefreshHud();
            }
        }
        else if (rightButton || clickCount >= 2)
        {
            string msg = index == 0 ? inv.UnequipWeapon(0)
                : index == 6 ? inv.UnequipWeapon(1) : inv.UnequipArmor(index - 1);
            if (!string.IsNullOrEmpty(msg)) Toast(msg);
            RefreshInventory(); RefreshHud();
        }
    }

    public string SlotEntryText(int kind, int index)
    {
        InventorySystem inv = GameManager.Instance != null ? GameManager.Instance.Inventory : null;
        if (inv == null) return "";
        string entry = kind == 0
            ? (index >= 0 && index < inv.Items.Length ? inv.Items[index] : "")
            : inv.EquippedAt(index);
        return string.IsNullOrEmpty(entry) ? "" : ShortName(entry);
    }

    public void OnSlotDrop(int fromKind, int fromIndex, int toKind, int toIndex)
    {
        GameManager gm = GameManager.Instance;
        InventorySystem inv = gm != null ? gm.Inventory : null;
        if (inv == null) return;
        string msg = "";
        if (fromKind == 0 && toKind == 0) { msg = inv.MoveItem(fromIndex, toIndex); _selectedItem = toIndex; }
        else if (fromKind == 0 && toKind == 1) msg = inv.EquipFromBag(fromIndex, toIndex);
        else if (fromKind == 1 && toKind == 0) msg = inv.UnequipToBag(fromIndex, toIndex);
        if (!string.IsNullOrEmpty(msg)) Toast(msg);
        RefreshInventory(); RefreshHud();
        UnlockCursor();
    }

    public bool AnyPanelOpen()
    {
        return (_panelShop != null && _panelShop.activeSelf)
            || (_panelBuild != null && _panelBuild.activeSelf)
            || (_panelInventory != null && _panelInventory.activeSelf)
            || (_panelDiff != null && _panelDiff.activeSelf)
            || (_panelChars != null && _panelChars.activeSelf);
    }

    public void TryCastSlot(int i)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        var active = gm.ActivePlayer;
        if (active == null || active.Dead) return;
        if (i < 0 || i > 4) return;
        if (active.SkillLevels != null && i < active.SkillLevels.Length && active.SkillLevels[i] == 0)
        {
            Toast("🔒 Habilidade bloqueada — compre na Loja da Taverna.");
            return;
        }
        bool ok = false;
        try { ok = gm.Combat != null && gm.Combat.TryCast(active, i); } catch (Exception e) { Debug.LogWarning("TryCast falhou: " + e.Message); }
        if (ok)
        {
            PowerData p = GetLoadoutPower(active, i);
            float cd = p != null ? p.cooldown : 1f;
            if (cd <= 0f) cd = 1f;
            _slotCdMax[i] = cd; _slotCd[i] = cd;
            RefreshPowers();
        }
    }

    // ---------- cursor ----------
    void LockCursorIfPlaying()
    {
        var gm = GameManager.Instance;
        if (gm != null && !gm.IsGameOver && !gm.IsPaused) LockCursor();
    }

    void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void UnlockCursor()
    {
        var gm = GameManager.Instance;
        try { gm?.ActiveController?.ReleaseCursor(); } catch (Exception e) { Debug.LogWarning("ReleaseCursor falhou: " + e.Message); }
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // ---------- helpers de dados (null-safe) ----------
    static string NameOf(PlayerStats s)
    {
        if (s == null) return "?";
        if (s.Data != null && !string.IsNullOrEmpty(s.Data.name)) return s.Data.name;
        return s.gameObject.name;
    }

    static PowerData GetLoadoutPower(PlayerStats s, int i)
    {
        if (s == null || i < 0 || i > 4) return null;
        if (s.Loadout != null && i < s.Loadout.Length) return s.Loadout[i];
        return null;
        // Sem fallback para Data.powers: um poder removido na Build tem de
        // aparecer como slot vazio (o fallback antigo escondia a remoção).
    }

    static Color ParseColor(CharacterData d)
    {
        if (d != null && !string.IsNullOrEmpty(d.color) && ColorUtility.TryParseHtmlString(d.color, out Color c)) return c;
        return Color.white;
    }

    static string DiffLabel(object mode)
    {
        string s = mode != null ? mode.ToString().ToLowerInvariant() : "facil";
        if (s.Contains("extrema")) return "Extrema";
        if (s.Contains("dificil") || s.Contains("difícil")) return "Difícil";
        if (s.Contains("normal")) return "Normal";
        return "Fácil";
    }

    // ---------- reflection (só p/ tipos que o contrato não fixou) ----------
    static object GetMember(object obj, params string[] names)
    {
        if (obj == null) return null;
        Type t = obj.GetType();
        foreach (string n in names)
        {
            PropertyInfo p = t.GetProperty(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (p != null && p.CanRead) { try { return p.GetValue(obj, null); } catch { } }
            FieldInfo f = t.GetField(n, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null) { try { return f.GetValue(obj); } catch { } }
        }
        foreach (PropertyInfo p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            foreach (string n in names)
                if (string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase) && p.CanRead)
                { try { return p.GetValue(obj, null); } catch { } }
        }
        foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            foreach (string n in names)
                if (string.Equals(f.Name, n, StringComparison.OrdinalIgnoreCase))
                { try { return f.GetValue(obj); } catch { } }
        }
        return null;
    }

    static bool TryGetPosition(object obj, out Vector3 pos)
    {
        pos = Vector3.zero;
        if (obj is Component c) { pos = c.transform.position; return true; }
        if (obj is GameObject g) { pos = g.transform.position; return true; }
        object p = GetMember(obj, "Position", "position");
        if (p is Vector3 v) { pos = v; return true; }
        object tr = GetMember(obj, "transform", "Transform");
        if (tr is Transform t) { pos = t.position; return true; }
        return false;
    }

    // ---------- construção de UI (helpers) ----------
    static GameObject GO(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        return g;
    }

    static RectTransform RT(GameObject g, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        RectTransform rt = g.GetComponent<RectTransform>();
        if (rt == null) rt = g.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos; rt.sizeDelta = size;
        return rt;
    }

    Text AddText(GameObject parent, string name, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        GameObject g = GO(name, parent.transform);
        Text t = g.AddComponent<Text>();
        t.font = _font; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    Button AddButton(GameObject parent, string name, string label, int fontSize, Action onClick)
    {
        GameObject g = GO(name, parent.transform);
        Image img = g.AddComponent<Image>();
        img.color = new Color(0.32f, 0.22f, 0.55f, 0.95f);
        Button b = g.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.32f, 0.22f, 0.55f, 0.95f);
        cb.highlightedColor = new Color(0.45f, 0.32f, 0.75f, 1f);
        cb.pressedColor = new Color(0.20f, 0.14f, 0.40f, 1f);
        cb.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.8f);
        b.colors = cb;
        GameObject tg = GO("Texto", g.transform);
        Text t = tg.AddComponent<Text>();
        t.font = _font; t.text = label; t.fontSize = fontSize; t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        RectTransform trt = tg.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    static void SetButtonLabel(Button b, string label)
    {
        if (b == null) return;
        Text t = b.GetComponentInChildren<Text>();
        if (t != null) t.text = label;
    }

    static void ClearChildren(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject);
    }

    // Posiciona filho a partir do canto superior-esquerdo do pai (x,y = distância das bordas).
    static RectTransform RectTL(GameObject g, float x, float y, float w, float h)
    {
        RectTransform rt = g.GetComponent<RectTransform>();
        if (rt == null) rt = g.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    static void TintButton(Button b, Color c)
    {
        if (b == null) return;
        Image img = b.GetComponent<Image>();
        if (img != null) img.color = c;
        ColorBlock cb = b.colors;
        cb.normalColor = c;
        cb.highlightedColor = Color.Lerp(c, Color.white, 0.25f);
        cb.pressedColor = Color.Lerp(c, Color.black, 0.3f);
        cb.disabledColor = new Color(0.25f, 0.25f, 0.28f, 0.7f);
        b.colors = cb;
    }

    (Image fill, Text label) Bar(GameObject parent, float x, float y, float w, float h, Color fillColor, int fontSize)
    {
        GameObject bg = GO("Barra", parent.transform);
        bg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
        RectTL(bg, x, y, w, h);
        GameObject f = GO("Preenchimento", bg.transform);
        Image fi = f.AddComponent<Image>();
        fi.color = fillColor; fi.type = Image.Type.Filled;
        fi.fillMethod = Image.FillMethod.Horizontal; fi.fillOrigin = 0; fi.fillAmount = 1f;
        RectTransform frt = f.GetComponent<RectTransform>();
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
        frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(-2f, -2f);
        Text t = AddText(bg, "Texto", "", fontSize, Color.white, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        RectTransform trt = t.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        return (fi, t);
    }

    // Raiz de painel modal: tela cheia escurecida + caixa central. Começa escondido.
    GameObject CreatePanelRoot(string name, Vector2 size)
    {
        GameObject root = GO(name, transform);
        RectTransform rrt = root.AddComponent<RectTransform>();
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
        rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
        Image dim = root.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.72f);
        GameObject box = GO("Caixa", root.transform);
        Image bi = box.AddComponent<Image>();
        bi.color = new Color(0.06f, 0.06f, 0.1f, 0.92f);
        Outline outline = box.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.65f, 0.2f, 1f);
        outline.effectDistance = new Vector2(2f, 2f);
        RectTransform brt = box.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f); brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = size; brt.anchoredPosition = Vector2.zero;
        root.SetActive(false);
        return root;
    }

    static GameObject PanelBox(GameObject root) { return root.transform.GetChild(0).gameObject; }

    void AddPanelHeader(GameObject box, string title, Action onClose)
    {
        GameObject strip = GO("FaixaTitulo", box.transform);
        strip.AddComponent<Image>().color = new Color(0.13f, 0.1f, 0.2f, 0.92f);
        RectTransform srt = strip.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = Vector2.zero; srt.sizeDelta = new Vector2(0f, 52f);
        Text t = AddText(box, "Titulo", title, 24, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleLeft);
        RectTransform trt = t.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.anchoredPosition = new Vector2(16f, -24f); trt.sizeDelta = new Vector2(-76f, 36f);
        t.fontStyle = FontStyle.Bold;
        Button x = AddButton(box, "FecharX", "✕", 18, onClose);
        RectTransform xrt = x.GetComponent<RectTransform>();
        xrt.anchorMin = new Vector2(1f, 1f); xrt.anchorMax = new Vector2(1f, 1f);
        xrt.anchoredPosition = new Vector2(-30f, -24f); xrt.sizeDelta = new Vector2(44f, 36f);
    }

    Button AddPanelBottomButton(GameObject box, string label, Action onClick)
    {
        Button b = AddButton(box, "FecharBaixo", label, 16, onClick);
        RectTransform brt = b.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0f); brt.anchorMax = new Vector2(0.5f, 0f);
        brt.anchoredPosition = new Vector2(0f, 28f); brt.sizeDelta = new Vector2(160f, 38f);
        return b;
    }

    // Área rolável dentro da caixa do painel. top/bottom = distância do topo/fundo da caixa.
    Transform CreateScrollArea(GameObject box, float top, float bottom)
    {
        GameObject scroll = GO("Scroll", box.transform);
        RectTransform srt = scroll.AddComponent<RectTransform>();
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(10f, bottom); srt.offsetMax = new Vector2(-10f, -top);
        ScrollRect sr = scroll.AddComponent<ScrollRect>();
        GameObject vp = GO("Viewport", scroll.transform);
        RectTransform vrt = vp.AddComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
        vp.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        vp.AddComponent<Mask>().showMaskGraphic = true;
        GameObject content = GO("Conteudo", vp.transform);
        RectTransform crt = content.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
        VerticalLayoutGroup lg = content.AddComponent<VerticalLayoutGroup>();
        lg.spacing = 6f; lg.padding = new RectOffset(6, 6, 6, 6);
        lg.childControlWidth = true; lg.childControlHeight = false;
        lg.childForceExpandWidth = true; lg.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        sr.viewport = vrt; sr.content = crt;
        sr.vertical = true; sr.horizontal = false; sr.scrollSensitivity = 18f;
        return content.transform;
    }

    GameObject AddRow(Transform content, float height)
    {
        GameObject row = GO("Linha", content);
        HorizontalLayoutGroup lg = row.AddComponent<HorizontalLayoutGroup>();
        lg.spacing = 8f; lg.childControlWidth = true; lg.childControlHeight = true;
        lg.childForceExpandWidth = false; lg.childForceExpandHeight = true;
        LayoutElement le = row.AddComponent<LayoutElement>();
        le.preferredHeight = height; le.minHeight = height;
        row.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.05f);
        return row;
    }

    Text AddRowText(GameObject row, string text, int size, float width, Color color)
    {
        Text t = AddText(row, "Texto", text, size, color);
        LayoutElement le = t.gameObject.AddComponent<LayoutElement>();
        if (width > 0f) { le.preferredWidth = width; le.minWidth = width; }
        else le.flexibleWidth = 1f;
        return t;
    }

    Button AddRowButton(GameObject row, string label, int fontSize, float width, Action onClick)
    {
        Button b = AddButton(row, "Botao", label, fontSize, onClick);
        LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = width; le.minWidth = width; le.preferredHeight = 30f;
        return b;
    }

    // ---------- construção da UI ----------
    void BuildUI()
    {
        // O MapBuilder anexa este componente ao Canvas "HUD"; se alguém o
        // colocar noutro objeto, vira Canvas aqui mesmo.
        Canvas cv = GetComponent<Canvas>();
        if (cv == null) cv = gameObject.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 10;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

        EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject es = new GameObject("EventSystem");
            eventSystem = es.AddComponent<EventSystem>();
        }
        // Com o Input System novo, o modulo antigo nao recebe clique:
        // garante o InputSystemUIInputModule mesmo se a cena ja tinha
        // um EventSystem com StandaloneInputModule.
        Type inputSystemUI = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (inputSystemUI != null)
        {
            StandaloneInputModule oldModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (oldModule != null) Destroy(oldModule);
            if (eventSystem.GetComponent(inputSystemUI) == null) eventSystem.gameObject.AddComponent(inputSystemUI);
        }
        else if (eventSystem.GetComponent<StandaloneInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }

        BuildTopLeft();
        BuildPowerSlots();
        BuildMinimap();
        BuildSideLabels();
        BuildToasts();
        BuildPrompt();
        BuildShopPanel();
        BuildBuildPanel();
        BuildInventoryPanel();
        BuildCharsPanel();
        BuildDifficultyPanel();
        BuildPausePanel();
        BuildGameOverPanel();
    }

    void BuildTopLeft()
    {
        GameObject tl = GO("TopLeft", transform);
        RectTL(tl, 16f, 16f, 380f, 158f);
        tl.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
        Outline tlOutline = tl.AddComponent<Outline>();
        tlOutline.effectColor = new Color(0.85f, 0.65f, 0.2f, 1f);
        tlOutline.effectDistance = new Vector2(2f, 2f);

        _nameText = AddText(tl, "Nome", "—", 20, Color.white);
        RectTL(_nameText.gameObject, 14f, 8f, 352f, 28f);
        _nameText.fontStyle = FontStyle.Bold;

        var hp = Bar(tl, 14f, 42f, 352f, 26f, new Color(0.2f, 0.8f, 0.3f), 15);
        _hpFill = hp.fill; _hpText = hp.label;
        var mp = Bar(tl, 14f, 72f, 352f, 24f, new Color(0.2f, 0.5f, 1f), 15);
        _mpFill = mp.fill; _mpText = mp.label;
        var xp = Bar(tl, 14f, 100f, 352f, 14f, new Color(0.65f, 0.35f, 1f), 11);
        _xpFill = xp.fill; _xpText = xp.label;

        _goldText = AddText(tl, "Ouro", "🪙 Ouro: 0", 17, new Color(1f, 0.85f, 0.3f));
        RectTL(_goldText.gameObject, 14f, 120f, 180f, 26f);
        _goldText.fontStyle = FontStyle.Bold;
        _killsText = AddText(tl, "Kills", "☠ Derrotados: 0", 15, new Color(0.9f, 0.9f, 0.9f), TextAnchor.MiddleRight);
        RectTL(_killsText.gameObject, 196f, 120f, 170f, 26f);

        // Chips do grupo: clique troca de herói; caído = reviver na Vila (150 ouro).
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            Button b = AddButton(gameObject, "PartyChip" + (i + 1), "", 14, () =>
            {
                var gm = GameManager.Instance;
                if (gm == null || gm.Party == null || idx >= gm.Party.Count) return;
                PlayerStats p = gm.Party[idx];
                if (p != null && p.Dead && !p.Locked) gm.ReviveAtTavern(idx);
                else gm.SwitchTo(idx);
                RefreshHud();
            });
            RectTL(b.gameObject, 16f, 182f + i * 50f, 380f, 44f);
            TintButton(b, new Color(0.07f, 0.07f, 0.12f, 0.92f));
            _partyBtns[i] = b;
            _partyBg[i] = b.GetComponent<Image>();
            _partyOutline[i] = b.gameObject.AddComponent<Outline>();
            _partyOutline[i].effectColor = new Color(0f, 0f, 0f, 0f);
            _partyOutline[i].effectDistance = new Vector2(2f, 2f);

            _partyName[i] = AddText(b.gameObject, "Nome", (i + 1) + " · —", 16, Color.white);
            RectTL(_partyName[i].gameObject, 12f, 3f, 220f, 22f);
            _partyName[i].fontStyle = FontStyle.Bold;
            _partyStatus[i] = AddText(b.gameObject, "Status", "", 13, new Color(0.85f, 0.85f, 0.85f), TextAnchor.MiddleRight);
            RectTL(_partyStatus[i].gameObject, 238f, 3f, 130f, 22f);

            GameObject barBg = GO("HpBg", b.transform);
            barBg.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
            RectTL(barBg, 12f, 29f, 356f, 9f);
            GameObject fill = GO("HpFill", barBg.transform);
            Image fi = fill.AddComponent<Image>();
            fi.color = new Color(0.2f, 0.8f, 0.3f);
            fi.type = Image.Type.Filled; fi.fillMethod = Image.FillMethod.Horizontal;
            fi.fillOrigin = 0; fi.fillAmount = 1f;
            RectTransform frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(1f, 1f); frt.offsetMax = new Vector2(-1f, -1f);
            _partyHpFill[i] = fi;
        }
    }

    void RefreshParty()
    {
        var gm = GameManager.Instance;
        for (int i = 0; i < 6; i++)
        {
            if (_partyBtns[i] == null) continue;
            PlayerStats p = gm != null && gm.Party != null && i < gm.Party.Count ? gm.Party[i] : null;
            _partyBtns[i].gameObject.SetActive(p != null);
            if (p == null) continue;
            bool active = gm != null && i == gm.ActiveIndex;
            _partyName[i].text = (i + 1) + " · " + NameOf(p) + (p.Data != null ? " · " + p.Data.@class : "");
            _partyName[i].color = p.Dead || p.Locked ? new Color(0.55f, 0.55f, 0.55f) : ParseColor(p.Data);
            _partyStatus[i].text = p.Locked ? "🔒 Nv. " + (p.Data != null ? p.Data.unlockLevel : 0)
                : p.Dead ? "💀 Reviver (150)" : active ? "▶ ATIVO" : "Trocar";
            _partyStatus[i].color = active ? new Color(1f, 0.85f, 0.3f)
                : p.Dead ? new Color(1f, 0.6f, 0.6f) : new Color(0.85f, 0.85f, 0.85f);
            float frac = p.MaxHp > 0 ? Mathf.Clamp01((float)p.Hp / p.MaxHp) : 0f;
            _partyHpFill[i].fillAmount = frac;
            _partyHpFill[i].color = p.Dead ? Color.gray : frac < 0.3f ? new Color(0.9f, 0.25f, 0.2f) : new Color(0.2f, 0.8f, 0.3f);
            TintButton(_partyBtns[i], active ? new Color(0.2f, 0.16f, 0.07f, 0.92f)
                : p.Dead || p.Locked ? new Color(0.08f, 0.08f, 0.09f, 0.92f)
                : new Color(0.07f, 0.07f, 0.12f, 0.92f));
            _partyOutline[i].effectColor = active ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0f, 0f, 0f, 0f);
        }
    }

    void BuildPowerSlots()
    {
        GameObject ps = GO("PowerSlots", transform);
        RectTransform psRt = ps.GetComponent<RectTransform>();
        if (psRt == null) psRt = ps.AddComponent<RectTransform>();
        psRt.anchorMin = new Vector2(0.5f, 0f); psRt.anchorMax = new Vector2(0.5f, 0f);
        psRt.pivot = new Vector2(0.5f, 0f);
        psRt.anchoredPosition = new Vector2(0f, 12f); psRt.sizeDelta = new Vector2(552f, 104f);
        HorizontalLayoutGroup lg = ps.AddComponent<HorizontalLayoutGroup>();
        lg.spacing = 8f; lg.childControlWidth = true; lg.childControlHeight = true; lg.childAlignment = TextAnchor.MiddleCenter;
        lg.childForceExpandWidth = false; lg.childForceExpandHeight = false;
        string[] keys = { "Q", "E", "R", "F", "G" };
        for (int i = 0; i < 5; i++)
        {
            int slot = i;
            Button b = AddButton(ps, "Slot" + (i + 1), "", 12, () => TryCastSlot(slot));
            LayoutElement le = b.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 104f; le.minWidth = 104f; le.preferredHeight = 104f; le.minHeight = 104f;
            TintButton(b, new Color(0.08f, 0.08f, 0.13f, 0.92f));
            _slotBg[i] = b.GetComponent<Image>();

            // Ícone colorido (tipo/raridade) no topo do slot.
            GameObject icon = GO("Icone", b.transform);
            _slotIcon[i] = icon.AddComponent<Image>();
            _slotIcon[i].color = new Color(0.4f, 0.4f, 0.45f, 1f);
            RectTL(icon, 32f, 6f, 40f, 40f);
            _slotIconText[i] = AddText(icon, "Emoji", "✨", 22, Color.white, TextAnchor.MiddleCenter);
            RectTransform irt = _slotIconText[i].GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
            irt.offsetMin = Vector2.zero; irt.offsetMax = Vector2.zero;

            // Selo da tecla.
            GameObject badge = GO("TeclaBg", b.transform);
            badge.AddComponent<Image>().color = new Color(0.85f, 0.65f, 0.2f, 1f);
            RectTL(badge, 4f, 4f, 24f, 24f);
            Text key = AddText(badge, "Tecla", keys[i], 15, new Color(0.1f, 0.08f, 0.02f), TextAnchor.MiddleCenter);
            key.fontStyle = FontStyle.Bold;
            RectTransform krt = key.GetComponent<RectTransform>();
            krt.anchorMin = Vector2.zero; krt.anchorMax = Vector2.one;
            krt.offsetMin = Vector2.zero; krt.offsetMax = Vector2.zero;

            _slotLvl[i] = AddText(b.gameObject, "Nivel", "", 12, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleRight);
            RectTL(_slotLvl[i].gameObject, 70f, 4f, 30f, 20f);
            _slotLvl[i].fontStyle = FontStyle.Bold;

            _slotName[i] = AddText(b.gameObject, "Nome", "—", 13, Color.white, TextAnchor.MiddleCenter);
            RectTL(_slotName[i].gameObject, 2f, 48f, 100f, 32f);
            _slotName[i].fontStyle = FontStyle.Bold;
            _slotCost[i] = AddText(b.gameObject, "Custo", "", 12, new Color(0.6f, 0.8f, 1f), TextAnchor.MiddleCenter);
            RectTL(_slotCost[i].gameObject, 2f, 82f, 100f, 18f);

            GameObject cd = GO("CdOverlay", b.transform);
            Image cdi = cd.AddComponent<Image>();
            cdi.color = new Color(0f, 0f, 0f, 0.55f);
            cdi.type = Image.Type.Filled; cdi.fillMethod = Image.FillMethod.Vertical;
            cdi.fillOrigin = 1; cdi.fillAmount = 0f;
            cdi.raycastTarget = false;
            RectTransform cdrt = cd.GetComponent<RectTransform>();
            cdrt.anchorMin = Vector2.zero; cdrt.anchorMax = Vector2.one;
            cdrt.offsetMin = Vector2.zero; cdrt.offsetMax = Vector2.zero;
            _slotCdFill[i] = cdi;
            _slotCdText[i] = AddText(b.gameObject, "CdTexto", "", 26, Color.white, TextAnchor.MiddleCenter);
            RectTransform cdtrt = _slotCdText[i].GetComponent<RectTransform>();
            cdtrt.anchorMin = Vector2.zero; cdtrt.anchorMax = Vector2.one;
            cdtrt.offsetMin = Vector2.zero; cdtrt.offsetMax = Vector2.zero;
            _slotCdText[i].fontStyle = FontStyle.Bold;
            _slotCdText[i].raycastTarget = false;
            _slotLock[i] = AddText(b.gameObject, "Cadeado", "", 30, Color.white, TextAnchor.MiddleCenter);
            RectTransform lrt2 = _slotLock[i].GetComponent<RectTransform>();
            lrt2.anchorMin = Vector2.zero; lrt2.anchorMax = Vector2.one;
            lrt2.offsetMin = Vector2.zero; lrt2.offsetMax = Vector2.zero;
            _slotLock[i].raycastTarget = false;
        }
    }

    void BuildMinimap()
    {
        GameObject mm = GO("Minimap", transform);
        RT(mm, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-102f, -102f), new Vector2(172f, 172f));
        mm.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.06f, 0.94f);
        Outline mmOutline = mm.AddComponent<Outline>();
        mmOutline.effectColor = new Color(0.85f, 0.65f, 0.2f, 1f);
        mmOutline.effectDistance = new Vector2(2f, 2f);
        Text north = AddText(mm, "Norte", "N ↑", 14, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
        RT(north.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(50f, 20f));
        north.fontStyle = FontStyle.Bold;
        GameObject raw = GO("Mapa", mm.transform);
        _mmImage = raw.AddComponent<RawImage>();
        RectTransform rrt = raw.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0.5f); rrt.anchorMax = new Vector2(0.5f, 0.5f);
        rrt.anchoredPosition = Vector2.zero; rrt.sizeDelta = new Vector2(164f, 164f);
        _mmTex = new Texture2D(164, 164, TextureFormat.RGBA32, false);
        _mmTex.filterMode = FilterMode.Point;
        _mmPixels = new Color32[164 * 164];
        _mmImage.texture = _mmTex;
        DrawMinimap();
    }

    void BuildSideLabels()
    {
        // Objetivo: uma linha, topo-centro.
        GameObject obj = GO("Objetivo", transform);
        RectTransform ort0 = obj.AddComponent<RectTransform>();
        ort0.anchorMin = new Vector2(0.5f, 1f); ort0.anchorMax = new Vector2(0.5f, 1f);
        ort0.pivot = new Vector2(0.5f, 1f);
        ort0.anchoredPosition = new Vector2(0f, -14f); ort0.sizeDelta = new Vector2(680f, 36f);
        obj.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
        Outline objOutline = obj.AddComponent<Outline>();
        objOutline.effectColor = new Color(0.85f, 0.65f, 0.2f, 0.9f);
        objOutline.effectDistance = new Vector2(1.5f, 1.5f);
        _objectiveText = AddText(obj, "ObjetivoTexto", "🎯 Objetivo", 16, Color.white, TextAnchor.MiddleCenter);
        RectTransform ort = _objectiveText.GetComponent<RectTransform>();
        ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one;
        ort.offsetMin = new Vector2(8f, 0f); ort.offsetMax = new Vector2(-8f, 0f);
        _objectiveText.fontStyle = FontStyle.Bold;

        // Painel sob o minimapa: nome do mapa + botões + dificuldade.
        GameObject panel = GO("TopRight", transform);
        RectTransform prt = panel.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(1f, 1f); prt.anchorMax = new Vector2(1f, 1f);
        prt.pivot = new Vector2(1f, 1f);
        prt.anchoredPosition = new Vector2(-16f, -196f); prt.sizeDelta = new Vector2(304f, 216f);
        panel.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
        Outline pOutline = panel.AddComponent<Outline>();
        pOutline.effectColor = new Color(0.85f, 0.65f, 0.2f, 0.9f);
        pOutline.effectDistance = new Vector2(1.5f, 1.5f);

        _zoneText = AddText(panel, "MapaNome", "🏠 Vila (segura)", 17, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
        RectTL(_zoneText.gameObject, 8f, 6f, 288f, 26f);
        _zoneText.fontStyle = FontStyle.Bold;

        string[] labels = { "🗺 Mapa M", "🎒 Inv I", "🏪 Loja L", "🌀 Teleporte T", "🛠 Build B", "⚙ Admin F9" };
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            Button b = AddButton(panel, "HudBtn" + i, labels[i], 12, () => OnHudButton(idx));
            RectTL(b.gameObject, 8f + (i % 3) * 98f, 38f + (i / 3) * 44f, 92f, 38f);
            TintButton(b, new Color(0.16f, 0.13f, 0.26f, 0.95f));
            if (i == 2) _shopBtn = b.gameObject;
        }

        Button diff = AddButton(panel, "DiffBtn", "🏆 Dificuldade: Fácil", 14, () => ShowDifficultyPanel());
        RectTL(diff.gameObject, 8f, 126f, 288f, 38f);
        TintButton(diff, new Color(0.16f, 0.13f, 0.26f, 0.95f));
        _diffBtnText = diff.GetComponentInChildren<Text>();

        Button chars = AddButton(panel, "CharsBtn", "👥 Personagens C", 14, () =>
        { if (_panelChars.activeSelf) CloseChars(); else OpenChars(); });
        RectTL(chars.gameObject, 8f, 170f, 288f, 38f);
        TintButton(chars, new Color(0.16f, 0.13f, 0.26f, 0.95f));
    }

    void OnHudButton(int idx)
    {
        switch (idx)
        {
            case 0: // Mapa
            case 3: // Teleporte (mesmo painel)
                if (MapPanel.Instance != null) MapPanel.Instance.Open();
                else Toast("Mapa indisponível agora.");
                break;
            case 1:
                if (_panelInventory.activeSelf) CloseInventory(); else OpenInventory();
                break;
            case 2:
                OpenShop(); // longe da taverna, o OpenShop avisa com toast
                break;
            case 4:
                if (_panelBuild.activeSelf) CloseBuild(); else OpenBuild();
                break;
            case 5:
                Toast("⚙ Admin: aperte F9");
                break;
        }
    }

    void BuildToasts()
    {
        GameObject ta = GO("ToastArea", transform);
        RectTransform trt = ta.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 1f); trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -58f); trt.sizeDelta = new Vector2(600f, 200f);
        VerticalLayoutGroup lg = ta.AddComponent<VerticalLayoutGroup>();
        lg.spacing = 6f; lg.childControlWidth = true; lg.childControlHeight = true;
        lg.childForceExpandWidth = true; lg.childForceExpandHeight = false;
        _toastArea = ta.transform;
    }

    // Pílula sólida do prompt, centro-inferior acima dos poderes.
    void BuildPrompt()
    {
        _promptGo = GO("Prompt", transform);
        RectTransform rt = _promptGo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 128f); rt.sizeDelta = new Vector2(620f, 42f);
        Image bg = _promptGo.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.05f, 0.09f, 0.92f);
        bg.raycastTarget = false;
        Outline o = _promptGo.AddComponent<Outline>();
        o.effectColor = new Color(1f, 0.85f, 0.3f, 1f);
        o.effectDistance = new Vector2(2f, 2f);
        _promptText = AddText(_promptGo, "PromptTexto", "", 17, Color.white, TextAnchor.MiddleCenter);
        _promptText.fontStyle = FontStyle.Bold;
        _promptText.raycastTarget = false;
        RectTransform trt = _promptText.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(10f, 0f); trt.offsetMax = new Vector2(-10f, 0f);
        _promptGo.SetActive(false);
    }

    // ---------- painéis ----------
    void BuildShopPanel()
    {
        _panelShop = CreatePanelRoot("PanelShop", new Vector2(780f, 640f));
        GameObject box = PanelBox(_panelShop);
        AddPanelHeader(box, "🏪 Loja da Taverna", () => CloseShop());
        _shopGoldText = AddText(box, "OuroLoja", "", 16, new Color(1f, 0.85f, 0.3f));
        RectTransform grt = _shopGoldText.GetComponent<RectTransform>();
        grt.anchorMin = new Vector2(0f, 1f); grt.anchorMax = new Vector2(1f, 1f);
        grt.pivot = new Vector2(0f, 1f);
        grt.anchoredPosition = new Vector2(16f, -58f); grt.sizeDelta = new Vector2(-32f, 24f);
        _shopGoldText.fontStyle = FontStyle.Bold;
        _shopContent = CreateScrollArea(box, 88f, 66f);
        AddPanelBottomButton(box, "Fechar (L)", () => CloseShop());
    }

    void BuildBuildPanel()
    {
        _panelBuild = CreatePanelRoot("PanelBuild", new Vector2(780f, 640f));
        GameObject box = PanelBox(_panelBuild);
        AddPanelHeader(box, "🛠 Montar Build", () => CloseBuild());

        Text info = AddText(box, "Info",
            "Clique num slot para remover a habilidade. Clique em Equipar para colocar uma habilidade do pool no primeiro slot vazio.",
            13, new Color(0.85f, 0.85f, 0.85f));
        RectTransform irt = info.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 1f); irt.anchorMax = new Vector2(1f, 1f);
        irt.pivot = new Vector2(0f, 1f);
        irt.anchoredPosition = new Vector2(16f, -58f); irt.sizeDelta = new Vector2(-32f, 36f);

        GameObject charRow = GO("Chars", box.transform);
        RectTransform crow = charRow.AddComponent<RectTransform>();
        crow.anchorMin = new Vector2(0f, 1f); crow.anchorMax = new Vector2(1f, 1f);
        crow.anchoredPosition = new Vector2(0f, -112f); crow.sizeDelta = new Vector2(-20f, 36f);
        HorizontalLayoutGroup clg = charRow.AddComponent<HorizontalLayoutGroup>();
        clg.spacing = 6f; clg.childControlWidth = true; clg.childControlHeight = true;
        clg.childForceExpandWidth = true; clg.childForceExpandHeight = true;
        _buildCharRow = charRow.transform;

        GameObject slotsRow = GO("Slots", box.transform);
        RectTransform srow = slotsRow.AddComponent<RectTransform>();
        srow.anchorMin = new Vector2(0f, 1f); srow.anchorMax = new Vector2(1f, 1f);
        srow.anchoredPosition = new Vector2(0f, -188f); srow.sizeDelta = new Vector2(-20f, 64f);
        HorizontalLayoutGroup slg = slotsRow.AddComponent<HorizontalLayoutGroup>();
        slg.spacing = 8f; slg.childControlWidth = true; slg.childControlHeight = true;
        slg.childForceExpandWidth = true; slg.childForceExpandHeight = true;
        _buildSlotsContent = slotsRow.transform;

        _buildPoolContent = CreateScrollArea(box, 232f, 104f);

        GameObject bottom = GO("Botoes", box.transform);
        RectTransform brow = bottom.AddComponent<RectTransform>();
        brow.anchorMin = new Vector2(0f, 0f); brow.anchorMax = new Vector2(1f, 0f);
        brow.anchoredPosition = new Vector2(0f, 72f); brow.sizeDelta = new Vector2(-20f, 36f);
        HorizontalLayoutGroup blg = bottom.AddComponent<HorizontalLayoutGroup>();
        blg.spacing = 8f; blg.childControlWidth = true; blg.childControlHeight = true;
        blg.childForceExpandWidth = true; blg.childForceExpandHeight = true;
        Button rnd = AddButton(bottom, "Aleatoria", "🎲 Aleatória", 15, () =>
        {
            var gm = GameManager.Instance;
            var s = SelectedBuildStats();
            try { gm?.Build?.RandomEquip(s); } catch (Exception e) { Debug.LogWarning("RandomEquip falhou: " + e.Message); }
            RefreshBuild(); RefreshPowers();
            Toast("🎲 Build aleatória montada!");
        });
        Button rst = AddButton(bottom, "Padrao", "↺ Padrão", 15, () =>
        {
            var gm = GameManager.Instance;
            var s = SelectedBuildStats();
            try { gm?.Build?.ResetToDefault(s); } catch (Exception e) { Debug.LogWarning("ResetToDefault falhou: " + e.Message); }
            RefreshBuild(); RefreshPowers();
            Toast("↺ Build padrão restaurada.");
        });
        AddPanelBottomButton(box, "✕ Fechar", () => CloseBuild());
    }


    void BuildInventoryPanel()
    {
        _panelInventory = CreatePanelRoot("PanelInventory", new Vector2(1080f, 720f));
        GameObject box = PanelBox(_panelInventory);
        AddPanelHeader(box, "🎒 Inventário", () => CloseInventory());

        _invHeaderText = AddText(box, "InvHeader", "", 16, new Color(1f, 0.85f, 0.3f));
        RectTL(_invHeaderText.gameObject, 16f, 60f, 860f, 26f);
        _invHeaderText.fontStyle = FontStyle.Bold;

        Button sort = AddButton(box, "Organizar", "↕ Organizar", 15, () =>
        {
            InventorySystem inv = GameManager.Instance?.Inventory;
            if (inv != null) { inv.SortItems(); _selectedItem = -1; RefreshInventory(); Toast("Mochila organizada por raridade."); }
        });
        RectTL(sort.gameObject, 924f, 56f, 140f, 38f);
        TintButton(sort, new Color(0.16f, 0.13f, 0.26f, 0.95f));

        Text equipTitle = AddText(box, "EquipTitulo", "Equipado (arraste p/ mochila p/ guardar; 2 cliques tambem)", 16, Color.white);
        RectTL(equipTitle.gameObject, 16f, 96f, 520f, 24f);
        equipTitle.fontStyle = FontStyle.Bold;

        string[] equipLabels = { "Arma", "Capacete", "Peitoral", "Calças", "Botas", "Amuleto", "Anel" };
        for (int i = 0; i < 7; i++)
        {
            int slot = i;
            Button b = AddButton(box, "Equip" + i, "", 13, null);
            InventoryDragSlot ds = b.gameObject.AddComponent<InventoryDragSlot>();
            ds.Owner = this; ds.Kind = 1; ds.Index = slot; // 1 = equipado
            RectTL(b.gameObject, 12f + i * 152f, 124f, 144f, 96f);
            TintButton(b, new Color(0.13f, 0.12f, 0.2f, 0.92f));
            _equipBtns[i] = b;
            _equipOutline[i] = b.gameObject.AddComponent<Outline>();
            _equipOutline[i].effectDistance = new Vector2(2f, 2f);
            Text lab = AddText(b.gameObject, "Rotulo", equipLabels[i], 13, new Color(1f, 0.85f, 0.3f), TextAnchor.MiddleCenter);
            RectTL(lab.gameObject, 4f, 4f, 136f, 20f);
            lab.fontStyle = FontStyle.Bold;
            _equipIcon[i] = AddText(b.gameObject, "Icone", "·", 28, Color.white, TextAnchor.MiddleCenter);
            RectTL(_equipIcon[i].gameObject, 4f, 24f, 136f, 36f);
            _equipName[i] = AddText(b.gameObject, "Nome", "— vazio —", 13, Color.white, TextAnchor.MiddleCenter);
            RectTL(_equipName[i].gameObject, 4f, 60f, 136f, 34f);
        }

        Text bagTitle = AddText(box, "MochilaTitulo", "Mochila — 20 slots (arraste p/ mover/equipar)", 16, Color.white);
        RectTL(bagTitle.gameObject, 16f, 232f, 300f, 24f);
        bagTitle.fontStyle = FontStyle.Bold;

        for (int i = 0; i < 20; i++)
        {
            int slot = i;
            Button b = AddButton(box, "Item" + i, "", 12, null);
            InventoryDragSlot ds = b.gameObject.AddComponent<InventoryDragSlot>();
            ds.Owner = this; ds.Kind = 0; ds.Index = slot; // 0 = mochila
            RectTL(b.gameObject, 12f + (i % 5) * 126f, 260f + (i / 5) * 100f, 118f, 92f);
            TintButton(b, new Color(0.13f, 0.12f, 0.2f, 0.92f));
            _itemBtns[i] = b;
            _itemOutline[i] = b.gameObject.AddComponent<Outline>();
            _itemOutline[i].effectDistance = new Vector2(2f, 2f);
            _itemIcon[i] = AddText(b.gameObject, "Icone", "", 30, Color.white, TextAnchor.MiddleCenter);
            RectTL(_itemIcon[i].gameObject, 4f, 6f, 110f, 38f);
            _itemLabels[i] = AddText(b.gameObject, "Nome", "", 12, Color.white, TextAnchor.MiddleCenter);
            RectTL(_itemLabels[i].gameObject, 4f, 46f, 110f, 44f);
        }

        // Detalhes do item selecionado.
        GameObject detail = GO("Detalhe", box.transform);
        RectTL(detail, 650f, 260f, 418f, 392f);
        detail.AddComponent<Image>().color = new Color(0.09f, 0.09f, 0.14f, 0.92f);
        Outline dOutline = detail.AddComponent<Outline>();
        dOutline.effectColor = new Color(0.85f, 0.65f, 0.2f, 0.9f);
        dOutline.effectDistance = new Vector2(1.5f, 1.5f);
        _detailName = AddText(detail, "DetalheNome", "Selecione um item", 20, Color.white);
        RectTL(_detailName.gameObject, 16f, 12f, 386f, 30f);
        _detailName.fontStyle = FontStyle.Bold;
        _detailInfo = AddText(detail, "DetalheInfo", "", 15, new Color(0.92f, 0.92f, 0.92f));
        RectTL(_detailInfo.gameObject, 16f, 48f, 386f, 196f);
        _detailInfo.verticalOverflow = VerticalWrapMode.Overflow;

        _useBtn = AddButton(detail, "UsarEquipar", "Usar / Equipar", 17, () =>
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || _selectedItem < 0) return;
            string msg = gm.Inventory.UseItem(_selectedItem, gm.ActivePlayer);
            if (!string.IsNullOrEmpty(msg)) Toast(msg);
            RefreshInventory();
            RefreshHud();
        });
        RectTL(_useBtn.gameObject, 16f, 252f, 386f, 50f);
        TintButton(_useBtn, new Color(0.15f, 0.5f, 0.22f, 0.98f));

        _sellBtn = AddButton(detail, "Vender", "💰 Vender", 16, () =>
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Inventory == null || _selectedItem < 0) return;
            string msg = gm.Inventory.SellItem(_selectedItem);
            if (!string.IsNullOrEmpty(msg)) Toast(msg);
            RefreshInventory();
            RefreshHud();
        });
        RectTL(_sellBtn.gameObject, 16f, 312f, 386f, 46f);
        TintButton(_sellBtn, new Color(0.45f, 0.34f, 0.1f, 0.98f));

        _buildSummaryText = AddText(box, "BuildResumo", "", 15, new Color(0.85f, 0.95f, 1f));
        RectTL(_buildSummaryText.gameObject, 16f, 664f, 860f, 44f);
        _buildSummaryText.fontStyle = FontStyle.Bold;
        Button close = AddButton(box, "FecharInv", "Fechar (Tab ou I)", 15, () => CloseInventory());
        RectTL(close.gameObject, 900f, 664f, 168f, 42f);
    }

    void BuildCharsPanel()
    {
        _panelChars = CreatePanelRoot("PanelChars", new Vector2(980f, 520f));
        GameObject box = PanelBox(_panelChars);
        AddPanelHeader(box, "👥 Personagens — escolha quem jogar (C)", () => CloseChars());
        Text info = AddText(box, "Info",
            "Quem nao esta ativo fica parado na base (circulo da fonte), nao segue voce. " +
            "Ao selecionar, voce comeca com ele na base e o anterior volta pra base.",
            15, new Color(0.9f, 0.9f, 0.9f));
        RectTL(info.gameObject, 16f, 60f, 940f, 44f);
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            Button b = AddButton(box, "CharCard" + i, "", 14, () =>
            {
                GameManager gm = GameManager.Instance;
                if (gm == null) return;
                gm.SwitchTo(idx);
                RefreshChars();
                RefreshHud();
            });
            RectTL(b.gameObject, 16f + (i % 3) * 322f, 116f + (i / 3) * 176f, 308f, 160f);
            TintButton(b, new Color(0.13f, 0.12f, 0.2f, 0.95f));
            _charBtns[i] = b;
            GameObject strip = GO("Faixa", b.transform);
            _charStrip[i] = strip.AddComponent<Image>();
            _charStrip[i].raycastTarget = false;
            RectTL(strip, 0f, 0f, 308f, 14f);
            _charInfo[i] = AddText(b.gameObject, "Info", "", 17, Color.white, TextAnchor.MiddleCenter);
            RectTL(_charInfo[i].gameObject, 8f, 22f, 292f, 130f);
            _charInfo[i].fontStyle = FontStyle.Bold;
        }
        Button close = AddButton(box, "FecharChars", "Fechar (C ou Esc)", 15, () => CloseChars());
        RectTL(close.gameObject, 796f, 464f, 168f, 42f);
    }

    void BuildDifficultyPanel()
    {
        _panelDiff = CreatePanelRoot("PanelDifficulty", new Vector2(640f, 380f));
        GameObject box = PanelBox(_panelDiff);
        AddPanelHeader(box, "🏆 Nível 100 — Escolha a Dificuldade", () => { _panelDiff.SetActive(false); LockCursorIfPlaying(); });

        Text info = AddText(box, "Info",
            "Você chegou ao nível 100! Agora você pode trocar de dificuldade — e pode continuar subindo até o nível 999. " +
            "Trocar de dificuldade não reseta nada, exceto a Extrema: ela reseta tudo e você começa do zero, mas com habilidades e dano bem mais fortes — e monstros bem mais fortes também.",
            14, new Color(0.9f, 0.9f, 0.9f));
        RectTransform irt = info.GetComponent<RectTransform>();
        irt.anchorMin = new Vector2(0f, 1f); irt.anchorMax = new Vector2(1f, 1f);
        irt.pivot = new Vector2(0f, 1f);
        irt.anchoredPosition = new Vector2(16f, -120f); irt.sizeDelta = new Vector2(-32f, 110f);

        GameObject row = GO("Botoes", box.transform);
        RectTransform rrt = row.AddComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0f, 1f); rrt.anchorMax = new Vector2(1f, 1f);
        rrt.anchoredPosition = new Vector2(0f, -260f); rrt.sizeDelta = new Vector2(-20f, 44f);
        HorizontalLayoutGroup lg = row.AddComponent<HorizontalLayoutGroup>();
        lg.spacing = 8f; lg.childControlWidth = true; lg.childControlHeight = true;
        lg.childForceExpandWidth = true; lg.childForceExpandHeight = true;

        string[] keys = { "facil", "normal", "dificil", "extrema" };
        string[] labels = { "Fácil", "Normal", "Difícil", "Extrema ⚠ reseta tudo" };
        for (int i = 0; i < 4; i++)
        {
            string key = keys[i];
            Button b = AddButton(row, "Diff_" + key, labels[i], 15, () => OnDifficultyChosen(key));
            if (key == "extrema") _extremeBtn = b;
        }
        AddPanelBottomButton(box, "Fechar", () => { _panelDiff.SetActive(false); LockCursorIfPlaying(); });
    }

    void OnDifficultyChosen(string key)
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (key != "extrema") _pendingExtremeAction = null; // desistiu da Extrema
        if (key == "extrema" && !_extremeArmed)
        {
            _extremeArmed = true;
            SetButtonLabel(_extremeBtn, "Confirmar Extrema?");
            Toast("⚠ A Extrema reseta tudo! Clique de novo para confirmar.");
            return;
        }
        _extremeArmed = false;
        if (key == "extrema" && _pendingExtremeAction != null)
        {
            // Confirmação pedida pelo DifficultySystem: executa
            // a ação guardada (ApplyExtreme) em vez de pedir confirmação de novo.
            System.Action a = _pendingExtremeAction;
            _pendingExtremeAction = null;
            _panelDiff.SetActive(false);
            LockCursorIfPlaying();
            try { a(); } catch (Exception e) { Debug.LogWarning("Confirmação da Extrema falhou: " + e.Message); }
            RefreshHud();
            return;
        }
        try
        {
            // O 2º clique na Extrema JÁ é a confirmação: pula a confirmação do
            // DifficultySystem (senão ele pediria de novo e travaria num loop).
            if (key == "extrema") gm.Difficulty?.SetDifficulty(key, true);
            else gm.Difficulty?.SetDifficulty(key);
        }
        catch (Exception e) { Debug.LogWarning("SetDifficulty falhou: " + e.Message); }
        Toast("🏆 Dificuldade: " + DiffLabel(key));
        _panelDiff.SetActive(false);
        LockCursorIfPlaying();
        RefreshHud();
    }

    void BuildPausePanel()
    {
        _panelPause = CreatePanelRoot("PanelPause", new Vector2(520f, 320f));
        GameObject box = PanelBox(_panelPause);
        AddPanelHeader(box, "⏸ Pausado", () =>
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.SetPaused(false);
            LockCursorIfPlaying();
        });
        Text t = AddText(box, "Texto", "P continua · R reinicia", 16, new Color(0.9f, 0.9f, 0.9f), TextAnchor.MiddleCenter);
        RectTL(t.gameObject, 20f, 76f, 480f, 28f);
        Button cont = AddButton(box, "Continuar", "▶ Continuar", 18, () =>
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.SetPaused(false);
            LockCursorIfPlaying();
        });
        RectTL(cont.gameObject, 110f, 124f, 300f, 52f);
        TintButton(cont, new Color(0.15f, 0.5f, 0.22f, 0.98f));
        Button restart = AddButton(box, "ReiniciarPausa", "↻ Reiniciar partida", 17, () =>
        {
            var gm = GameManager.Instance;
            _panelPause.SetActive(false);
            try { gm?.RestartGame(); } catch (Exception e) { Debug.LogWarning("RestartGame falhou: " + e.Message); }
            RefreshPowers(); RefreshHud();
            LockCursor();
        });
        RectTL(restart.gameObject, 110f, 192f, 300f, 48f);
        _panelPause.SetActive(false);
    }

    void BuildGameOverPanel()
    {
        _panelGameOver = CreatePanelRoot("PanelGameOver", new Vector2(520f, 260f));
        GameObject box = PanelBox(_panelGameOver);
        _gameOverText = AddText(box, "Texto", "💀 Fim de jogo — todos caíram", 22, Color.white, TextAnchor.MiddleCenter);
        RectTransform trt = _gameOverText.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.anchoredPosition = new Vector2(0f, -70f); trt.sizeDelta = new Vector2(-32f, 70f);
        _gameOverText.fontStyle = FontStyle.Bold;
        Button restart = AddButton(box, "Reiniciar", "↻ Reiniciar partida", 18, () =>
        {
            var gm = GameManager.Instance;
            _gameOverShown = false;
            _panelGameOver.SetActive(false);
            try { gm?.RestartGame(); } catch (Exception e) { Debug.LogWarning("RestartGame falhou: " + e.Message); }
            RefreshPowers(); RefreshHud();
            LockCursor();
            Toast("Nova partida: nível 1, na Taverna com o Francisco.");
        });
        RectTransform rrt = restart.GetComponent<RectTransform>();
        rrt.anchorMin = new Vector2(0.5f, 0f); rrt.anchorMax = new Vector2(0.5f, 0f);
        rrt.anchoredPosition = new Vector2(0f, 80f); rrt.sizeDelta = new Vector2(240f, 46f);
        Text hint = AddText(box, "Dica", "R reinicia", 14, new Color(0.8f, 0.8f, 0.8f), TextAnchor.MiddleCenter);
        RectTransform hrt = hint.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0f, 0f); hrt.anchorMax = new Vector2(1f, 0f);
        hrt.anchoredPosition = new Vector2(0f, 36f); hrt.sizeDelta = new Vector2(0f, 22f);
    }

    // ---------- atualização do HUD ----------
    void RefreshHud()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        var active = gm.ActivePlayer;
        int level = gm.Levels != null ? gm.Levels.Level : 1;

        if (active != null)
        {
            _nameText.text = NameOf(active) +
                (active.Data != null && !string.IsNullOrEmpty(active.Data.@class) ? " · " + active.Data.@class : "") +
                " · Nv. " + level;
            _nameText.color = ParseColor(active.Data);
            SetBar(_hpFill, _hpText, active.Hp, active.MaxHp);
            if (_hpText != null) _hpText.text = "❤ " + _hpText.text;
            SetBar(_mpFill, _mpText, active.Mp, active.MaxMp);
            if (_mpText != null) _mpText.text = "💧 " + _mpText.text;
        }
        else
        {
            SetBar(_hpFill, _hpText, 0, 1);
            SetBar(_mpFill, _mpText, 0, 1);
        }

        var lv = gm.Levels;
        if (lv != null)
        {
            int need = 1;
            try { need = LevelSystem.XpNeed(lv.Level); } catch (Exception e) { Debug.LogWarning("XpNeed falhou: " + e.Message); }
            if (need <= 0) need = 1;
            _xpFill.fillAmount = Mathf.Clamp01((float)lv.Xp / need);
            _xpText.text = "XP " + lv.Xp + " / " + need;
        }
        _goldText.text = "🪙 Ouro: " + gm.Gold;
        _killsText.text = "☠ Derrotados: " + gm.Kills;

        Vector3 pos = active != null ? active.transform.position : Vector3.zero;
        bool inSafe = false;
        try { inSafe = gm.IsInSafeZone(pos); } catch { }
        string mapId = Islands.MapIdAt(pos);
        if (mapId != "vila") _zoneText.text = "🗺 " + Islands.MapName(mapId);
        else if (inSafe) _zoneText.text = "🏠 Vila (segura)";
        else if (pos.z < -50f && Math.Abs(pos.x) < 16f) _zoneText.text = "🏰 Castelo";
        else _zoneText.text = "🌳 Campos da Vila";
        if (_objectiveText != null)
            _objectiveText.text = WaveSystem.Instance != null
                ? WaveSystem.Instance.ObjectiveText(mapId)
                : "🎯 Objetivo";
        if (_diffBtnText != null && gm.Difficulty != null)
            _diffBtnText.text = "🏆 Dificuldade: " + DiffLabel(gm.Difficulty.CurrentMode);

        // Loja: botão sempre clicável (longe da taverna avisa), apagado quando longe.
        bool nearTavern = false;
        try { nearTavern = gm.IsNearTavern(pos); } catch { }
        if (_shopBtn != null)
        {
            Button sb = _shopBtn.GetComponent<Button>();
            if (sb != null) TintButton(sb, nearTavern
                ? new Color(0.2f, 0.45f, 0.2f, 0.98f)
                : new Color(0.13f, 0.12f, 0.2f, 0.95f));
        }

        if (_panelPause != null) _panelPause.SetActive(gm.IsPaused && !gm.IsGameOver);

        RefreshParty();
        RefreshPowers();
    }

    static void SetBar(Image fill, Text label, int cur, int max)
    {
        if (max <= 0) max = 1;
        if (fill != null) fill.fillAmount = Mathf.Clamp01((float)cur / max);
        if (label != null) label.text = cur + " / " + max;
    }

    public void RefreshPowers()
    {
        var gm = GameManager.Instance;
        PlayerStats active = gm?.ActivePlayer;
        for (int i = 0; i < 5; i++)
        {
            PowerData p = GetLoadoutPower(active, i);
            int lvl = 0;
            bool locked = true;
            if (active != null && active.SkillLevels != null && i < active.SkillLevels.Length)
            {
                lvl = active.SkillLevels[i];
                locked = lvl == 0;
            }
            bool noMana = p != null && !locked && active != null && active.Mp < p.cost;
            if (_slotIcon[i] != null)
                _slotIcon[i].color = p == null || locked ? new Color(0.35f, 0.35f, 0.4f, 1f)
                    : p.rarity > 0 ? Rarity.ColorOf(p.rarity)
                    : p.dtype == "magico" ? new Color(0.55f, 0.35f, 1f, 1f)
                    : new Color(1f, 0.55f, 0.2f, 1f);
            if (_slotIconText[i] != null)
                _slotIconText[i].text = p == null ? "—" : p.dtype == "magico" ? "✨" : "⚔️";
            if (_slotLock[i] != null) _slotLock[i].text = p != null && locked ? "🔒" : "";
            if (_slotBg[i] != null)
                _slotBg[i].color = noMana ? new Color(0.16f, 0.08f, 0.1f, 0.92f) : new Color(0.08f, 0.08f, 0.13f, 0.92f);
            if (_slotName[i] != null)
            {
                _slotName[i].text = p != null ? p.name : "— vazio —";
                _slotName[i].color = locked && p != null ? new Color(0.6f, 0.6f, 0.6f)
                    : noMana ? new Color(1f, 0.55f, 0.55f)
                    : p != null && p.rarity > 0 ? Rarity.ColorOf(p.rarity) : Color.white;
            }
            if (_slotCost[i] != null)
            {
                _slotCost[i].text = p != null ? (locked ? "🔒 Loja (L)" : "💧 " + p.cost + " mana") : "Monte na Build (B)";
                _slotCost[i].color = noMana ? new Color(1f, 0.45f, 0.45f) : new Color(0.6f, 0.8f, 1f);
            }
            if (_slotLvl[i] != null)
                _slotLvl[i].text = p == null || locked ? "" : "Nv." + lvl;
            if (_slotCdFill[i] != null)
                _slotCdFill[i].fillAmount = _slotCdMax[i] > 0f ? Mathf.Clamp01(_slotCd[i] / _slotCdMax[i]) : 0f;
            if (_slotCdText[i] != null)
                _slotCdText[i].text = _slotCd[i] > 0f ? Mathf.CeilToInt(_slotCd[i]).ToString() : "";
        }
    }

    // ---------- loja ----------
    // Shop.Items é List<ShopItemData> pública (ShopSystem.cs) — acesso direto,
    // sem reflection. Se estiver vazia, usa a lista fixa da v15 com os mesmos
    // índices (o BuyItem(int) usa o índice da lista).
    List<ShopRow> GetShopItems()
    {
        var list = new List<ShopRow>();
        var gm = GameManager.Instance;
        var items = gm?.Shop?.Items;
        if (items != null)
        {
            foreach (ShopItemData it in items)
            {
                if (it == null || string.IsNullOrEmpty(it.name) || it.cost < 0) continue;
                list.Add(new ShopRow { name = it.name, cost = it.cost });
            }
        }
        if (list.Count == 0)
            foreach (var f in FallbackItems)
                list.Add(new ShopRow { name = f.name + " (" + f.desc + ")", cost = f.cost });
        return list;
    }

    public void RefreshShop()
    {
        if (_shopContent == null) return;
        ClearChildren(_shopContent);
        var gm = GameManager.Instance;
        if (gm == null) return;
        var active = gm.ActivePlayer;
        _shopGoldText.text = "🪙 Ouro: " + gm.Gold + "  ·  Nível " + (gm.Levels != null ? gm.Levels.Level : 1);

        GameObject dh = AddRow(_shopContent, 26f);
        AddRowText(dh, "🛒 Itens · Dificuldade atual: " + (gm.Difficulty != null ? DiffLabel(gm.Difficulty.CurrentMode) : "Fácil") + " — troque ao chegar no nível 100", 13, 0f, new Color(0.9f, 0.9f, 0.9f));

        // Comprar TODAS as habilidades do personagem ativo.
        if (active != null)
        {
            int total = 0, locked = 0;
            for (int i = 0; i < 5; i++)
            {
                PowerData p = GetLoadoutPower(active, i);
                if (p == null) continue;
                if (active.SkillLevels != null && i < active.SkillLevels.Length && active.SkillLevels[i] == 0)
                {
                    int? c = active.SkillCost(i);
                    if (c.HasValue && c.Value > 0) { total += c.Value; locked++; }
                }
            }
            GameObject all = AddRow(_shopContent, 34f);
            AddRowText(all, "🛒 Comprar TODAS as habilidades de " + NameOf(active) + (locked > 0 ? " (" + locked + " travada(s))" : ""), 14, 0f, Color.white);
            Button ab = AddRowButton(all, locked == 0 ? "Nada travado" : "Comprar todas — " + total + " ouro", 14, 220f, () =>
            {
                var g2 = GameManager.Instance;
                var a2 = g2?.ActivePlayer;
                if (g2 == null || a2 == null) return;
                if (g2.Gold < total) { Toast("Ouro insuficiente — precisa de " + total); return; }
                bool ok = false;
                try { ok = g2.Shop != null && g2.Shop.BuyAllSkills(a2); } catch (Exception e) { Debug.LogWarning("BuyAllSkills falhou: " + e.Message); }
                Toast(ok ? "Todas as habilidades de " + NameOf(a2) + " compradas!" : "Não foi possível comprar.");
                RefreshShop(); RefreshPowers();
            });
            ab.interactable = locked > 0 && gm.Gold >= total;
        }

        // Itens.
        List<ShopRow> items = GetShopItems();
        for (int i = 0; i < items.Count; i++)
        {
            int idx = i;
            GameObject row = AddRow(_shopContent, 34f);
            AddRowText(row, items[i].name, 14, 0f, Color.white);
            Button b = AddRowButton(row, "Comprar — " + items[i].cost + " ouro", 14, 200f, () =>
            {
                var g2 = GameManager.Instance;
                if (g2 == null) return;
                if (g2.Gold < items[idx].cost) { Toast("Ouro insuficiente"); return; }
                bool ok = false;
                try { ok = g2.Shop != null && g2.Shop.BuyItem(idx); } catch (Exception e) { Debug.LogWarning("BuyItem falhou: " + e.Message); }
                Toast(ok ? "Comprado: " + items[idx].name : "Não foi possível comprar.");
                RefreshShop(); RefreshHud();
            });
            b.interactable = gm.Gold >= items[i].cost;
        }

        // ⚡ Poderes à venda com gold (raridade/preço; equipa na Build B).
        GameObject ph = AddRow(_shopContent, 30f);
        Text pht = AddRowText(ph, "⚡ Poderes à venda — compre e equipe na 🛠 Build (B), em qualquer slot Q/E/R/F/G", 16, 0f, new Color(1f, 0.85f, 0.3f));
        pht.fontStyle = FontStyle.Bold;
        foreach (PowerShop.ShopPower sp in PowerShop.Catalog)
        {
            PowerShop.ShopPower item = sp;
            bool owned = PowerShop.IsOwned(item.id);
            GameObject row = AddRow(_shopContent, 38f);
            AddRowText(row, (item.power.dtype == "magico" ? "✨ " : "⚔️ ") + item.power.name +
                " [" + Rarity.Name(item.power.rarity) + "]", 14, 250f, Rarity.ColorOf(item.power.rarity));
            AddRowText(row, item.desc + " · " + item.power.cost + " mana", 13, 0f, new Color(0.9f, 0.9f, 0.9f));
            Button b = AddRowButton(row, owned ? "✅ Seu — equipe na Build" : "Comprar — " + item.price + " ouro", 14, 210f, () =>
            {
                PowerShop.Buy(item.id);
                RefreshShop(); RefreshPowers(); RefreshHud();
            });
            b.interactable = !owned && gm.Gold >= item.price;
        }

        // Habilidades de cada personagem do grupo.
        if (gm.Party != null)
        {
            foreach (PlayerStats pp in gm.Party)
            {
                if (pp == null) continue;
                GameObject h = AddRow(_shopContent, 26f);
                Text ht = AddRowText(h, NameOf(pp) + (pp.Locked ? " 🔒" : ""), 15, 0f, ParseColor(pp.Data));
                ht.fontStyle = FontStyle.Bold;
                for (int i = 0; i < 5; i++)
                {
                    int slot = i;
                    PowerData pw = GetLoadoutPower(pp, i);
                    GameObject row = AddRow(_shopContent, 34f);
                    if (pw == null)
                    {
                        AddRowText(row, "— vazio —", 14, 170f, new Color(0.7f, 0.7f, 0.7f));
                        AddRowText(row, "Monte na Build (🛠)", 13, 0f, new Color(0.7f, 0.7f, 0.7f));
                        AddRowButton(row, "—", 14, 150f, null).interactable = false;
                        continue;
                    }
                    int lvl = pp.SkillLevels != null && slot < pp.SkillLevels.Length ? pp.SkillLevels[slot] : 0;
                    int? cost = null;
                    try { cost = pp.SkillCost(slot); } catch { }
                    bool maxed = !cost.HasValue || cost.Value < 0;
                    AddRowText(row, (pw.dtype == "magico" ? "✨ " : "⚔️ ") + pw.name, 14, 220f, Color.white);
                    AddRowText(row, lvl == 0 ? "🔒 Bloqueada" : "Nv. " + lvl + "/10", 13, 110f, new Color(1f, 0.85f, 0.3f));
                    string label = lvl == 0 ? "Comprar — " + (cost.HasValue ? cost.Value : 0) + " ouro"
                        : (maxed ? "MÁX" : "Upar — " + cost.Value + " ouro");
                    Button b = AddRowButton(row, label, 14, 180f, () =>
                    {
                        var g2 = GameManager.Instance;
                        if (g2 == null) return;
                        bool ok = false;
                        try { ok = g2.Shop != null && g2.Shop.BuySkill(pp, slot); } catch (Exception e) { Debug.LogWarning("BuySkill falhou: " + e.Message); }
                        Toast(ok ? pw.name + " — Nv. " + (pp.SkillLevels != null ? pp.SkillLevels[slot] : 0) + "!" : "Ouro insuficiente ou habilidade no máximo.");
                        RefreshShop(); RefreshPowers();
                    });
                    b.interactable = !pp.Locked && !maxed && cost.HasValue && gm.Gold >= cost.Value;
                }
            }
        }
    }

    // ---------- build ----------
    PlayerStats SelectedBuildStats()
    {
        var gm = GameManager.Instance;
        if (gm?.Party == null || gm.Party.Count == 0) return gm?.ActivePlayer;
        if (_buildChar < 0 || _buildChar >= gm.Party.Count) _buildChar = gm.ActiveIndex;
        if (_buildChar < 0 || _buildChar >= gm.Party.Count) _buildChar = 0;
        return gm.Party[_buildChar];
    }

    public void RefreshBuild()
    {
        if (_buildCharRow == null) return;
        var gm = GameManager.Instance;
        PlayerStats sel = SelectedBuildStats();

        ClearChildren(_buildCharRow);
        if (gm?.Party != null)
        {
            for (int i = 0; i < gm.Party.Count && i < 6; i++)
            {
                int idx = i;
                PlayerStats s = gm.Party[i];
                Button b = AddButton(_buildCharRow.gameObject, "Char" + (i + 1), s != null ? NameOf(s) : "?", 14, () =>
                {
                    _buildChar = idx;
                    RefreshBuild();
                });
                if (i == _buildChar)
                {
                    ColorBlock cb = b.colors;
                    cb.normalColor = new Color(0.55f, 0.4f, 0.9f, 1f);
                    b.colors = cb;
                }
                if (s != null && s.Locked) b.interactable = false;
            }
        }

        ClearChildren(_buildSlotsContent);
        string[] slotKeys = { "Q", "E", "R", "F", "G" };
        for (int i = 0; i < 5; i++)
        {
            int slot = i;
            PowerData p = GetLoadoutPower(sel, slot);
            string label = slotKeys[i] + " · " + (p != null ? ((p.dtype == "magico" ? "✨ " : "⚔️ ") + p.name) : "— vazio —");
            Button b = AddButton(_buildSlotsContent.gameObject, "Slot" + (i + 1), label, 13, () =>
            {
                var g2 = GameManager.Instance;
                var s2 = SelectedBuildStats();
                if (s2 == null) return;
                try { g2?.Build?.RemovePower(s2, slot); } catch (Exception e) { Debug.LogWarning("RemovePower falhou: " + e.Message); }
                RefreshBuild(); RefreshPowers();
            });
            b.interactable = p != null;
        }

        ClearChildren(_buildPoolContent);
        var pool = gm?.Build?.Pool;
        if (pool == null || pool.Count == 0)
        {
            GameObject row = AddRow(_buildPoolContent, 30f);
            AddRowText(row, "Pool de habilidades vazio — o sistema de Build ainda não carregou.", 13, 0f, new Color(0.8f, 0.8f, 0.8f));
            return;
        }
        foreach (PowerData pw in pool)
        {
            if (pw == null) continue;
            PowerData power = pw;
            GameObject row = AddRow(_buildPoolContent, 34f);
            AddRowText(row, (power.dtype == "magico" ? "✨ " : "⚔️ ") + power.name + (power.rarity > 0 ? " [" + Rarity.Name(power.rarity) + "]" : ""), 14, 240f, power.rarity > 0 ? Rarity.ColorOf(power.rarity) : Color.white);
            AddRowText(row, power.cost + " mana", 13, 80f, new Color(0.6f, 0.8f, 1f));
            AddRowText(row, "dano " + power.damage, 13, 80f, new Color(1f, 0.7f, 0.7f));
            AddRowText(row, !string.IsNullOrEmpty(power.from) ? "de " + power.from : "", 12, 0f, new Color(0.7f, 0.7f, 0.7f));
            AddRowButton(row, "Equipar", 14, 100f, () =>
            {
                var g2 = GameManager.Instance;
                var s2 = SelectedBuildStats();
                if (s2 == null) return;
                try
                {
                    // Equipa no 1º slot vazio (o overload de 2 args faz o mesmo).
                    int slot = -1;
                    for (int i = 0; i < 5; i++)
                        if (s2.Loadout == null || i >= s2.Loadout.Length || s2.Loadout[i] == null) { slot = i; break; }
                    if (slot < 0) { Toast("Todos os 5 slots estão cheios — remova uma habilidade primeiro."); return; }
                    g2?.Build?.EquipPower(s2, slot, power);
                }
                catch (Exception e) { Debug.LogWarning("EquipPower falhou: " + e.Message); }
                RefreshBuild(); RefreshPowers();
            });
        }
    }

    // ---------- minimapa ----------
    int MmX(float x) { return Mathf.Clamp(Mathf.RoundToInt((x - _mmCenter.x + _mmRange) / (_mmRange * 2f) * 164f), 0, 163); }
    int MmY(float z) { return Mathf.Clamp(163 - Mathf.RoundToInt((z - _mmCenter.z + _mmRange) / (_mmRange * 2f) * 164f), 0, 163); }

    void MmPlot(int px, int py, int size, Color32 c)
    {
        int half = size / 2;
        for (int y = py - half; y <= py + half; y++)
            for (int x = px - half; x <= px + half; x++)
                if (x >= 0 && x < 164 && y >= 0 && y < 164) _mmPixels[y * 164 + x] = c;
    }

    void DrawMinimap()
    {
        if (_mmTex == null || _mmPixels == null) return;
        var gm0 = GameManager.Instance;
        Vector3 playerPos = gm0 != null && gm0.ActivePlayer != null ? gm0.ActivePlayer.transform.position : Vector3.zero;
        string mapId = Islands.MapIdAt(playerPos);
        _mmCenter = mapId == "vila" ? Vector3.zero : Islands.Get(mapId).center;
        _mmRange = mapId == "vila" ? 90f : 52f;
        Color32 ground = mapId == "vila" ? new Color32(58, 128, 51, 255)
            : (Color32)Color.Lerp(Islands.Get(mapId).ground, Color.black, 0.35f);
        for (int i = 0; i < _mmPixels.Length; i++) _mmPixels[i] = ground;
        if (mapId == "vila")
        {
            int r = Mathf.RoundToInt(38f / (_mmRange * 2f) * 164f);
            for (int y = 0; y < 164; y++)
                for (int x = 0; x < 164; x++)
                {
                    int dx = x - 82, dy = y - 82;
                    if (dx * dx + dy * dy <= r * r) _mmPixels[y * 164 + x] = new Color32(158, 153, 140, 255);
                }
            for (int y = MmY(-62) - 3; y <= MmY(-62) + 3; y++)
                for (int x = MmX(0) - 8; x <= MmX(0) + 8; x++)
                    if (x >= 0 && x < 164 && y >= 0 && y < 164) _mmPixels[y * 164 + x] = new Color32(90, 90, 100, 255);
            MmPlot(MmX(9f), MmY(9f), 5, (Color32)Islands.Get("gelo").color);
            MmPlot(MmX(-9f), MmY(9f), 5, (Color32)Islands.Get("vulcao").color);
            MmPlot(MmX(0f), MmY(-12f), 5, (Color32)Islands.Get("sombria").color);
        }
        else
        {
            Vector3 c = Islands.Get(mapId).center;
            MmPlot(MmX(c.x), MmY(c.z + 10f), 5, new Color32(80, 240, 120, 255));
        }
        // Monstros do mapa atual (mini/chefão em magenta, maior).
        if (gm0 != null && gm0.Spawner != null)
            foreach (EnemyAI e in gm0.Spawner.Enemies)
            {
                if (e == null || e.IsFriendly || e.IsDying) continue;
                if (Islands.MapIdAt(e.transform.position) != mapId) continue;
                bool special = e.WaveTag == "mini" || e.WaveTag == "chefao" || e.IsBoss;
                MmPlot(MmX(e.transform.position.x), MmY(e.transform.position.z), special ? 6 : 3,
                    special ? new Color32(255, 0, 200, 255) : new Color32(220, 40, 40, 255));
            }
        // Boss vivo mais próximo (quadrado maior, magenta).
        var gm = GameManager.Instance;
        if (gm != null)
        {
            object boss = null;
            try { boss = gm.Bosses?.NearestAliveBoss(gm.ActivePlayer != null ? gm.ActivePlayer.transform.position : Vector3.zero); } catch { }
            if (boss != null && TryGetPosition(boss, out Vector3 bp))
                MmPlot(MmX(bp.x), MmY(bp.z), 5, new Color32(255, 0, 200, 255));
            // Heróis (pontos coloridos; ativo com contorno branco maior).
            if (gm.Party != null)
            {
                foreach (PlayerStats s in gm.Party)
                {
                    if (s == null || s.Locked) continue;
                    if (Islands.MapIdAt(s.transform.position) != mapId) continue;
                    Color32 c = s.Dead ? new Color32(120, 120, 120, 255) : ParseColor(s.Data);
                    MmPlot(MmX(s.transform.position.x), MmY(s.transform.position.z), 3, c);
                }
                if (gm.ActivePlayer != null)
                    MmPlot(MmX(gm.ActivePlayer.transform.position.x), MmY(gm.ActivePlayer.transform.position.z), 5, new Color32(255, 255, 255, 255));
            }
        }
        _mmTex.SetPixels32(_mmPixels);
        _mmTex.Apply();
    }
}

// v24: arrastar e soltar nos slots do inventario, com fantasma seguindo
// o mouse. Clique simples seleciona; 2 cliques/direito usa/equipa/guarda.
public class InventoryDragSlot : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public UIManager Owner;
    public int Kind;  // 0 mochila, 1 equipado
    public int Index;
    GameObject _ghost;
    bool _dragging;

    public void OnPointerClick(PointerEventData e)
    {
        if (_dragging || Owner == null) return;
        Owner.OnSlotClicked(Kind, Index,
            e.button == PointerEventData.InputButton.Right, e.clickCount);
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (Owner == null) return;
        string label = Owner.SlotEntryText(Kind, Index);
        if (string.IsNullOrEmpty(label)) return;
        _dragging = true;
        Canvas canvas = GetComponentInParent<Canvas>();
        _ghost = new GameObject("Arrastando", typeof(RectTransform), typeof(Image));
        _ghost.transform.SetParent(canvas != null ? canvas.transform : transform, false);
        _ghost.transform.SetAsLastSibling();
        Image img = _ghost.GetComponent<Image>();
        img.color = new Color(0.2f, 0.16f, 0.07f, 0.92f);
        img.raycastTarget = false;
        RectTransform rt = _ghost.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(130f, 54f);
        GameObject tg = new GameObject("Texto", typeof(RectTransform));
        tg.transform.SetParent(_ghost.transform, false);
        Text t = tg.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = label; t.fontSize = 14; t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        RectTransform trt = tg.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        MoveGhost(e);
    }

    public void OnDrag(PointerEventData e) { if (_ghost != null) MoveGhost(e); }

    void MoveGhost(PointerEventData e)
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        RectTransform canvasRt = canvas != null ? canvas.GetComponent<RectTransform>() : null;
        if (canvasRt != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRt, e.position, e.pressEventCamera, out Vector2 local))
            _ghost.GetComponent<RectTransform>().anchoredPosition = local;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (_ghost != null) Destroy(_ghost);
        _ghost = null;
        if (!_dragging || Owner == null) { _dragging = false; return; }
        _dragging = false;
        // Acha o slot sob o mouse (o fantasma nao bloqueia raycast).
        var results = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(e, results);
        foreach (RaycastResult r in results)
        {
            InventoryDragSlot target = r.gameObject.GetComponentInParent<InventoryDragSlot>();
            if (target != null && target != this)
            {
                Owner.OnSlotDrop(Kind, Index, target.Kind, target.Index);
                return;
            }
        }
    }
}
