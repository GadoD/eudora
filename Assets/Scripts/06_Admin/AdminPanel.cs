using System;
using UnityEngine;
using UnityEngine.UI;

// Sistema F9 separado: painel e comandos de administrador iguais aos do
// navegador, sem ficar dentro do GameManager nem do UIManager.
// Ele se cria sozinho ao entrar na cena; F9 abre e fecha.
public class AdminPanel : MonoBehaviour
{
    public static bool IsOpen;
    public static bool HpLock;
    public static bool InfiniteMana;
    public static bool NoCooldown;
    public static float DamageMult = 1f;
    public static float PhysicalMult = 1f;
    public static float MagicalMult = 1f;
    public static float CooldownMult = 1f;
    public static float DropMult = 1f;   // multiplicador de chance de drop
    public static float XpMult = 1f;     // multiplicador de XP
    public static float SpeedMult = 1f;  // multiplicador de velocidade
    public static bool Fly;              // voar: Espaço sobe, Ctrl/C desce

    GameObject _panel;
    Transform _content;
    InputField _command;
    Text _status;
    Font _font;

    public static float DamageMultFor(string dtype)
    {
        return DamageMult * (dtype == "fisico" ? PhysicalMult : MagicalMult);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        if (FindFirstObjectByType<AdminPanel>() != null) return;
        new GameObject("AdminPanel (F9)").AddComponent<AdminPanel>();
    }

    void Awake()
    {
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Build();
        _panel.SetActive(false);
    }

