using UnityEngine;
using UnityEngine.UI;

// Mapa grande (M) e menu de teleporte (T), painel sólido e legível:
// abas Vila/Gelo/Vulcão/Sombria, marcadores do jogador, grupo, monstros,
// mini-bosses/chefão e portais, objetivo da onda e botão de teleporte.
// Cria-se sozinho; não depende do UIManager.
public class MapPanel : MonoBehaviour
{
    public static MapPanel Instance;
    public static bool IsOpen => Instance != null && Instance._root != null && Instance._root.activeSelf;

    GameObject _root;
    RectTransform _mapArea;
    Text _title, _info;
    readonly System.Collections.Generic.List<Button> _tabBtns = new System.Collections.Generic.List<Button>();
    string _tab = "vila";
    float _refreshT;
    Font _font;

    static readonly string[] Tabs = { "vila", "gelo", "vulcao", "sombria", "floresta", "deserto", "cristal", "cemiterio" };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<MapPanel>() == null)
            new GameObject("MapPanel").AddComponent<MapPanel>();
    }

    void Awake()
    {
        Instance = this;
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica" }, 16);
        Build();
        _root.SetActive(false);
    }

    GameObject GO(string name, Transform parent)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<RectTransform>();
        return g;
    }

    Text AddText(GameObject parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        GameObject g = GO("Texto", parent.transform);
        Text t = g.AddComponent<Text>();
        t.font = _font; t.text = text; t.fontSize = size; t.color = color; t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        return t;
    }

    Button AddButton(GameObject parent, string label, int size, System.Action onClick)
    {
        GameObject g = GO("Botao", parent.transform);
        Image img = g.AddComponent<Image>();
        img.color = new Color(0.32f, 0.22f, 0.55f, 1f);
        Button b = g.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.32f, 0.22f, 0.55f, 1f);
        cb.highlightedColor = new Color(0.48f, 0.34f, 0.8f, 1f);
        cb.pressedColor = new Color(0.2f, 0.14f, 0.4f, 1f);
        b.colors = cb;
        Text t = AddText(g, label, size, Color.white, TextAnchor.MiddleCenter);
        RectTransform trt = t.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        if (onClick != null) b.onClick.AddListener(() => onClick());
        return b;
    }

    void Build()
    {
        Canvas cv = gameObject.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 20;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        _root = GO("MapaGrande", transform);
        RectTransform rrt = _root.GetComponent<RectTransform>();
        rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
        rrt.offsetMin = Vector2.zero; rrt.offsetMax = Vector2.zero;
        _root.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        // Borda dourada + caixa sólida quase opaca.
        GameObject border = GO("Borda", _root.transform);
        RectTransform brt = border.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = new Vector2(948f, 668f);
        border.AddComponent<Image>().color = new Color(0.85f, 0.65f, 0.2f, 1f);

        GameObject box = GO("Caixa", _root.transform);
        RectTransform boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(940f, 660f);
        box.AddComponent<Image>().color = new Color(0.06f, 0.06f, 0.1f, 0.92f);

        _title = AddText(box, "🗺 Mapa", 26, new Color(1f, 0.85f, 0.3f));
        _title.fontStyle = FontStyle.Bold;
        RectTransform trt = _title.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.anchoredPosition = new Vector2(20f, -14f); trt.sizeDelta = new Vector2(-120f, 38f);

        Button close = AddButton(box, "✕ Fechar", 16, Close);
        RectTransform crt = close.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = new Vector2(1f, 1f);
        crt.anchoredPosition = new Vector2(-86f, -30f); crt.sizeDelta = new Vector2(150f, 38f);

        // Abas dos mapas: 2 linhas de 4 (8 abas não cabem numa linha só).
        for (int i = 0; i < Tabs.Length; i++)
        {
            string tab = Tabs[i];
            Button b = AddButton(box, Islands.MapName(tab), 15, () => { _tab = tab; Refresh(); });
            RectTransform rt = b.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(131f + (i % 4) * 230f, -82f - (i / 4) * 46f);
            rt.sizeDelta = new Vector2(222f, 40f);
            _tabBtns.Add(b);
        }

        // Área do mapa desenhado.
        GameObject mapGo = GO("AreaMapa", box.transform);
        _mapArea = mapGo.GetComponent<RectTransform>();
        _mapArea.anchorMin = _mapArea.anchorMax = new Vector2(0f, 1f);
        _mapArea.pivot = new Vector2(0f, 1f);
        _mapArea.anchoredPosition = new Vector2(20f, -164f);
        _mapArea.sizeDelta = new Vector2(640f, 424f);
        mapGo.AddComponent<Image>().color = new Color(0.16f, 0.3f, 0.16f, 1f);

        _info = AddText(box, "", 17, Color.white);
        RectTransform irt = _info.GetComponent<RectTransform>();
        irt.anchorMin = irt.anchorMax = new Vector2(0f, 1f);
        irt.pivot = new Vector2(0f, 1f);
        irt.anchoredPosition = new Vector2(680f, -174f);
        irt.sizeDelta = new Vector2(240f, 330f);

        Button tp = AddButton(box, "🌀 Teleportar para cá", 17, () =>
        {
            Close();
            if (IslandSystem.Instance != null) IslandSystem.Instance.Teleport(_tab);
        });
        RectTransform tprt = tp.GetComponent<RectTransform>();
        tprt.anchorMin = tprt.anchorMax = new Vector2(0f, 1f);
        tprt.anchoredPosition = new Vector2(800f, -500f);
        tprt.sizeDelta = new Vector2(240f, 48f);

        Text legend = AddText(box,
            "⬜ você · coloridos = grupo · 🟥 monstros · 🟪 mini-boss/chefão · 🌀 portais\n" +
            "Controles: WASD mover · Q/E/R/F/G poderes · I inventário · B build · L loja · T teleporte · M mapa · F9 admin",
            15, new Color(0.9f, 0.9f, 0.9f));
        RectTransform lrt = legend.GetComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0f, 0f); lrt.anchorMax = new Vector2(1f, 0f);
        lrt.pivot = new Vector2(0f, 0f);
        lrt.anchoredPosition = new Vector2(20f, 12f);
        lrt.sizeDelta = new Vector2(-40f, 44f);
    }

    void Update()
    {
        if (AdminPanel.IsOpen) return;
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.M) ||
            GameInput.KeyDown(UnityEngine.InputSystem.Key.T))
        {
            if (IsOpen) Close(); else Open();
            return;
        }
        if (!IsOpen) return;
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.Escape)) { Close(); return; }
        _refreshT -= Time.deltaTime;
        if (_refreshT <= 0f) { _refreshT = 0.3f; Refresh(); }
    }

    public void Open()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.ActivePlayer != null)
            _tab = Islands.MapIdAt(gm.ActivePlayer.transform.position);
        _root.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Refresh();
    }

    public void Close()
    {
        _root.SetActive(false);
        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.IsGameOver && !gm.IsPaused && gm.ActiveController != null)
            gm.ActiveController.LockCursor();
    }

    // Converte posição do mundo para pixel dentro da área do mapa da aba.
    Vector2 ToMap(Vector3 pos)
    {
        Vector3 center = _tab == "vila" ? Vector3.zero : Islands.Get(_tab).center;
        float range = _tab == "vila" ? 82f : 50f;
        float x = (pos.x - center.x + range) / (range * 2f) * 640f;
        float y = (pos.z - center.z + range) / (range * 2f) * 424f;
        return new Vector2(Mathf.Clamp(x, 4f, 636f), Mathf.Clamp(y, 4f, 420f));
    }

    void Dot(Vector3 pos, float size, Color color)
    {
        GameObject g = GO("Marcador", _mapArea);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.anchoredPosition = ToMap(pos);
        rt.sizeDelta = new Vector2(size, size);
        g.AddComponent<Image>().color = color;
    }

    void Refresh()
    {
        if (_mapArea == null) return;
        for (int i = _mapArea.childCount - 1; i >= 0; i--)
            Destroy(_mapArea.GetChild(i).gameObject);
        _mapArea.GetComponent<Image>().color = _tab == "vila"
            ? new Color(0.16f, 0.3f, 0.16f, 1f)
            : Color.Lerp(Islands.Get(_tab).ground, Color.black, 0.45f);

        GameManager gm = GameManager.Instance;
        _title.text = "🗺 Mapa — " + Islands.MapName(_tab);
        for (int i = 0; i < _tabBtns.Count && i < Tabs.Length; i++)
        {
            bool sel = Tabs[i] == _tab;
            Color c = sel ? new Color(0.85f, 0.65f, 0.2f, 1f) : new Color(0.32f, 0.22f, 0.55f, 1f);
            ColorBlock cb = _tabBtns[i].colors;
            cb.normalColor = c;
            cb.highlightedColor = Color.Lerp(c, Color.white, 0.2f);
            _tabBtns[i].colors = cb;
            Image img = _tabBtns[i].GetComponent<Image>();
            if (img != null) img.color = c;
            Text label = _tabBtns[i].GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
                label.color = sel ? new Color(0.12f, 0.09f, 0.02f) : Color.white;
            }
        }

        // Estruturas de referência.
        if (_tab == "vila")
        {
            Dot(new Vector3(0f, 0f, 0f), 16f, new Color(0.75f, 0.72f, 0.65f));      // praça/fonte
            Dot(new Vector3(-13f, 0f, 25f), 12f, new Color(0.85f, 0.6f, 0.25f));   // taverna
            Dot(new Vector3(0f, 0f, -62f), 16f, new Color(0.45f, 0.45f, 0.55f));   // castelo
            Dot(new Vector3(9f, 0f, 9f), 10f, Islands.Get("gelo").color);
            Dot(new Vector3(-9f, 0f, 9f), 10f, Islands.Get("vulcao").color);
            Dot(new Vector3(0f, 0f, -12f), 10f, Islands.Get("sombria").color);
            Dot(new Vector3(15f, 0f, -4f), 10f, Islands.Get("floresta").color);
            Dot(new Vector3(-15f, 0f, -4f), 10f, Islands.Get("deserto").color);
            Dot(new Vector3(13f, 0f, 16f), 10f, Islands.Get("cristal").color);
            Dot(new Vector3(-13f, 0f, 16f), 10f, Islands.Get("cemiterio").color);
        }
        else
        {
            IslandDef d = Islands.Get(_tab);
            Dot(d.center + new Vector3(0f, 0f, 10f), 12f, new Color(0.4f, 0.95f, 0.5f)); // portal volta
            Dot(d.center + new Vector3(0f, 0f, -18f), 14f, d.color);                     // marco/chefão
        }

        if (gm != null && gm.Spawner != null)
            foreach (EnemyAI e in gm.Spawner.Enemies)
            {
                if (e == null || e.IsFriendly || e.IsDying) continue;
                if (Islands.MapIdAt(e.transform.position) != _tab) continue;
                bool special = e.WaveTag == "mini" || e.WaveTag == "chefao" || e.WaveTag == "lendario" || e.IsBoss;
                Dot(e.transform.position, special ? 13f : 7f,
                    special ? new Color(1f, 0.2f, 0.9f) : new Color(0.9f, 0.16f, 0.16f));
            }

        if (gm != null && gm.Party != null)
            foreach (PlayerStats p in gm.Party)
            {
                if (p == null || p.Locked) continue;
                if (Islands.MapIdAt(p.transform.position) != _tab) continue;
                Color c = p.Dead ? Color.gray
                    : CombatSystem.ColorFromHex(p.Data != null ? p.Data.color : "#ffffff");
                Dot(p.transform.position, p == gm.ActivePlayer ? 13f : 9f,
                    p == gm.ActivePlayer ? Color.white : c);
            }

        string objective = WaveSystem.Instance != null ? WaveSystem.Instance.ObjectiveText(_tab) : "";
        string desc = _tab == "vila"
            ? "Vila segura no centro, taverna com loja (L), castelo ao norte e 7 portais ao redor da fonte (ilhas + novas áreas)."
            : Islands.Get(_tab).desc;
        _info.text = desc + "\n\n" + objective +
            "\n\n🪙 Ouro: " + (gm != null ? gm.Gold : 0) +
            "\n⭐ Nível: " + (gm != null && gm.Levels != null ? gm.Levels.Level : 1);
    }
}
