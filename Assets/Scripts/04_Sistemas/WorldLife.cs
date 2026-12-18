using System.Collections.Generic;
using UnityEngine;

// Vida do mundo, num sistema so, separado do resto:
//  - ciclo dia/noite (sol gira, ceu e neblina mudam de cor)
//  - aldeoes passeando pela praca
//  - borboletas voando perto da fonte
//  - armas no chao para pegar andando por cima
//  - baus com itens: chegue perto e aperte H para abrir
// Cria-se sozinho ao entrar na cena; nao precisa montar nada no editor.
public class WorldLife : MonoBehaviour
{
    public static WorldLife Instance;
    readonly List<Transform> _motes = new List<Transform>();
    readonly List<Vector3> _moteBase = new List<Vector3>();
    public void SetTimeOfDay(bool day) { _dayT = day ? 0.32f : 0.82f; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<WorldLife>() == null)
            new GameObject("WorldLife").AddComponent<WorldLife>();
    }

    class Villager { public Transform T; public Vector3 Target; public float Speed; public float Phase; }
    class Cloud { public Transform T; public float Speed; public float HomeX; }
    class Loot { public Transform T; public string Item; public bool Chest; public bool Opened; public string[] Contents; public int Gold; }

    readonly List<Villager> _villagers = new List<Villager>();
    readonly List<Transform> _butterflies = new List<Transform>();
    readonly List<Loot> _loot = new List<Loot>();
    Light _sun;
    float _dayT = 0.32f; // comeca de manha
    const float DaySeconds = 300f; // 5 min por dia inteiro
    bool _hintShown;
    bool _chestPromptShown; // prompt do bau e nosso: so limpamos o nosso
    readonly List<Cloud> _clouds = new List<Cloud>();
    Material _cloudMat;

    static Material Mat(Color c) => CombatSystem.FxMaterial(c);

    static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color c, Transform parent)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().material = Mat(c);
        Collider col = g.GetComponent<Collider>();
        if (col != null) Destroy(col);
        return g;
    }

    void Awake() { Instance = this; }

    void Start()
    {
        GameObject sunGo = GameObject.Find("Directional Light");
        if (sunGo != null) _sun = sunGo.GetComponent<Light>();
        ApplyQuality();
        AttachLampLights();
        SpawnVillagers();
        SpawnButterflies();
        SpawnLoot();
        SpawnClouds();
        SpawnFountainSparkles();
    }

    // Qualidade/graficos em runtime: vale tambem para cena antiga, sem
    // precisar rodar o Montar Tudo de novo. (URP ignora parte disso.)
    void ApplyQuality()
    {
        QualitySettings.shadowDistance = 120f;
        QualitySettings.antiAliasing = 4;
        QualitySettings.pixelLightCount = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 300f;
    }

    // Luz pontual nas lampadas que o Montar Tudo ja colocou (max 8,
    // sem sombra: barato). Se a cena ja tiver luz nelas, nao duplica.
    void AttachLampLights()
    {
        int added = 0;
        foreach (Transform tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (added >= 8) break;
            if (tr.name != "Lampada" || tr.GetComponent<Light>() != null) continue;
            Light l = tr.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.38f);
            l.intensity = 0.9f;
            l.range = 10f;
            l.shadows = LightShadows.None;
            added++;
        }
    }

    // Nuvens achatadas derivando sobre a Vila e cada ilha (sem collider).
    void SpawnClouds()
    {
        _cloudMat = Mat(new Color(0.96f, 0.97f, 1f));
        System.Random rng = new System.Random(42);
        CloudCluster(Vector3.zero, 10, rng);
        foreach (IslandDef d in Islands.All) CloudCluster(d.center, 3, rng);
    }

    void CloudCluster(Vector3 center, int count, System.Random rng)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = center + new Vector3(
                (float)(rng.NextDouble() * 220.0 - 110.0),
                40f + (float)rng.NextDouble() * 16f,
                (float)(rng.NextDouble() * 220.0 - 110.0));
            GameObject cloud = new GameObject("Nuvem");
            cloud.transform.SetParent(transform, false);
            cloud.transform.position = pos;
            int puffs = 3 + rng.Next(3);
            for (int j = 0; j < puffs; j++)
            {
                float s = 5f + (float)rng.NextDouble() * 6f;
                Vector3 puffPos = pos + new Vector3(j * 4.5f - puffs * 2.2f,
                    (float)rng.NextDouble() * 1.6f, (float)(rng.NextDouble() * 4.0 - 2.0));
                GameObject puff = Prim(PrimitiveType.Sphere, "Nuvem parte", puffPos,
                    new Vector3(s, s * 0.38f, s * 0.7f), Color.white, cloud.transform);
                puff.GetComponent<Renderer>().material = _cloudMat;
                puff.transform.localPosition = puffPos - pos;
            }
            _clouds.Add(new Cloud
            {
                T = cloud.transform,
                Speed = 1.1f + (float)rng.NextDouble() * 1.2f,
                HomeX = center.x
            });
        }
    }

    // Brilhos subindo ao redor da fonte (reusa a animacao dos motes).
    void SpawnFountainSparkles()
    {
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            float r = 1.2f + (i % 3) * 0.7f;
            Vector3 mp = new Vector3(Mathf.Cos(a) * r, 1.6f + (i % 4) * 0.55f, Mathf.Sin(a) * r);
            GameObject mote = Prim(PrimitiveType.Sphere, "Brilho da fonte", mp,
                Vector3.one * 0.17f, new Color(0.62f, 0.86f, 1f), transform);
            _motes.Add(mote.transform);
            _moteBase.Add(mp);
        }
    }

    void SpawnVillagers()
    {
        Color[] clothes =
        {
            new Color(0.75f, 0.35f, 0.3f), new Color(0.3f, 0.5f, 0.8f),
            new Color(0.35f, 0.65f, 0.35f), new Color(0.85f, 0.65f, 0.25f),
            new Color(0.6f, 0.4f, 0.75f), new Color(0.85f, 0.55f, 0.65f)
        };
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * Mathf.PI * 2f;
            Vector3 p = new Vector3(Mathf.Cos(a) * 13f, 0f, Mathf.Sin(a) * 13f);
            GameObject v = new GameObject("Aldeao " + (i + 1));
            v.transform.position = p;
            Prim(PrimitiveType.Capsule, "Corpo", p + new Vector3(0f, 0.85f, 0f),
                new Vector3(0.62f, 0.85f, 0.62f), clothes[i], v.transform);
            Prim(PrimitiveType.Sphere, "Cabeca", p + new Vector3(0f, 1.85f, 0f),
                Vector3.one * 0.48f, new Color(0.92f, 0.76f, 0.6f), v.transform);
            _villagers.Add(new Villager
            {
                T = v.transform,
                Target = p,
                Speed = Random.Range(1.1f, 1.7f),
                Phase = Random.Range(0f, 6f)
            });
        }
    }

    void SpawnButterflies()
    {
        Color[] colors =
        {
            new Color(1f, 0.55f, 0.2f), new Color(0.6f, 0.4f, 1f),
            new Color(0.3f, 0.8f, 1f), new Color(1f, 0.4f, 0.6f)
        };
        for (int i = 0; i < 12; i++)
        {
            GameObject b = Prim(PrimitiveType.Sphere, "Borboleta",
                new Vector3(Random.Range(-18f, 18f), 1.4f, Random.Range(-18f, 18f)),
                new Vector3(0.34f, 0.1f, 0.24f), colors[i % colors.Length], transform);
            _butterflies.Add(b.transform);
        }
    }

    void WeaponOnGround(string item, Vector3 pos, Color blade)
    {
        GameObject root = new GameObject(item + " (no chao)");
        root.transform.position = pos + new Vector3(0f, 0.55f, 0f);
        bool staff = item.Contains("Cajado");
        Prim(PrimitiveType.Cylinder, "Cabo", root.transform.position,
            new Vector3(0.09f, staff ? 0.85f : 0.3f, 0.09f),
            new Color(0.42f, 0.28f, 0.14f), root.transform);
        if (staff)
            Prim(PrimitiveType.Sphere, "Cristal", root.transform.position + new Vector3(0f, 0.95f, 0f),
                Vector3.one * 0.34f, blade, root.transform);
        else
            Prim(PrimitiveType.Cube, "Lamina", root.transform.position + new Vector3(0f, 0.75f, 0f),
                new Vector3(0.1f, 1.15f, 0.24f), blade, root.transform);
        root.transform.rotation = Quaternion.Euler(0f, 0f, 24f);
        _loot.Add(new Loot { T = root.transform, Item = item });
    }

    void Chest(Vector3 pos, int gold, params string[] contents)
    {
        GameObject root = new GameObject("Bau");
        root.transform.position = pos;
        Prim(PrimitiveType.Cube, "Caixa", pos + new Vector3(0f, 0.45f, 0f),
            new Vector3(1.5f, 0.9f, 1f), new Color(0.5f, 0.32f, 0.16f), root.transform);
        Prim(PrimitiveType.Cube, "Tampa", pos + new Vector3(0f, 1f, 0f),
            new Vector3(1.6f, 0.28f, 1.1f), new Color(0.62f, 0.4f, 0.2f), root.transform);
        Prim(PrimitiveType.Cube, "Fecho", pos + new Vector3(0f, 0.85f, 0.56f),
            new Vector3(0.3f, 0.4f, 0.1f), new Color(0.95f, 0.78f, 0.25f), root.transform);
        _loot.Add(new Loot { T = root.transform, Chest = true, Gold = gold, Contents = contents });
    }

    void SpawnLoot()
    {
        WeaponOnGround("Espada de Aco", new Vector3(7f, 0f, 7f), new Color(0.8f, 0.85f, 0.9f));
        WeaponOnGround("Cajado Arcano", new Vector3(-7f, 0f, -7f), new Color(0.55f, 0.35f, 1f));
        WeaponOnGround("Arco de Caca", new Vector3(16f, 0f, -12f), new Color(0.5f, 0.35f, 0.18f));
        Chest(new Vector3(11f, 0f, 11f), 120, "Pocao de Vida", "Amuleto de Sorte");
        Chest(new Vector3(-18f, 0f, 16f), 200, "Botas de Couro", "Pocao de Mana");
        Chest(new Vector3(24f, 0f, 4f), 350, "Calcas de Couro", "Pocao de Vida");
        Chest(new Vector3(0f, 0f, -54f), 600, "Espada Real", "Pocao de Vida", "Pocao de Mana");
        Chest(new Vector3(50f, 0f, 24f), 450, "Cajado do Lago", "Amuleto de Sorte");
        // Baús secretos das novas áreas (item raro+ garantido via entrada id|raridade).
        foreach (IslandDef d in Islands.All)
        {
            Chest(d.center + new Vector3(-20f, 0f, 18f), 500, BuildItems.Encode(BuildItems.RandomBuildId(), 2), "Pocao de Vida");
            Chest(d.center + new Vector3(22f, 0f, -6f), 800, BuildItems.Encode(BuildItems.RandomBuildId(), 3), "Pocao de Mana");
            // Partículas ambientes flutuantes na cor da área.
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Vector3 mp = d.center + new Vector3(Mathf.Cos(a) * 18f, 2.2f, Mathf.Sin(a) * 18f);
                GameObject mote = Prim(PrimitiveType.Sphere, "Particula ambiente", mp,
                    Vector3.one * 0.28f, d.color, transform);
                _motes.Add(mote.transform);
                _moteBase.Add(mp);
            }
        }
    }

    void Update()
    {
        UpdateDay();
        UpdateVillagers();
        UpdateButterflies();
        for (int i = 0; i < _motes.Count; i++)
            if (_motes[i] != null)
                _motes[i].position = _moteBase[i] + new Vector3(
                    Mathf.Sin(Time.time * 0.8f + i) * 1.6f,
                    Mathf.Sin(Time.time * 1.7f + i * 2f) * 0.7f,
                    Mathf.Cos(Time.time * 0.6f + i) * 1.6f);
        foreach (Cloud cloud in _clouds)
        {
            if (cloud.T == null) continue;
            Vector3 cp = cloud.T.position;
            cp.x += cloud.Speed * Time.deltaTime;
            if (cp.x > cloud.HomeX + 130f) cp.x = cloud.HomeX - 130f;
            cloud.T.position = cp;
        }
        UpdateLoot();
    }

    void UpdateDay()
    {
        _dayT = (_dayT + Time.deltaTime / DaySeconds) % 1f;
        float sunAngle = _dayT * 360f - 90f;
        float daylight = Mathf.Clamp01(Mathf.Sin(_dayT * Mathf.PI * 2f) * 1.6f + 0.25f);
        if (_sun != null)
        {
            _sun.transform.rotation = Quaternion.Euler(sunAngle, -30f, 0f);
            _sun.intensity = Mathf.Lerp(0.08f, 0.85f, daylight);
            _sun.color = Color.Lerp(new Color(0.55f, 0.65f, 0.95f), new Color(1f, 0.93f, 0.8f), daylight);
        }
        Color sky = Color.Lerp(new Color(0.05f, 0.08f, 0.2f), new Color(0.35f, 0.6f, 0.9f), daylight);
        if (Camera.main != null) Camera.main.backgroundColor = sky;
        RenderSettings.fogColor = Color.Lerp(new Color(0.08f, 0.1f, 0.22f), new Color(0.55f, 0.7f, 0.88f), daylight);
        RenderSettings.ambientLight = Color.Lerp(new Color(0.18f, 0.22f, 0.36f), new Color(0.4f, 0.42f, 0.48f), daylight);
        if (_cloudMat != null)
            _cloudMat.color = Color.Lerp(new Color(0.16f, 0.2f, 0.34f), new Color(0.96f, 0.97f, 1f), daylight);
    }

    void UpdateVillagers()
    {
        foreach (Villager v in _villagers)
        {
            Vector3 p = v.T.position;
            Vector3 d = v.Target - p;
            d.y = 0f;
            if (d.magnitude < 0.6f)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float r = Random.Range(9f, 24f);
                v.Target = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                continue;
            }
            Vector3 step = d.normalized * v.Speed * Time.deltaTime;
            float bob = Mathf.Abs(Mathf.Sin(Time.time * 6f + v.Phase)) * 0.07f;
            v.T.position = new Vector3(p.x + step.x, bob, p.z + step.z);
            v.T.rotation = Quaternion.Slerp(v.T.rotation,
                Quaternion.LookRotation(d.normalized), Time.deltaTime * 5f);
        }
    }

    void UpdateButterflies()
    {
        for (int i = 0; i < _butterflies.Count; i++)
        {
            Transform b = _butterflies[i];
            float t = Time.time * 0.7f + i * 1.7f;
            Vector3 center = new Vector3(Mathf.Sin(i * 2.3f) * 13f, 0f, Mathf.Cos(i * 1.9f) * 13f);
            b.position = center + new Vector3(
                Mathf.Sin(t) * 3.2f,
                1.3f + Mathf.Sin(Time.time * 3f + i) * 0.45f,
                Mathf.Cos(t * 1.3f) * 3.2f);
            b.rotation = Quaternion.Euler(0f, t * 57f, Mathf.Sin(Time.time * 14f + i) * 35f);
        }
    }

    void UpdateLoot()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.ActivePlayer == null || gm.Inventory == null)
        {
            if (_chestPromptShown && !IslandSystem.PromptActive && UIManager.Instance != null)
                UIManager.SetPrompt("");
            _chestPromptShown = false;
            return;
        }
        Vector3 player = gm.ActivePlayer.transform.position;
        bool chestNear = false;

        for (int i = _loot.Count - 1; i >= 0; i--)
        {
            Loot loot = _loot[i];
            if (loot.T == null) { _loot.RemoveAt(i); continue; }
            float dist = Vector3.Distance(player, loot.T.position);

            if (!loot.Chest)
            {
                loot.T.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
                if (dist < 1.8f)
                {
                    if (gm.Inventory.AddItem(loot.Item))
                    {
                        UiBridge.Toast(loot.Item + " guardado na mochila (Tab)");
                        Destroy(loot.T.gameObject);
                        _loot.RemoveAt(i);
                    }
                    else UiBridge.Toast("Mochila cheia");
                }
                continue;
            }

            if (loot.Opened || dist > 3f) continue;
            chestNear = true;
            if (!_hintShown)
            {
                _hintShown = true;
                UiBridge.Toast("Baú! Aperte H para abrir");
            }
            if (!GameInput.KeyDown(UnityEngine.InputSystem.Key.H)) continue;

            loot.Opened = true;
            chestNear = false;
            Transform lid = loot.T.Find("Tampa");
            if (lid != null) lid.localRotation = Quaternion.Euler(-55f, 0f, 0f);
            if (loot.Gold > 0) gm.AddGold(loot.Gold);
            List<string> got = new List<string>();
            if (loot.Gold > 0) got.Add("+" + loot.Gold + " de ouro");
            foreach (string item in loot.Contents)
                got.Add(gm.Inventory.AddItem(item) ? item : item + " (mochila cheia)");
            UiBridge.Toast("Baú aberto: " + string.Join(", ", got));
        }

        // Prompt do bau: prioridade menor que a do portal. Se o portal
        // esta mostrando o dele, nao mexemos no texto (ele limpa o dele
        // ao sair, e o nosso volta no frame seguinte se ainda der).
        if (IslandSystem.PromptActive) _chestPromptShown = false;
        else if (chestNear)
        {
            _chestPromptShown = true;
            if (UIManager.Instance != null) UIManager.SetPrompt("H — Abrir baú");
        }
        else if (_chestPromptShown)
        {
            _chestPromptShown = false;
            if (UIManager.Instance != null) UIManager.SetPrompt("");
        }
    }
}