    void Update()
    {
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.F9)) Toggle();
        if (HpLock)
        {
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.Party != null)
                foreach (PlayerStats p in gm.Party)
                    if (p != null && !p.Dead) p.Hp = p.MaxHp;
        }
    }

    void Toggle()
    {
        IsOpen = !_panel.activeSelf;
        _panel.SetActive(IsOpen);
        Cursor.lockState = IsOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = IsOpen;
        RefreshStatus();
    }

    void Build()
    {
        GameObject canvasGo = new GameObject("AdminCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasGo.AddComponent<GraphicRaycaster>();

        _panel = new GameObject("PainelAdmin", typeof(RectTransform), typeof(Image));
        _panel.transform.SetParent(canvasGo.transform, false);
        RectTransform rt = _panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 0.5f); rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-16f, 0f);
        rt.sizeDelta = new Vector2(380f, 920f);
        _panel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.96f);

        // Painel com rolagem: cabe todas as opções novas do ADM.
        GameObject scrollGo = new GameObject("Rolagem", typeof(RectTransform));
        scrollGo.transform.SetParent(_panel.transform, false);
        RectTransform srt = scrollGo.GetComponent<RectTransform>();
        srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
        srt.offsetMin = new Vector2(8f, 8f); srt.offsetMax = new Vector2(-8f, -8f);
        ScrollRect scroll = scrollGo.AddComponent<ScrollRect>();
        scroll.horizontal = false; scroll.vertical = true;
        scroll.scrollSensitivity = 40f;
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollGo.transform, false);
        RectTransform vrt = viewport.GetComponent<RectTransform>();
        vrt.anchorMin = Vector2.zero; vrt.anchorMax = Vector2.one;
        vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;
        GameObject content = new GameObject("Conteudo", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        RectTransform crt = content.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0f, 1f); crt.anchorMax = new Vector2(1f, 1f);
        crt.pivot = new Vector2(0.5f, 1f);
        crt.anchoredPosition = Vector2.zero;
        crt.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.spacing = 6f;
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = vrt;
        scroll.content = crt;
        _content = content.transform;

        AddLabel("Comandos de Administrador (F9)", 20, true);
        _status = AddLabel("", 14, false);

        AddButton("HP fixo / God", () => { HpLock = !HpLock; Toast("HP fixo: " + OnOff(HpLock)); });
        AddButton("Mana infinita", () => { InfiniteMana = !InfiniteMana; Toast("Mana infinita: " + OnOff(InfiniteMana)); });
        AddButton("Mana cheia", () => Active(p => p.RestoreManaFull()));
        AddButton("Mana maxima +100", () => ChangeManaMax(100));
        AddButton("Mana maxima -100", () => ChangeManaMax(-100));
        AddButton("Dano +0.5", () => { DamageMult = Mathf.Clamp(DamageMult + 0.5f, 0.5f, 5f); Toast("Dano x" + DamageMult.ToString("0.0")); });
        AddButton("Dano -0.5", () => { DamageMult = Mathf.Clamp(DamageMult - 0.5f, 0.5f, 5f); Toast("Dano x" + DamageMult.ToString("0.0")); });
        AddButton("Dano fisico +0.5", () => { PhysicalMult = Mathf.Clamp(PhysicalMult + 0.5f, 0.5f, 5f); Toast("Dano fisico x" + PhysicalMult.ToString("0.0")); });
        AddButton("Dano magico +0.5", () => { MagicalMult = Mathf.Clamp(MagicalMult + 0.5f, 0.5f, 5f); Toast("Dano magico x" + MagicalMult.ToString("0.0")); });
        AddButton("Sem cooldown", () => { NoCooldown = !NoCooldown; Toast("Sem cooldown: " + OnOff(NoCooldown)); });
        AddButton("Cooldown x1", () => { NoCooldown = false; CooldownMult = 1f; Toast("Cooldown x1.0"); });

        AddButton("+5 monstros", () => SpawnMass(5));
        AddButton("+10 monstros", () => SpawnMass(10));
        AddButton("+20 monstros", () => SpawnMass(20));
        AddButton("Boss +1", () => GameManager.Instance?.Bosses?.SpawnNextBoss());
        AddButton("Todos os bosses", () => GameManager.Instance?.Bosses?.SpawnAllBosses());
        AddButton("Elite (tier 3)", () => GameManager.Instance?.Spawner?.SpawnElite(5));
        AddButton("Monstros tier 4", () => GameManager.Instance?.Spawner?.SpawnLegendary(3));
        AddButton("Eliminar monstros", () => GameManager.Instance?.Spawner?.KillAll(true));

        AddButton("+5 niveis", () => GameManager.Instance?.Levels?.AddLevels(5));
        AddButton("+5000 ouro", () => { GameManager.Instance?.AddGold(5000); Toast("+5000 ouro"); });
        AddButton("Liberar tudo / Max", MaxAll);
        AddButton("Reviver aliados", () => GameManager.Instance?.ReviveAllies(0.5f));
        AddButton("Reiniciar partida", () => GameManager.Instance?.RestartGame());

        AddButton("Dificuldade: Facil", () => SetDifficulty("facil"));
        AddButton("Dificuldade: Normal", () => SetDifficulty("normal"));
        AddButton("Dificuldade: Dificil", () => SetDifficulty("dificil"));
        AddButton("Dificuldade: Extrema", () => SetDifficulty("extrema"));

        AddLabel("— Teleporte (portais/mapas) —", 16, true);
        foreach (string mapId in new[] { "vila", "gelo", "vulcao", "sombria", "floresta", "deserto", "cristal", "cemiterio" })
        {
            string id = mapId;
            AddButton("Teleportar: " + Islands.MapName(id), () => IslandSystem.Instance?.Teleport(id));
        }
        AddLabel("— Ondas / semi-bosses / chefão / lendário —", 16, true);
        AddButton("Spawnar 3 semi-bosses (mapa atual)", () => WaveSystem.Instance?.AdminSpawnMini(CurrentMap()));
        AddButton("Spawnar CHEFÃO (mapa atual)", () => WaveSystem.Instance?.AdminSpawnBoss(CurrentMap()));
        AddButton("⭐ Forçar MONSTRO LENDÁRIO (HP 5x chefão)", () => WaveSystem.Instance?.AdminForceLegendary(CurrentMap()));
        AddButton("Pular fase da onda", () => WaveSystem.Instance?.AdminSkipPhase(CurrentMap()));
        AddButton("Resetar onda do mapa", () => WaveSystem.Instance?.AdminResetWave(CurrentMap()));
        AddLabel("— Itens / builds / poderes —", 16, true);
        for (int r = 0; r <= 4; r++)
        {
            int rar = r;
            AddButton("Ganhar item " + Rarity.Name(rar), () => GiveItem(rar));
        }
        AddButton("Ganhar TODOS os itens de build", GiveAllBuildItems);
        AddButton("Liberar TODOS os poderes da loja", () => { PowerShop.UnlockAll(); Toast("Todos os poderes liberados na Build (B)"); });
        AddButton("Limpar mochila", ClearInventory);
        AddLabel("— Multiplicadores / mundo —", 16, true);
        AddButton("Drop x2 / x1", () => { DropMult = DropMult >= 2f ? 1f : DropMult * 2f; Toast("Chance de drop x" + DropMult); });
        AddButton("XP x2 / x1", () => { XpMult = XpMult >= 4f ? 1f : XpMult * 2f; Toast("XP x" + XpMult); });
        AddButton("Velocidade x1.5 / x1", () => { SpeedMult = SpeedMult > 1f ? 1f : 1.5f; Toast("Velocidade x" + SpeedMult); });
        AddButton("Voar (Espaço/Ctrl)", () => { Fly = !Fly; Toast("Voar: " + OnOff(Fly)); });
        AddButton("Fazer DIA", () => WorldLife.Instance?.SetTimeOfDay(true));
        AddButton("Fazer NOITE", () => WorldLife.Instance?.SetTimeOfDay(false));
        AddButton("Curar grupo inteiro", HealParty);
        AddButton("Respawnar grupo na fonte", () => GameManager.Instance?.RespawnPartyAtFountain());
        AddButton("Auditar/corrigir materiais (texturas)", () =>
        {
            int n = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                n += MaterialAudit.FixHierarchy(r.gameObject);
            Toast("Materiais corrigidos: " + n + " (detalhes no Console)");
            Debug.Log("[MaterialAudit] Auditoria manual F9: " + n + " materiais corrigidos.");
        });

        _command = AddInput("/ajuda /tp gelo /miniboss /chefao /lendario /item lendario /voar /dia");
        AddButton("Rodar comando", RunCommand);
    }

    Text AddLabel(string text, int size, bool bold)
    {
        GameObject go = new GameObject("Texto", typeof(RectTransform));
        go.transform.SetParent(_content, false);
        Text label = go.AddComponent<Text>();
        label.font = _font; label.text = text; label.fontSize = size;
        label.color = Color.white; label.alignment = TextAnchor.MiddleLeft;
        if (bold) label.fontStyle = FontStyle.Bold;
        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = bold ? 34f : 44f; le.minHeight = le.preferredHeight;
        return label;
    }

    void AddButton(string text, Action onClick)
    {
        GameObject go = new GameObject(text, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(_content, false);
        go.GetComponent<Image>().color = new Color(0.43f, 0.2f, 0.84f, 1f);
        Button button = go.AddComponent<Button>();
        button.onClick.AddListener(() => { onClick?.Invoke(); RefreshStatus(); });

        GameObject textGo = new GameObject("Texto", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        Text label = textGo.AddComponent<Text>();
        label.font = _font; label.text = text; label.fontSize = 15;
        label.color = Color.white; label.alignment = TextAnchor.MiddleCenter;

        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 30f; le.minHeight = 30f;
    }

    InputField AddInput(string placeholder)
    {
        GameObject go = new GameObject("Comando", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(_content, false);
        go.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.05f, 1f);

        GameObject textGo = new GameObject("Texto", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        RectTransform trt = textGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(8f, 0f); trt.offsetMax = new Vector2(-8f, 0f);
        Text text = textGo.AddComponent<Text>();
        text.font = _font; text.fontSize = 14; text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;

        GameObject phGo = new GameObject("Placeholder", typeof(RectTransform));
        phGo.transform.SetParent(go.transform, false);
        RectTransform prt = phGo.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = new Vector2(8f, 0f); prt.offsetMax = new Vector2(-8f, 0f);
        Text ph = phGo.AddComponent<Text>();
        ph.font = _font; ph.fontSize = 13; ph.color = new Color(1f, 1f, 1f, 0.45f);
        ph.text = placeholder; ph.alignment = TextAnchor.MiddleLeft;

        InputField input = go.AddComponent<InputField>();
        input.textComponent = text;
        input.placeholder = ph;
        input.onSubmit.AddListener(_ => RunCommand());

        LayoutElement le = go.AddComponent<LayoutElement>();
        le.preferredHeight = 38f; le.minHeight = 38f;
        return input;
    }

    string CurrentMap()
    {
        GameManager gm = GameManager.Instance;
        return gm != null && gm.ActivePlayer != null
            ? Islands.MapIdAt(gm.ActivePlayer.transform.position) : "vila";
    }

    void GiveItem(int rar)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Inventory == null) return;
        string entry = BuildItems.Encode(BuildItems.RandomBuildId(), rar);
        Toast(gm.Inventory.AddItem(entry)
            ? "🎁 " + BuildItems.DisplayName(entry) + " na mochila (I)"
            : "Mochila cheia");
    }

    void GiveAllBuildItems()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Inventory == null) return;
        int n = 0;
        foreach (string id in BuildItems.AllBuildIds())
            if (gm.Inventory.AddItem(BuildItems.Encode(id, 3))) n++;
        Toast("🎁 " + n + " itens de build (épicos) na mochila");
    }

    void ClearInventory()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Inventory == null) return;
        for (int i = 0; i < gm.Inventory.Items.Length; i++) gm.Inventory.Items[i] = null;
        Toast("Mochila limpa");
    }

    void HealParty()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Party == null) return;
        foreach (PlayerStats p in gm.Party)
            if (p != null && !p.Dead) { p.HealFull(); p.RestoreManaFull(); }
        Toast("Grupo curado");
    }

    void RefreshStatus()
    {
        if (_status == null) return;
        GameManager gm = GameManager.Instance;
        int level = gm != null && gm.Levels != null ? gm.Levels.Level : 1;
        int gold = gm != null ? gm.Gold : 0;
        _status.text = "Nivel " + level + " | Ouro " + gold +
            " | Dano x" + DamageMult.ToString("0.0") +
            " | CD " + (NoCooldown ? "0" : "x" + CooldownMult.ToString("0.0")) +
            "\nGod " + OnOff(HpLock) + " | Mana infinita " + OnOff(InfiniteMana) +
            "\nDrop x" + DropMult + " | XP x" + XpMult + " | Vel x" + SpeedMult + " | Voar " + OnOff(Fly);
    }

    static string OnOff(bool value) => value ? "ON" : "OFF";
    static void Toast(string msg) => UiBridge.Toast(msg);

    void Active(Action<PlayerStats> action)
    {
        PlayerStats p = GameManager.Instance?.ActivePlayer;
        if (p != null) action(p);
    }

    void ChangeManaMax(int delta)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Party == null) return;
        foreach (PlayerStats p in gm.Party)
        {
            if (p == null) continue;
            p.BonusMp = Mathf.Max(-p.BaseMaxMp + 10, p.BonusMp + delta);
            p.RecalcMaxStats(gm.Levels != null ? gm.Levels.Level : 1);
        }
        Toast("Mana maxima alterada");
    }

    void SpawnMass(int count)
    {
        GameManager.Instance?.Spawner?.SpawnMass(count);
        Toast("+" + count + " monstros");
    }

    void SetDifficulty(string mode)
    {
        GameManager.Instance?.Difficulty?.SetDifficulty(mode, mode == "extrema");
    }

    void MaxAll()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        gm.Levels?.SetLevel(100);
        if (gm.Party != null)
            foreach (PlayerStats p in gm.Party)
                if (p != null) p.SkillLevels = new[] { 10, 10, 10, 10, 10 };
        gm.AddGold(5000);
        gm.CheckUnlocks();
        UiBridge.OnPartyChanged();
        Toast("Tudo liberado: nivel 100 e habilidades no maximo");
    }

    void RunCommand()
    {
        string raw = _command != null ? _command.text.Trim() : "";
        if (_command != null) _command.text = "";
        if (string.IsNullOrEmpty(raw)) return;

        string[] a = raw.TrimStart('/').ToLowerInvariant()
            .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (a.Length == 0) return;
        string cmd = a[0];
        float v = a.Length > 1 && float.TryParse(a[1], out float parsed) ? parsed : float.NaN;
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        switch (cmd)
        {
            case "respawn": case "spawnplayer": case "fonte":
                gm.RespawnPartyAtFountain(); break;
            case "ajuda": case "help":
                Toast("/god /mana N /dano N /cd N /spawn [tipo] [qtd] /bossall /tp vila|gelo|vulcao|sombria|floresta|deserto|cristal|cemiterio /miniboss /chefao /lendario /onda [n] /item comum|raro|epico|lendario /itens /poderes /drop N /xpmult N /velocidade N /voar /dia /noite /curar /respawn /limpar /elite /tier4 /max");
                break;
            case "god": case "hpfixo":
                HpLock = !HpLock; Toast("HP fixo: " + OnOff(HpLock)); break;
            case "mana":
                if (!float.IsNaN(v)) Active(p => p.Mp = Mathf.Clamp(Mathf.RoundToInt(v), 0, p.MaxMp));
                break;
            case "manamax":
                if (!float.IsNaN(v) && gm.ActivePlayer != null)
                    ChangeManaMax(Mathf.RoundToInt(v) - gm.ActivePlayer.MaxMp);
                break;
            case "dano":
                if (!float.IsNaN(v)) DamageMult = Mathf.Clamp(v, 0.5f, 5f);
                break;
            case "danofisico":
                if (!float.IsNaN(v)) PhysicalMult = Mathf.Clamp(v, 0.5f, 5f);
                break;
            case "danomagico":
                if (!float.IsNaN(v)) MagicalMult = Mathf.Clamp(v, 0.5f, 5f);
                break;
            case "cd":
                if (!float.IsNaN(v)) { NoCooldown = v == 0f; CooldownMult = NoCooldown ? 0f : Mathf.Clamp(v, 0.1f, 3f); }
                break;
            case "spawn":
                if (a.Length > 1 && float.TryParse(a[1], out float count)) SpawnMass(Mathf.RoundToInt(count));
                else
                {
                    int q = a.Length > 2 && int.TryParse(a[2], out int parsedQ) ? parsedQ : 1;
                    gm.Spawner?.SpawnMass(q, a.Length > 1 ? a[1] : null);
                }
                break;
            case "boss":
                int bosses = float.IsNaN(v) ? 1 : Mathf.Clamp(Mathf.RoundToInt(v), 1, 20);
                for (int i = 0; i < bosses; i++) gm.Bosses?.SpawnNextBoss();
                break;
            case "bossall": gm.Bosses?.SpawnAllBosses(); break;
            case "killall": case "matar": gm.Spawner?.KillAll(true); break;
            case "level":
                if (!float.IsNaN(v)) gm.Levels?.SetLevel(Mathf.Clamp(Mathf.RoundToInt(v), 1, 999));
                break;
            case "xp":
                if (!float.IsNaN(v)) gm.GainXP(Mathf.RoundToInt(v));
                break;
            case "gold": case "ouro":
                if (!float.IsNaN(v)) gm.AddGold(Mathf.RoundToInt(v));
                break;
            case "unlock": MaxAll(); break;
            case "dificuldade": case "diff":
                SetDifficulty(a.Length > 1 ? a[1] : "normal"); break;
            case "revive": case "reviver": gm.ReviveAllies(0.5f); break;
            case "elite": gm.Spawner?.SpawnElite(5); break;
            case "lendario": WaveSystem.Instance?.AdminForceLegendary(CurrentMap()); break;
            case "tier4": gm.Spawner?.SpawnLegendary(3); break;
            case "tp": case "teleporte":
                if (a.Length > 1) IslandSystem.Instance?.Teleport(a[1]);
                break;
            case "miniboss": case "semiboss": WaveSystem.Instance?.AdminSpawnMini(CurrentMap()); break;
            case "chefao": WaveSystem.Instance?.AdminSpawnBoss(CurrentMap()); break;
            case "onda":
                if (!float.IsNaN(v)) WaveSystem.Instance?.AdminSetWave(CurrentMap(), Mathf.RoundToInt(v));
                else WaveSystem.Instance?.AdminSkipPhase(CurrentMap());
                break;
            case "item":
                int rar = a.Length > 1 ? (a[1] == "lendario" ? 4 : a[1] == "epico" ? 3 : a[1] == "raro" ? 2 : a[1] == "incomum" ? 1 : 0) : 2;
                GiveItem(rar);
                break;
            case "itens": GiveAllBuildItems(); break;
            case "poderes": PowerShop.UnlockAll(); Toast("Todos os poderes liberados (B)"); break;
            case "drop": if (!float.IsNaN(v)) DropMult = Mathf.Clamp(v, 0.1f, 10f); break;
            case "xpmult": if (!float.IsNaN(v)) XpMult = Mathf.Clamp(v, 0.1f, 10f); break;
            case "velocidade": if (!float.IsNaN(v)) SpeedMult = Mathf.Clamp(v, 0.2f, 4f); break;
            case "voar": case "fly": Fly = !Fly; Toast("Voar: " + OnOff(Fly)); break;
            case "dia": WorldLife.Instance?.SetTimeOfDay(true); break;
            case "noite": WorldLife.Instance?.SetTimeOfDay(false); break;
            case "curar": HealParty(); break;
            case "limpar": ClearInventory(); break;
            case "manainfinita": case "infmana":
                InfiniteMana = !InfiniteMana; Toast("Mana infinita: " + OnOff(InfiniteMana)); break;
            case "max": MaxAll(); break;
            default:
                Toast("Comando desconhecido - digite /ajuda"); break;
        }
        RefreshStatus();
    }
}
