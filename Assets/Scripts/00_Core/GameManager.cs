using System.Collections.Generic;
using UnityEngine;

// GameManager (singleton): party, ouro, XP, morte, fim de jogo, reinício,
// Boss e Baú do Castelo. Reiniciar (R) zera tudo e volta para a Taverna
// com o Francisco, SEM recarregar a cena.
//
// CORREÇÕES DOS BUGS DE 07/12:
// (1) PlayerController/CameraPivot: o pivô é procurado no herói e criado em
//     runtime se faltar (PlayerController.EnsurePivot); a câmera é presa ao
//     pivô do herói ativo e o LateUpdate tem fallback que segue o jogador.
// (2) PlayerStats.Data: o Awake monta o party e chama Setup com os dados
//     do JSON para CADA membro (não só o Francisco); o PlayerController usa
//     velocidade 5 de fallback se Data for nulo.
// (3) GameManager.Levels: o Awake resolve OU ADICIONA o LevelSystem, e todas
//     as chamadas são protegidas contra nulo.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Sistemas (resolvidos/adicionados no Awake)")]
    public LevelSystem Levels;
    public DifficultySystem Difficulty;
    public ShopSystem Shop;
    public BuildSystem Build;
    public SpawnSystem Spawner;
    public BossManager Bosses;
    public CombatSystem Combat;
    public InventorySystem Inventory;

    [Header("Party")]
    public List<PlayerStats> Party = new List<PlayerStats>();
    public int ActiveIndex;
    public PlayerStats ActivePlayer => Party != null && ActiveIndex >= 0 && ActiveIndex < Party.Count ? Party[ActiveIndex] : null;
    public PlayerController ActiveController;

    [Header("Progresso")]
    public int Gold;
    public int Kills;
    public int CastleKills;
    public bool CastleReady;
    public bool CastleClaimed;
    public bool IsGameOver;
    public bool IsPaused;

    // Compat com o código antigo:
    public bool IsOver { get => IsGameOver; set => IsGameOver = value; }
    public bool CastleChestReady { get => CastleReady; set => CastleReady = value; }
    public bool CastleChestClaimed { get => CastleClaimed; set => CastleClaimed = value; }

    [Header("Mundo (game-rules.json)")]
    public float WorldBound = 76f;
    public float SafeRadius = 38f;
    public int CastleNeedKills = 10;
    public Vector2 TavernPos = new Vector2(-13f, 25f);
    public Vector2 ChestPos = new Vector2(0f, -58f);


    // SPAWN GARANTIDO (v23): Play em QUALQUER cena spawna o jogador.
    // Se a cena nao tem GameManager (ex.: SampleScene vazia, ou ele deu
    // Play sem abrir VilaDoPaulo.unity), cria sistemas, HUD, camera, luz
    // e chao de emergencia. Na cena do Montar Tudo nao duplica nada.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (FindFirstObjectByType<GameManager>() != null) return;
        Debug.LogWarning("[Eudora] Cena sem GameManager: criando sistemas de emergencia para spawnar o jogador. " +
            "Para o mapa completo, abra Assets/Scenes/VilaDoPaulo.unity (Montar Tudo com Play desligado).");
        if (Camera.main == null)
        {
            GameObject cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            cam.AddComponent<Camera>();
            cam.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0f, 8f, 14f);
        }
        if (FindFirstObjectByType<Light>() == null)
        {
            GameObject sol = new GameObject("Directional Light");
            Light l = sol.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 0.9f;
            sol.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        if (GameObject.Find("Chao") == null && GameObject.Find("Mapa") == null)
        {
            GameObject chao = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chao.name = "Chao (emergencia)";
            chao.transform.position = new Vector3(0f, -0.5f, 0f);
            chao.transform.localScale = new Vector3(240f, 1f, 240f);
        }
        new GameObject("GameManager").AddComponent<GameManager>();
        if (FindFirstObjectByType<UIManager>() == null)
        {
            GameObject hud = new GameObject("HUD");
            Canvas canvas = hud.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            UnityEngine.UI.CanvasScaler scaler = hud.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            hud.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            hud.AddComponent<UIManager>();
        }
        if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            System.Type ui = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (ui != null) es.AddComponent(ui);
            else es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
    }

    void Start()
    {
        // Rede de seguranca: se por algum motivo o party nao spawnou no
        // Awake, tenta de novo e avisa no Console + tela.
        if (Party == null || Party.Count == 0 || ActivePlayer == null)
        {
            Debug.LogWarning("[Eudora] Party vazio no Start: reconstruindo spawn...");
            BuildParty();
            if (Party.Count > 0) TransferController(null, ActivePlayer);
        }
        if (ActivePlayer != null)
        {
            Vector3 pos = ActivePlayer.transform.position;
            Debug.Log("[Eudora] Spawnou: " + ActivePlayer.Data.name + " na fonte " + pos);
            UiBridge.Toast("Spawnou: " + ActivePlayer.Data.name + " na fonte");
            if (ActiveController != null) ActiveController.SnapCameraBehind();
        }
        else Debug.LogError("[Eudora] FALHA DE SPAWN: nenhum jogador. Screenshot do Console, por favor.");
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // (3) Resolve OU ADICIONA cada sistema — nunca fica nulo.
        Levels = GetComponent<LevelSystem>() ?? gameObject.AddComponent<LevelSystem>();
        Difficulty = GetComponent<DifficultySystem>() ?? gameObject.AddComponent<DifficultySystem>();
        Shop = GetComponent<ShopSystem>() ?? gameObject.AddComponent<ShopSystem>();
        Build = GetComponent<BuildSystem>() ?? gameObject.AddComponent<BuildSystem>();
        Spawner = GetComponent<SpawnSystem>() ?? gameObject.AddComponent<SpawnSystem>();
        Bosses = GetComponent<BossManager>() ?? gameObject.AddComponent<BossManager>();
        Combat = GetComponent<CombatSystem>() ?? gameObject.AddComponent<CombatSystem>();
        Inventory = GetComponent<InventorySystem>() ?? gameObject.AddComponent<InventorySystem>();

        GameRules rules = GameData.LoadRules();
        if (rules != null && rules.world != null)
        {
            WorldBound = rules.world.bound;
            SafeRadius = rules.world.safeRadius;
            if (rules.world.tavern != null && rules.world.tavern.Length >= 2)
                TavernPos = new Vector2(rules.world.tavern[0], rules.world.tavern[1]);
        }
        if (rules != null && rules.castleReward != null)
        {
            CastleNeedKills = rules.castleReward.needKills;
            if (rules.castleReward.chestPosition != null && rules.castleReward.chestPosition.Length >= 2)
                ChestPos = new Vector2(rules.castleReward.chestPosition[0], rules.castleReward.chestPosition[1]);
        }

        BuildParty();
        if (Party.Count > 0)
        {
            TransferController(null, ActivePlayer);
            if (Spawner != null)
            {
                Spawner.SpawnFixedSpots();
                Spawner.SpawnCastleKnights();
                Spawner.InitialRandom(12);
            }
            if (Bosses != null) Bosses.SpawnAllBosses();
        }
    }

    // (2) Monta o party com os dados do JSON para cada membro.
    // Reaproveita os heróis já colocados na cena pelo Montar Mapa (por nome);
    // só instancia do prefab Resources "Prefabs/Heroes/<id>" quem não existir;
    // sem prefab, cria um placeholder (cápsula com a cor do personagem).
    void BuildParty()
    {
        CharactersFile chars = GameData.LoadCharacters();
        if (chars == null || chars.characters == null || chars.characters.Length == 0)
        {
            // Sem JSON o jogo NAO fica sem jogador: usa dados embutidos.
            Debug.LogError("[GameManager] characters.json nao carregado (Assets/Resources/Data/). " +
                "Usando personagens embutidos para garantir o spawn.");
            chars = FallbackCharacters();
        }
        Party.Clear();
        int startIndex = 0;
        for (int i = 0; i < chars.characters.Length; i++)
        {
            CharacterData c = chars.characters[i];
            if (c == null) continue;
            // So reaproveita objeto da cena se ele JA for um heroi
            // (tem PlayerStats); um objeto qualquer com o mesmo nome
            // (placa, decoracao) nao pode virar o jogador.
            GameObject go = null;
            foreach (PlayerStats ps in FindObjectsByType<PlayerStats>(FindObjectsSortMode.None))
                if (ps.Data != null && ps.Data.id == c.id) { go = ps.gameObject; break; }
            if (go == null)
            {
                // v22: rig limpo (ossos nomeados, armas separadas) é o padrão;
                // o FBX Saga antigo só entra se o prefab limpo não existir.
                GameObject prefab = Resources.Load<GameObject>("Prefabs/Heroes/" + c.id)
                    ?? Resources.Load<GameObject>("Prefabs/Saga/" + c.id);
                if (prefab != null)
                    go = Instantiate(prefab, StartPos(c), Quaternion.identity);
                else
                    go = CreateHeroPlaceholder(c);
            }
            if (go == null) continue;
            go.name = c.name;
            PlayerStats stats = go.GetComponent<PlayerStats>();
            if (stats == null) stats = go.AddComponent<PlayerStats>();
            stats.Setup(c);
            stats.Locked = Levels != null && Levels.Level < c.unlockLevel;
            if (go.GetComponent<SimpleCharacterAnimator>() == null && go.GetComponent<SagaCharacterAnimator>() == null) go.AddComponent<SimpleCharacterAnimator>();
            MaterialAudit.FixHierarchy(go); // v24: textura bugada nunca magenta
            PlaceAtSpawn(go, c);
            AddBaseLabel(stats); // v24: nome flutuante de quem espera na base
            Party.Add(stats);
            if (c.id == chars.startCharacter) startIndex = Party.Count - 1;
        }
        ActiveIndex = startIndex;
        UpdatePlayerTags();
    }

    // Circulo ao redor da fonte (raio 6, fonte tem raio 3: livre de
    // collider). y=0.25 fica ACIMA do topo da praca (0.1) e dos
    // caminhos (0.13): spawnar exatamente em cima do collider travava
    // o CharacterController dentro do chao.
    static Vector3 StartPos(CharacterData c)
    {
        if (c.start != null && c.start.Length >= 2) return new Vector3(c.start[0], 0.25f, c.start[1]);
        return new Vector3(0f, 0.25f, 6f);
    }

    static void ConfigureController(GameObject go)
    {
        CharacterController cc = go.GetComponent<CharacterController>();
        if (cc == null) cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.08f;
        cc.enabled = true;
    }

    // Posiciona com o CharacterController DESLIGADO (mover com ele
    // ligado pode ser revertido pela fisica), olhando para a fonte.
    static void PlaceAtSpawn(GameObject go, CharacterData c)
    {
        go.SetActive(true);
        CharacterController cc = go.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        Vector3 pos = StartPos(c);
        go.transform.position = pos;
        Vector3 toFountain = -pos; toFountain.y = 0f;
        if (toFountain.sqrMagnitude > 0.01f)
            go.transform.rotation = Quaternion.LookRotation(toFountain.normalized, Vector3.up);
        ConfigureController(go);
    }

    // v24: rotulo com nome/classe/cadeado sobre quem esta parado na base.
    static void AddBaseLabel(PlayerStats stats)
    {
        if (stats == null || stats.Data == null) return;
        if (stats.transform.Find("RotuloBase") != null) return;
        GameObject label = new GameObject("RotuloBase");
        label.transform.SetParent(stats.transform, false);
        label.transform.localPosition = new Vector3(0f, 2.25f, 0f);
        TextMesh tm = label.AddComponent<TextMesh>();
        tm.fontSize = 48; tm.characterSize = 0.11f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        label.AddComponent<ParkedLabel>().Stats = stats;
    }

    // v24: personagem nao-ativo fica PARADO na base (circulo da fonte),
    // nao segue o jogador. Voltar pra base = posicao de spawn dele.
    public void ParkAtBase(PlayerStats p)
    {
        if (p == null || p.Data == null) return;
        PlaceAtSpawn(p.gameObject, p.Data);
        SimpleCharacterAnimator anim = p.GetComponent<SimpleCharacterAnimator>();
        if (anim != null) anim.SetMoving(false);
    }

    // F9 /respawn: grupo inteiro de volta ao circulo da fonte, vivo.
    public void RespawnPartyAtFountain()
    {
        if (Party == null) return;
        foreach (PlayerStats p in Party)
        {
            if (p == null || p.Data == null) continue;
            if (p.Dead) p.Revive(1f);
            PlaceAtSpawn(p.gameObject, p.Data);
        }
        IsPaused = false;
        IsGameOver = false;
        if (ActiveController != null) ActiveController.SnapCameraBehind();
        UiBridge.Toast("Grupo respawnou na fonte");
        Debug.Log("[Eudora] Respawn do grupo na fonte.");
    }

    static CharactersFile FallbackCharacters()
    {
        CharacterData Mk(string id, string name, string cls, string color, int hp, int mp, float x, float z, int unlock)
        {
            return new CharacterData { id = id, name = name, @class = cls, color = color,
                hp = hp, mp = mp, speed = 5.6f, damage = 9f,
                start = new[] { x, z }, unlockLevel = unlock, powers = new PowerData[0] };
        }
        return new CharactersFile { startCharacter = "francisco", unlockEveryLevels = 5,
            characters = new[] {
                Mk("francisco", "Francisco", "Paladino", "#ffd040", 125, 90, 0f, 6f, 1),
                Mk("thiago", "Thiago", "Guerreiro", "#ff5a4a", 150, 70, 5.2f, 3f, 5),
                Mk("paulo", "Paulo", "Bardo", "#b07cff", 90, 110, 5.2f, -3f, 10),
                Mk("francisca", "Francisca", "Necromante", "#3fd070", 95, 110, 0f, -6f, 15),
                Mk("timoteo", "Timoteo", "Magico", "#c04aff", 85, 130, -5.2f, -3f, 20),
                Mk("base", "Heroi Base", "Personalizado", "#e8e8e8", 110, 100, -5.2f, 3f, 1),
            } };
    }

    // Sem prefab (Montar Tudo nao rodado): humanoide de primitivas
    // visivel e jogavel, SEM collider proprio (so o CharacterController)
    // e com os pes no chao — nunca invisivel nem enterrado.
    GameObject CreateHeroPlaceholder(CharacterData c)
    {
        GameObject go = new GameObject(c.name);
        go.transform.position = StartPos(c);
        Color color = CombatSystem.ColorFromHex(c.color);
        Shader shader = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
        Material mat = new Material(shader) { color = color };
        Material skin = new Material(shader) { color = new Color(0.92f, 0.76f, 0.6f) };
        void Part(PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material m)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(go.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = scale;
            Collider col = part.GetComponent<Collider>();
            if (col != null) Destroy(col);
            part.GetComponent<Renderer>().sharedMaterial = m;
        }
        Part(PrimitiveType.Capsule, "Corpo", new Vector3(0f, 0.95f, 0f), new Vector3(0.62f, 0.72f, 0.62f), mat);
        Part(PrimitiveType.Sphere, "Cabeca", new Vector3(0f, 1.62f, 0f), new Vector3(0.42f, 0.46f, 0.42f), skin);
        Part(PrimitiveType.Capsule, "Braco_E", new Vector3(-0.42f, 1.05f, 0f), new Vector3(0.2f, 0.42f, 0.2f), mat);
        Part(PrimitiveType.Capsule, "Braco_D", new Vector3(0.42f, 1.05f, 0f), new Vector3(0.2f, 0.42f, 0.2f), mat);
        Part(PrimitiveType.Capsule, "Perna_E", new Vector3(-0.16f, 0.35f, 0f), new Vector3(0.24f, 0.36f, 0.24f), mat);
        Part(PrimitiveType.Capsule, "Perna_D", new Vector3(0.16f, 0.35f, 0f), new Vector3(0.24f, 0.36f, 0.24f), mat);
        Debug.LogWarning("[GameManager] Prefab nao encontrado: Resources/Prefabs/Heroes/" + c.id +
            " — usando modelo de emergencia. Rode Destino Cruzado > Montar Tudo (Play desligado).");
        return go;
    }

    void UpdatePlayerTags()
    {
        for (int i = 0; i < Party.Count; i++)
        {
            if (Party[i] == null) continue;
            try { Party[i].gameObject.tag = i == ActiveIndex ? "Player" : "Untagged"; }
            catch { /* tag "Player" sempre existe; ignora se o projeto não a tiver */ }
        }
    }

    // ---------- input (teclas do jogo) ----------

    void Update()
    {
        if (IsGameOver)
        {
            if (GameInput.KeyDown(UnityEngine.InputSystem.Key.R)) RestartGame();
            return;
        }
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.P)) SetPaused(!IsPaused);
        if (IsPaused)
        {
            if (GameInput.KeyDown(UnityEngine.InputSystem.Key.R)) RestartGame();
            return;
        }
        if (MapPanel.IsOpen) return; // M/T/Esc tratados pelo MapPanel
        // Esc/L/B/I/Tab sao do UIManager (dono unico dos paineis).
        // Com painel aberto, nao solta poder nem troca de personagem.
        if (UIManager.Instance != null && UIManager.Instance.AnyPanelOpen()) return;

        if (AdminPanel.IsOpen) return;
        if (ActivePlayer == null) return;

        if (Cursor.lockState == CursorLockMode.Locked && GameInput.MouseLeftDown)
            Combat?.BasicAttack(ActivePlayer);

        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.Q)) Combat?.TryCast(ActivePlayer, 0);
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.E) && !IslandSystem.PromptActive) Combat?.TryCast(ActivePlayer, 1); // E perto de portal entra no portal, nao solta poder
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.R)) Combat?.TryCast(ActivePlayer, 2);
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.F)) Combat?.TryCast(ActivePlayer, 3);
        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.G)) Combat?.TryCast(ActivePlayer, 4);

        for (int i = 0; i < 6 && i < Party.Count; i++)
            if (GameInput.DigitDown(i)) SwitchTo(i);

        if (GameInput.KeyDown(UnityEngine.InputSystem.Key.V)) ToggleFirstPerson();

        // Baú do Castelo: perto de (0,-58) com o baú aberto.
        if (CastleReady && !CastleClaimed && ActivePlayer != null)
        {
            Vector2 p = new Vector2(ActivePlayer.transform.position.x, ActivePlayer.transform.position.z);
            if (Vector2.Distance(p, ChestPos) < 2.5f) ClaimCastleChest();
        }
    }

    void ToggleFirstPerson()
    {
        if (ActiveController == null || ActivePlayer == null) return;
        ActiveController.FirstPerson = !ActiveController.FirstPerson;
        SetHeroVisible(ActivePlayer, !ActiveController.FirstPerson);
        ActiveController.AttachCamera();
    }

    // Esconde/mostra o modelo do herói (1ª pessoa esconde o próprio corpo).
    void SetHeroVisible(PlayerStats stats, bool visible)
    {
        if (stats == null) return;
        foreach (Renderer r in stats.GetComponentsInChildren<Renderer>(true))
            r.enabled = visible;
    }

    // ---------- ouro / XP ----------

    public void AddGold(int amount)
    {
        if (amount != 0) Gold += amount;
    }

    public bool SpendGold(int amount)
    {
        if (amount < 0 || Gold < amount) return false;
        Gold -= amount;
        return true;
    }

    public void GainXP(int amount)
    {
        if (Levels != null) Levels.GainXp(Mathf.RoundToInt(amount * AdminPanel.XpMult));
    }

    // ---------- troca de personagem ----------

    public void SwitchTo(int i)
    {
        if (Party == null || i < 0 || i >= Party.Count || i == ActiveIndex) return;
        PlayerStats target = Party[i];
        if (target == null || target.Dead) return;
        if (target.Locked)
        {
            UiBridge.Toast("🔒 " + target.Data.name + " libera no nível " + target.Data.unlockLevel);
            return;
        }
        PlayerStats old = ActivePlayer;
        if (old != null)
        {
            SetHeroVisible(old, true);
            // v24: quem sai de cena volta pra base e fica parado la.
            if (!old.Dead) ParkAtBase(old);
        }
        ActiveIndex = i;
        // v24: quem entra comeca NA BASE (circulo da fonte), nao onde
        // o outro estava. Escolher personagem = trocar na base.
        ParkAtBase(target);
        TransferController(old, target);
        if (ActiveController != null) ActiveController.SnapCameraBehind();
        UpdatePlayerTags();
        UiBridge.OnPartyChanged();
        UiBridge.Toast(target.Data.name + " — " + target.Data.@class);
    }

    // O PlayerController fica NO herói ativo: remove do antigo e adiciona
    // no novo via AddComponent, copiando o yaw. Sem duplicar componentes
    // nem perder a referência da câmera (AttachCamera no novo pivô).
    void TransferController(PlayerStats from, PlayerStats to)
    {
        float yaw = 180f;
        if (from != null)
        {
            PlayerController old = from.GetComponent<PlayerController>();
            if (old != null)
            {
                yaw = old.Yaw;
                old.enabled = false; // não move o herói antigo no resto do frame
                Destroy(old);
            }
        }
        if (to == null) { ActiveController = null; return; }
        PlayerController pc = to.GetComponent<PlayerController>();
        if (pc == null) pc = to.gameObject.AddComponent<PlayerController>();
        pc.SetStats(to);
        pc.Yaw = yaw;
        pc.EnsurePivot();
        pc.AttachCamera();
        ActiveController = pc;
    }

    // ---------- morte / revive / fim de jogo ----------

    public void OnPlayerDied(PlayerStats p)
    {
        if (p == null) return;
        // Visual de queda (o HTML gira o modelo -90°).
        Vector3 e = p.transform.rotation.eulerAngles;
        p.transform.rotation = Quaternion.Euler(-90f, e.y, 0f);
        UiBridge.Toast(p.Data != null ? p.Data.name + " caiu!" : "Herói caiu!");
        if (p != ActivePlayer)
        {
            UiBridge.OnPartyChanged();
            return;
        }
        // v24: troca para o proximo vivo desbloqueado NA BASE; se nao
        // houver nenhum, o proprio heroi renasce na base com 50% HP.
        for (int k = 1; k <= Party.Count; k++)
        {
            int i = (ActiveIndex + k) % Party.Count;
            if (Party[i] != null && !Party[i].Dead && !Party[i].Locked) { SwitchTo(i); return; }
        }
        p.Revive(0.5f);
        ParkAtBase(p);
        if (ActiveController != null) ActiveController.SnapCameraBehind();
        UiBridge.Toast("✨ " + p.Data.name + " renasceu na base com 50% do HP");
        UiBridge.OnPartyChanged();
    }

    public bool ReviveAlly(PlayerStats stats, float pct)
    {
        if (stats == null || !stats.Dead || stats.Locked) return false;
        stats.Revive(pct);
        if (stats != ActivePlayer) ParkAtBase(stats); // v24: revive na base
        UiBridge.OnPartyChanged();
        return true;
    }

    public int ReviveAllies(float pct)
    {
        int n = 0;
        if (Party != null)
            foreach (PlayerStats p in Party)
                if (p != null && p.Dead && !p.Locked) { p.Revive(pct); if (p != ActivePlayer) ParkAtBase(p); n++; }
        if (n > 0) UiBridge.OnPartyChanged();
        return n;
    }

    // Reviver clicando no aliado caído na lista: só dentro da Vila, 150 ouro, 50% HP.
    public bool ReviveAtTavern(int index)
    {
        if (Party == null || index < 0 || index >= Party.Count) return false;
        PlayerStats p = Party[index];
        if (p == null || !p.Dead || p.Locked) return false;
        if (ActivePlayer == null || !IsInSafeZone(ActivePlayer.transform.position))
        {
            UiBridge.Toast("Para reviver, vá até a Vila (segura) — ou compre a Poção de Ressurreição na loja (L)");
            return false;
        }
        GameRules rules = GameData.LoadRules();
        int cost = rules != null && rules.revive != null ? rules.revive.tavernCost : 150;
        float pct = rules != null && rules.revive != null ? rules.revive.tavernPct : 0.5f;
        if (!SpendGold(cost))
        {
            UiBridge.Toast("Ouro insuficiente — reviver custa " + cost + " ouro");
            return false;
        }
        p.Revive(pct);
        ParkAtBase(p); // v24: revivido espera na base
        UiBridge.Toast("✨ " + p.Data.name + " revivido com 50% do HP!");
        UiBridge.OnPartyChanged();
        return true;
    }

    public void GameOver()
    {
        IsGameOver = true;
        if (ActiveController != null) ActiveController.ReleaseCursor();
        UiBridge.ShowGameOver(Kills);
        Debug.Log($"Fim de jogo. Você derrotou {Kills} inimigos. Aperte R para reiniciar.");
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        if (paused && ActiveController != null) ActiveController.ReleaseCursor();
        UiBridge.SetPausedUI(paused);
    }

    // ---------- reinício (sem recarregar a cena) ----------

    public void RestartGame()
    {
        if (Spawner != null) Spawner.KillAll(false);
        if (Combat != null) Combat.ClearAll();
        Pickup.ClearAll();
        if (Bosses != null) Bosses.ResetAll();
        if (WaveSystem.Instance != null) WaveSystem.Instance.ResetAll();
        PowerShop.ResetOwned();
        if (Inventory != null) Inventory.ResetInventory();

        if (Levels != null) Levels.ResetAll();
        Gold = 0;
        Kills = 0;
        CastleKills = 0;
        CastleReady = false;
        CastleClaimed = false;
        if (Difficulty != null) Difficulty.ApplyMode("facil");
        IsGameOver = false;
        SetPaused(false);
        Time.timeScale = 1f;

        CharactersFile chars = GameData.LoadCharacters();
        int startIndex = 0;
        if (Party != null)
        {
            for (int i = 0; i < Party.Count; i++)
            {
                PlayerStats p = Party[i];
                if (p == null) continue;
                p.ResetSkills();
                p.BonusHp = 0; // bônus da loja zeram no restart (HTML: def.hp = baseHp)
                p.BonusMp = 0;
                p.ResetToLevel(1);
                p.Locked = p.Data != null && Levels != null && Levels.Level < p.Data.unlockLevel;
                p.transform.position = StartPos(p.Data);
                p.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                p.gameObject.SetActive(true);
                SetHeroVisible(p, true);
                if (chars != null && p.Data != null && p.Data.id == chars.startCharacter) startIndex = i;
            }
        }
        ActiveIndex = startIndex;
        TransferController(null, ActivePlayer);
        UpdatePlayerTags();

        if (Spawner != null)
        {
            Spawner.SpawnFixedSpots();
            Spawner.SpawnCastleKnights();
            Spawner.InitialRandom(12);
        }
        if (Bosses != null) Bosses.SpawnAllBosses();
        if (WaveSystem.Instance != null) WaveSystem.Instance.EnsureWave("vila");
        UiBridge.OnRestart();
        UiBridge.Toast("↻ Nova partida! Nível 1, na Taverna com o Francisco");
    }

    // ---------- mundo / castelo ----------

    public bool IsInSafeZone(Vector3 pos)
    {
        return new Vector2(pos.x, pos.z).magnitude < SafeRadius;
    }

    public bool IsNearTavern(Vector3 pos)
    {
        return Vector2.Distance(new Vector2(pos.x, pos.z), TavernPos) < 10f;
    }

    public void OnEnemyKilled(EnemyAI enemy)
    {
        if (enemy == null) return;
        Kills++;
        MonstersFile mf = GameData.LoadMonsters();
        string type = enemy.Data != null ? enemy.Data.type : "";
        int goldDrop = 0;
        BuildStats bs = BuildItems.Stats();
        if (mf != null)
        {
            GainXP(Mathf.RoundToInt(mf.XpFor(type) * Mathf.Max(1, enemy.HpTier) * (1f + bs.Xp)));
            goldDrop = Mathf.RoundToInt(mf.GoldFor(type) * Mathf.Max(1, enemy.HpTier) * (1f + bs.Gold));
        }
        if (Spawner != null) Spawner.RemoveEnemy(enemy);

        // Recompensa do castelo: 10 monstros dentro do retângulo do castelo.
        if (enemy.transform.position.x > -16f && enemy.transform.position.x < 16f &&
            enemy.transform.position.z > -74f && enemy.transform.position.z < -50f)
            OnEnemyKilledInCastle();

        // Drops (HTML): boss 2 corações + 2 manas; golem 1 coração;
        // cavaleiro coração + mana; resto 30% coração / 25% mana.
        Vector3 p = enemy.transform.position;
        if (goldDrop > 0) Pickup.SpawnGold(goldDrop, p);
        // Drops de itens de build/raridade + progresso da onda do mapa.
        BuildItems.RollKillDrop(enemy);
        if (WaveSystem.Instance != null) WaveSystem.Instance.OnKill(enemy);
        if (enemy.IsBoss && string.IsNullOrEmpty(enemy.WaveTag))
        {
            if (Bosses != null) Bosses.OnBossDied(enemy);
        }
        else if (type == "golem") Pickup.Spawn("heart", p);
        else if (type == "knight")
        {
            Pickup.Spawn("heart", p + new Vector3(-0.8f, 0f, 0f));
            Pickup.Spawn("mana", p + new Vector3(0.8f, 0f, 0f));
        }
        else
        {
            float r = Random.value;
            if (r < 0.3f) Pickup.Spawn("heart", p);
            else if (r < 0.55f) Pickup.Spawn("mana", p);
        }
    }

    public void OnEnemyKilledInCastle()
    {
        CastleKills++;
        if (CastleKills >= CastleNeedKills && !CastleReady)
        {
            CastleReady = true;
            UiBridge.Toast("🏰 O Baú do Castelo está aberto! Vá até ele!");
        }
    }

    public bool ClaimCastleChest()
    {
        if (CastleClaimed || !CastleReady) return false;
        CastleClaimed = true;
        GameRules rules = GameData.LoadRules();
        int gold = rules != null && rules.castleReward != null ? rules.castleReward.rewardGold : 1000;
        int xp = rules != null && rules.castleReward != null ? rules.castleReward.rewardXp : 300;
        AddGold(gold);
        GainXP(xp);
        if (Party != null)
            foreach (PlayerStats p in Party)
                if (p != null && !p.Dead) { p.HealFull(); p.RestoreManaFull(); }
        UiBridge.Toast("🏆 Recompensa do Castelo! +" + gold + " ouro, +" + xp + " XP, vida e mana cheias!");
        return true;
    }

    public PlayerStats GetPlayerById(string id)
    {
        if (Party == null) return null;
        foreach (PlayerStats p in Party)
            if (p != null && p.Data != null && p.Data.id == id) return p;
        return null;
    }

    public void CheckUnlocks()
    {
        if (Party == null || Levels == null) return;
        bool changed = false;
        foreach (PlayerStats p in Party)
        {
            if (p == null || p.Data == null || !p.Locked) continue;
            if (Levels.Level >= p.Data.unlockLevel)
            {
                p.Locked = false;
                changed = true;
                UiBridge.Toast("🔓 Novo personagem liberado: " + p.Data.name + " (tecla C)");
            }
        }
        if (changed) UiBridge.OnPartyChanged();
    }
}
