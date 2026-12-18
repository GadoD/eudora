using System.Collections.Generic;
using UnityEngine;

// Ilhas com teleporte (paridade com o navegador v16-v18):
// ❄ Ilha do Gelo (250,0), 🌋 Ilha do Vulcão (-250,0), 🌑 Ilha Sombria (0,250).
// As estruturas são montadas pelo MapBuilderEditor (Montar Tudo) chamando
// IslandBuilder; se a cena for antiga e não tiver as ilhas, este sistema
// monta tudo em runtime na entrada — ninguém fica sem ilha.
// Portais brilhantes ao redor da fonte levam para as ilhas; cada ilha tem
// portal de volta. O grupo inteiro teleporta junto. Menu: tecla T ou M.
public class IslandDef
{
    public string id, name, desc;
    public Vector3 center;
    public float radius = 44f;
    public Color color, ground;
    public string[] types;
    public int tier;
}

public static class Islands
{
    public static readonly IslandDef[] All =
    {
        new IslandDef { id = "gelo", name = "❄ Ilha do Gelo", center = new Vector3(250f, 0f, 0f),
            color = new Color(0.62f, 0.85f, 1f), ground = new Color(0.85f, 0.92f, 0.98f),
            types = new[] { "lobo", "golemgelo", "morcego", "esqueleto" }, tier = 2,
            desc = "Casas de gelo, cristais e pinheiros nevados. Monstros tier 2." },
        new IslandDef { id = "vulcao", name = "🌋 Ilha do Vulcão", center = new Vector3(-250f, 0f, 0f),
            color = new Color(1f, 0.42f, 0.16f), ground = new Color(0.32f, 0.22f, 0.2f),
            types = new[] { "orc", "golem", "troll", "bruxa" }, tier = 3,
            desc = "Lava, obsidiana e ruínas queimadas. Monstros tier 3, drops melhores." },
        new IslandDef { id = "sombria", name = "🌑 Ilha Sombria", center = new Vector3(0f, 0f, 250f),
            color = new Color(0.69f, 0.24f, 1f), ground = new Color(0.25f, 0.18f, 0.33f),
            types = new[] { "esqueleto", "bruxa", "aranha", "knight" }, tier = 3,
            desc = "Ruínas, árvores mortas e cristais roxos. Monstros tier 3." },
        new IslandDef { id = "floresta", name = "🌳 Floresta Encantada", center = new Vector3(250f, 0f, 250f),
            color = new Color(0.2f, 0.85f, 0.4f), ground = new Color(0.28f, 0.5f, 0.26f),
            types = new[] { "lobo", "javali", "serpente", "aranha", "bruxa" }, tier = 2,
            desc = "Árvores gigantes, flores luminosas e cogumelos. Monstros tier 2." },
        new IslandDef { id = "deserto", name = "🏜 Deserto das Ruínas", center = new Vector3(-250f, 0f, 250f),
            color = new Color(1f, 0.78f, 0.3f), ground = new Color(0.82f, 0.68f, 0.42f),
            types = new[] { "esqueleto", "serpente", "minotauro", "goblin" }, tier = 3,
            desc = "Pirâmide, obeliscos e ruínas de areia. Monstros tier 3." },
        new IslandDef { id = "cristal", name = "💎 Caverna de Cristal", center = new Vector3(250f, 0f, -250f),
            color = new Color(0.35f, 0.95f, 0.95f), ground = new Color(0.3f, 0.42f, 0.55f),
            types = new[] { "golem", "golemgelo", "morcego", "necromante" }, tier = 3,
            desc = "Cristais gigantes e lago brilhante. Monstros tier 3." },
        new IslandDef { id = "cemiterio", name = "⚰ Cemitério Antigo", center = new Vector3(-250f, 0f, -250f),
            color = new Color(0.6f, 0.9f, 0.6f), ground = new Color(0.3f, 0.34f, 0.3f),
            types = new[] { "esqueleto", "vampiro", "necromante", "bruxa", "morcego" }, tier = 4,
            desc = "Lápides, mausoléu e névoa verde. Monstros tier 4, os mais fortes." },
    };

    public static IslandDef Get(string id)
    {
        foreach (IslandDef d in All) if (d.id == id) return d;
        return null;
    }

    public static string MapName(string id)
    {
        if (id == "vila") return "🏠 Vila";
        IslandDef d = Get(id);
        return d != null ? d.name : id;
    }

    public static Vector3 SpawnPoint(string mapId)
    {
        if (mapId == "vila") return new Vector3(0f, 0.1f, 10f);
        IslandDef d = Get(mapId);
        return d != null ? d.center + new Vector3(0f, 0.1f, 16f) : new Vector3(0f, 0.1f, 10f);
    }

    // Em qual mapa um ponto está (vila = perto da origem).
    public static string MapIdAt(Vector3 pos)
    {
        foreach (IslandDef d in All)
        {
            Vector3 flat = pos - d.center; flat.y = 0f;
            if (flat.magnitude <= d.radius + 16f) return d.id;
        }
        return "vila";
    }

    // Limite de movimento: raio da ilha atual ou o limite do mundo da Vila.
    public static Vector3 ClampToArea(Vector3 pos)
    {
        string map = MapIdAt(pos);
        if (map != "vila")
        {
            IslandDef d = Get(map);
            Vector3 flat = pos - d.center; flat.y = 0f;
            float max = d.radius + 2f;
            if (flat.magnitude > max)
            {
                flat = flat.normalized * max;
                return new Vector3(d.center.x + flat.x, pos.y, d.center.z + flat.z);
            }
            return pos;
        }
        Vector2 f = new Vector2(pos.x, pos.z);
        if (f.magnitude > 76f)
        {
            f = f.normalized * 76f;
            return new Vector3(f.x, pos.y, f.y);
        }
        return pos;
    }
}

// Construtor de primitivas das ilhas (usado pelo editor e pelo runtime).
public static class IslandBuilder
{
    // Montar Tudo roda em edit mode: Destroy() e proibido la.
    // Em Play usa Destroy, no editor usa DestroyImmediate.
    public static void SafeDestroy(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Object.Destroy(o);
        else Object.DestroyImmediate(o);
    }
    public static Material Mat(Color c)
    {
        Shader s = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (s == null) s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
        return new Material(s) { color = c };
    }

    // Material com emissao suave (cristais, lava, janelas acesas).
    // Se o shader nao tiver _EmissionColor, fica so a cor base.
    public static Material MatGlow(Color c, float intensity = 0.55f)
    {
        Material m = Mat(c);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b, 1f) * intensity);
        }
        return m;
    }

    public static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color c, Transform parent, bool collider = true)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        if (!collider)
        {
            Collider col = g.GetComponent<Collider>();
            if (col != null) SafeDestroy(col);
        }
        return g;
    }

    // Disco achatado SEM domo invisível: troca o CapsuleCollider do
    // cilindro primitivo por uma caixa fina (mesmo fix da praça).
    public static GameObject Disc(string name, Vector3 pos, float radius, float height, Color c, Transform parent)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        Collider capsule = g.GetComponent<Collider>();
        if (capsule != null) SafeDestroy(capsule);
        BoxCollider box = g.AddComponent<BoxCollider>();
        box.size = new Vector3(0.72f, 2f, 0.72f);
        return g;
    }

    public static GameObject Cone(string name, Vector3 pos, float radius, float height, Color c, Transform parent)
    {
        int seg = 10;
        Mesh mesh = new Mesh();
        Vector3[] v = new Vector3[seg + 2];
        v[0] = new Vector3(0f, height, 0f);
        for (int i = 0; i < seg; i++)
        {
            float a = i / (float)seg * Mathf.PI * 2f;
            v[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
        }
        v[seg + 1] = Vector3.zero;
        int[] t = new int[seg * 6];
        for (int i = 0; i < seg; i++)
        {
            int a = 1 + i, b = 1 + (i + 1) % seg;
            t[i * 6 + 0] = 0; t[i * 6 + 1] = b; t[i * 6 + 2] = a;
            t[i * 6 + 3] = seg + 1; t[i * 6 + 4] = a; t[i * 6 + 5] = b;
        }
        mesh.vertices = v;
        mesh.triangles = t;
        mesh.RecalculateNormals();
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = Mat(c);
        return g;
    }

    static void House(Vector3 pos, float rotY, Color wall, Color roof, Transform parent)
    {
        GameObject h = new GameObject("Casa");
        h.transform.SetParent(parent, false);
        h.transform.position = pos;
        h.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        Prim(PrimitiveType.Cube, "Paredes", pos + new Vector3(0f, 2f, 0f), new Vector3(6f, 4f, 5f), wall, h.transform)
            .transform.localPosition = new Vector3(0f, 2f, 0f);
        Cone("Telhado", pos + new Vector3(0f, 4f, 0f), 4.4f, 2.4f, roof, h.transform)
            .transform.localPosition = new Vector3(0f, 4f, 0f);
        Prim(PrimitiveType.Cube, "Porta", pos, new Vector3(1.3f, 2.2f, 0.2f),
            new Color(0.3f, 0.17f, 0.09f), h.transform).transform.localPosition = new Vector3(0f, 1.1f, 2.6f);
        GameObject window = Prim(PrimitiveType.Cube, "Janela", pos, new Vector3(1.2f, 1.1f, 0.16f),
            new Color(1f, 0.8f, 0.4f), h.transform, false);
        window.GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.8f, 0.4f), 0.75f);
        window.transform.localPosition = new Vector3(1.8f, 2.4f, 2.56f);
    }

    static void Crystal(Vector3 pos, float size, Color c, Transform parent)
    {
        GameObject g = Prim(PrimitiveType.Cube, "Cristal", pos + new Vector3(0f, size * 0.7f, 0f),
            new Vector3(size * 0.45f, size * 1.6f, size * 0.45f), c, parent, false);
        g.GetComponent<Renderer>().sharedMaterial = MatGlow(c, 0.6f);
        g.transform.rotation = Quaternion.Euler(12f, Random.Range(0f, 360f), 18f);
    }

    static void Pine(Vector3 pos, Color leaf, Transform parent)
    {
        Prim(PrimitiveType.Cylinder, "Tronco", pos + new Vector3(0f, 1f, 0f),
            new Vector3(0.6f, 1f, 0.6f), new Color(0.4f, 0.26f, 0.14f), parent);
        Cone("Copa", pos + new Vector3(0f, 1.8f, 0f), 1.9f, 3.6f, leaf, parent);
        Cone("Copa2", pos + new Vector3(0f, 3.6f, 0f), 1.3f, 2.6f, leaf, parent);
    }

    static void DeadTree(Vector3 pos, Transform parent)
    {
        Color bark = new Color(0.25f, 0.18f, 0.22f);
        Prim(PrimitiveType.Cylinder, "Tronco morto", pos + new Vector3(0f, 1.6f, 0f),
            new Vector3(0.55f, 1.6f, 0.55f), bark, parent);
        for (int i = 0; i < 3; i++)
        {
            GameObject branch = Prim(PrimitiveType.Cylinder, "Galho",
                pos + new Vector3(0f, 3f + i * 0.5f, 0f), new Vector3(0.22f, 1.1f, 0.22f), bark, parent, false);
            branch.transform.rotation = Quaternion.Euler(50f, i * 120f, 0f);
        }
    }

    // Monta uma ilha inteira e devolve a raiz (nome "Ilha_<id>").
    public static GameObject BuildIsland(IslandDef d, Transform parent)
    {
        GameObject root = new GameObject("Ilha_" + d.id);
        root.transform.SetParent(parent, false);
        Vector3 c = d.center;
        System.Random rng = new System.Random(d.id.GetHashCode());

        // Água ao redor + disco da ilha (topo em y=0).
        GameObject water = Disc("Agua", c + new Vector3(0f, -0.55f, 0f), d.radius + 26f, 0.2f,
            new Color(0.16f, 0.42f, 0.72f), root.transform);
        Collider wc = water.GetComponent<Collider>();
        if (wc != null) SafeDestroy(wc);
        Disc("Chao da ilha", c + new Vector3(0f, -0.25f, 0f), d.radius, 0.5f, d.ground, root.transform);
        Disc("Praca da ilha", c + new Vector3(0f, 0.04f, 8f), 9f, 0.08f,
            Color.Lerp(d.ground, Color.white, 0.25f), root.transform);

        // Estruturas temáticas espalhadas (determinístico por ilha).
        for (int i = 0; i < 26; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 16f + (float)rng.NextDouble() * (d.radius - 20f);
            Vector3 p = c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (Vector3.Distance(p, c + new Vector3(0f, 0f, 16f)) < 8f) continue; // spawn livre
            if (d.id == "gelo")
            {
                if (i % 5 == 0) House(p, (float)rng.NextDouble() * 360f, new Color(0.8f, 0.9f, 0.98f), new Color(0.45f, 0.7f, 0.95f), root.transform);
                else if (i % 3 == 0) Crystal(p, 1.4f + (float)rng.NextDouble(), new Color(0.62f, 0.9f, 1f), root.transform);
                else Pine(p, new Color(0.75f, 0.88f, 0.95f), root.transform);
            }
            else if (d.id == "vulcao")
            {
                if (i % 5 == 0) House(p, (float)rng.NextDouble() * 360f, new Color(0.42f, 0.3f, 0.26f), new Color(0.25f, 0.16f, 0.14f), root.transform);
                else if (i % 3 == 0) Cone("Obsidiana", p, 1.2f, 3.4f, new Color(0.14f, 0.11f, 0.13f), root.transform);
                else if (i % 3 == 1)
                {
                    GameObject lava = Disc("Lava", p + new Vector3(0f, 0.06f, 0f), 3.2f, 0.12f,
                        new Color(1f, 0.38f, 0.08f), root.transform);
                    Collider lc = lava.GetComponent<Collider>();
                    if (lc != null) SafeDestroy(lc);
                    lava.GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.38f, 0.08f), 0.85f);
                }
                else Prim(PrimitiveType.Cube, "Ruina", p + new Vector3(0f, 1.2f, 0f),
                    new Vector3(2.6f, 2.4f, 0.8f), new Color(0.4f, 0.34f, 0.32f), root.transform)
                    .transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 4f);
            }
            else if (d.id == "floresta")
            {
                if (i % 4 == 0) { Pine(p, new Color(0.16f, 0.55f, 0.28f), root.transform);
                    Crystal(p + new Vector3(2f, 0f, 1f), 0.7f, new Color(0.4f, 1f, 0.6f), root.transform); }
                else if (i % 3 == 0) House(p, (float)rng.NextDouble() * 360f, new Color(0.55f, 0.42f, 0.28f), new Color(0.3f, 0.5f, 0.25f), root.transform);
                else if (i % 3 == 1) Prim(PrimitiveType.Sphere, "Cogumelo", p + new Vector3(0f, 0.9f, 0f),
                    new Vector3(1.6f, 0.8f, 1.6f), new Color(0.85f, 0.3f, 0.35f), root.transform, false);
                else Prim(PrimitiveType.Sphere, "Flor luminosa", p + new Vector3(0f, 0.5f, 0f),
                    Vector3.one * 0.55f, new Color(1f, 0.6f, 0.9f), root.transform, false)
                    .GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.6f, 0.9f), 0.8f);
            }
            else if (d.id == "deserto")
            {
                if (i % 5 == 0) Cone("Obelisco", p, 1.1f, 6f, new Color(0.78f, 0.64f, 0.42f), root.transform);
                else if (i % 3 == 0) Prim(PrimitiveType.Cylinder, "Palmeira", p + new Vector3(0f, 2f, 0f),
                    new Vector3(0.45f, 2f, 0.45f), new Color(0.5f, 0.38f, 0.2f), root.transform);
                else if (i % 3 == 1) Prim(PrimitiveType.Cube, "Ruina areia", p + new Vector3(0f, 1.1f, 0f),
                    new Vector3(3f, 2.2f, 0.9f), new Color(0.8f, 0.68f, 0.46f), root.transform)
                    .transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 3f);
                else Prim(PrimitiveType.Sphere, "Duna", p + new Vector3(0f, -0.4f, 0f),
                    new Vector3(5f, 1.4f, 5f), new Color(0.86f, 0.72f, 0.46f), root.transform, false);
            }
            else if (d.id == "cristal")
            {
                if (i % 3 == 0) Crystal(p, 2f + (float)rng.NextDouble() * 1.6f, new Color(0.35f, 0.95f, 0.95f), root.transform);
                else if (i % 3 == 1) Crystal(p, 1.3f, new Color(0.75f, 0.45f, 1f), root.transform);
                else Prim(PrimitiveType.Cube, "Rocha caverna", p + new Vector3(0f, 1.4f, 0f),
                    new Vector3(2.6f, 2.8f, 2.6f), new Color(0.32f, 0.38f, 0.48f), root.transform)
                    .transform.rotation = Quaternion.Euler(8f, (float)rng.NextDouble() * 360f, 8f);
            }
            else if (d.id == "cemiterio")
            {
                if (i % 4 == 0) House(p, (float)rng.NextDouble() * 360f, new Color(0.42f, 0.44f, 0.42f), new Color(0.2f, 0.22f, 0.2f), root.transform);
                else if (i % 3 == 0) DeadTree(p, root.transform);
                else { Prim(PrimitiveType.Cube, "Lapide", p + new Vector3(0f, 0.8f, 0f),
                        new Vector3(0.9f, 1.6f, 0.22f), new Color(0.62f, 0.64f, 0.62f), root.transform)
                        .transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 6f);
                    Prim(PrimitiveType.Cube, "Cruz lapide", p + new Vector3(0f, 1.9f, 0f),
                        new Vector3(0.18f, 0.8f, 0.18f), new Color(0.55f, 0.57f, 0.55f), root.transform, false); }
            }
            else // sombria
            {
                if (i % 5 == 0) House(p, (float)rng.NextDouble() * 360f, new Color(0.36f, 0.3f, 0.44f), new Color(0.22f, 0.14f, 0.34f), root.transform);
                else if (i % 3 == 0) Crystal(p, 1.5f + (float)rng.NextDouble(), new Color(0.69f, 0.24f, 1f), root.transform);
                else if (i % 3 == 1) DeadTree(p, root.transform);
                else Prim(PrimitiveType.Cylinder, "Pilar ruina", p + new Vector3(0f, 1.8f, 0f),
                    new Vector3(1.1f, 1.8f, 1.1f), new Color(0.42f, 0.38f, 0.5f), root.transform);
            }
        }

        // Marco central temático.
        if (d.id == "gelo")
        {
            Prim(PrimitiveType.Cylinder, "Torre de gelo", c + new Vector3(-14f, 5f, -16f),
                new Vector3(6f, 5f, 6f), new Color(0.75f, 0.88f, 0.98f), root.transform);
            Cone("Telhado torre", c + new Vector3(-14f, 10f, -16f), 4.2f, 4f,
                new Color(0.45f, 0.7f, 0.95f), root.transform);
            Crystal(c + new Vector3(10f, 0f, -12f), 3.2f, new Color(0.62f, 0.9f, 1f), root.transform);
        }
        else if (d.id == "vulcao")
        {
            Cone("Vulcao", c + new Vector3(0f, 0f, -24f), 15f, 17f, new Color(0.3f, 0.22f, 0.2f), root.transform);
            GameObject crater = Disc("Cratera", c + new Vector3(0f, 15.6f, -24f), 3.6f, 0.4f, new Color(1f, 0.38f, 0.08f), root.transform);
            Collider cc2 = crater.GetComponent<Collider>();
            if (cc2 != null) SafeDestroy(cc2);
            crater.GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.38f, 0.08f), 0.85f);
        }
        else if (d.id == "floresta")
        {
            Prim(PrimitiveType.Cylinder, "Arvore mae", c + new Vector3(0f, 6f, -18f),
                new Vector3(3.2f, 6f, 3.2f), new Color(0.42f, 0.3f, 0.18f), root.transform);
            Prim(PrimitiveType.Sphere, "Copa mae", c + new Vector3(0f, 14f, -18f),
                Vector3.one * 11f, new Color(0.18f, 0.55f, 0.3f), root.transform, false);
        }
        else if (d.id == "deserto")
        {
            Cone("Piramide", c + new Vector3(0f, 0f, -20f), 16f, 13f, new Color(0.8f, 0.66f, 0.42f), root.transform);
            Crystal(c + new Vector3(0f, 12f, -20f), 1.6f, new Color(1f, 0.85f, 0.3f), root.transform);
        }
        else if (d.id == "cristal")
        {
            Crystal(c + new Vector3(0f, 0f, -18f), 6f, new Color(0.35f, 0.95f, 0.95f), root.transform);
            Crystal(c + new Vector3(-7f, 0f, -14f), 4f, new Color(0.75f, 0.45f, 1f), root.transform);
            Crystal(c + new Vector3(7f, 0f, -14f), 4f, new Color(0.4f, 0.7f, 1f), root.transform);
        }
        else if (d.id == "cemiterio")
        {
            House(c + new Vector3(0f, 0f, -18f), 0f, new Color(0.45f, 0.46f, 0.45f), new Color(0.18f, 0.2f, 0.2f), root.transform);
            Crystal(c + new Vector3(0f, 0f, -12f), 2.2f, new Color(0.5f, 1f, 0.6f), root.transform);
        }
        else
        {
            for (int i = -1; i <= 1; i += 2)
                Prim(PrimitiveType.Cylinder, "Pilar do arco", c + new Vector3(i * 4f, 3f, -16f),
                    new Vector3(1.4f, 3f, 1.4f), new Color(0.42f, 0.38f, 0.5f), root.transform);
            Prim(PrimitiveType.Cube, "Arco sombrio", c + new Vector3(0f, 6.4f, -16f),
                new Vector3(10f, 1.2f, 1.6f), new Color(0.36f, 0.28f, 0.48f), root.transform);
            Crystal(c + new Vector3(0f, 0f, -16f), 2.6f, new Color(0.69f, 0.24f, 1f), root.transform);
        }
        return root;
    }

    // Portal brilhante SEM nenhum collider. O disco antigo era um Disc
    // com BoxCollider solido e a raiz balancava/girava: o collider em
    // movimento empurrava o CharacterController para fora do raio de
    // teleporte e o portal "nao funcionava".
    // Estrutura: raiz parada; "AnelPortal" gira e balanca (16 orbes +
    // membrana), "AnelChao" pulsa no chao, "Particulas" sobe em espiral
    // e o rotulo (filho da raiz) fica parado no centro, so com billboard.
    public static GameObject BuildPortal(string name, Vector3 pos, Color color, Transform parent)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;

        GameObject spin = new GameObject("AnelPortal");
        spin.transform.SetParent(root.transform, false);
        // Anel vertical de 16 orbes grandes (torus aproximado).
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f;
            GameObject orb = Prim(PrimitiveType.Sphere, "Orbe", pos,
                Vector3.one * 0.58f, color, spin.transform, false);
            orb.GetComponent<Renderer>().sharedMaterial = CombatSystem.FxMaterial(color);
            orb.transform.localPosition = new Vector3(Mathf.Cos(a) * 2f, 2.2f + Mathf.Sin(a) * 2f, 0f);
        }
        // Membrana translucida dentro do anel.
        Color mc = color; mc.a = 0.16f;
        GameObject membrane = Prim(PrimitiveType.Cylinder, "Membrana portal", pos,
            new Vector3(3.7f, 0.03f, 3.7f), color, spin.transform, false);
        membrane.GetComponent<Renderer>().sharedMaterial = CombatSystem.FxMaterial(mc);
        membrane.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        membrane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Base no chao: cilindro achatado SEM collider (Prim collider:false,
        // nunca Disc aqui — Disc tem BoxCollider solido de proposito).
        GameObject disc = Prim(PrimitiveType.Cylinder, "Base portal", pos,
            new Vector3(4.8f, 0.06f, 4.8f), color, root.transform, false);
        disc.GetComponent<Renderer>().sharedMaterial = CombatSystem.FxMaterial(color);
        disc.transform.localPosition = new Vector3(0f, 0.06f, 0f);

        // Anel de orbes no chao (pulsa no IslandSystem.Update).
        GameObject ring = new GameObject("AnelChao");
        ring.transform.SetParent(root.transform, false);
        for (int i = 0; i < 20; i++)
        {
            float a = i / 20f * Mathf.PI * 2f;
            GameObject orb = Prim(PrimitiveType.Sphere, "Orbe chao", pos,
                Vector3.one * 0.3f, color, ring.transform, false);
            orb.GetComponent<Renderer>().sharedMaterial = CombatSystem.FxMaterial(color);
            orb.transform.localPosition = new Vector3(Mathf.Cos(a) * 2.85f, 0.14f, Mathf.Sin(a) * 2.85f);
        }

        // Feixe de luz para o ceu (sem collider).
        GameObject beam = Prim(PrimitiveType.Cylinder, "Feixe portal", pos,
            new Vector3(0.7f, 5f, 0.7f), color, root.transform, false);
        Color bc = color; bc.a = 0.3f;
        beam.GetComponent<Renderer>().sharedMaterial = CombatSystem.FxMaterial(bc);
        beam.transform.localPosition = new Vector3(0f, 5f, 0f);

        // Particulas subindo em espiral (animadas no IslandSystem).
        GameObject sparks = new GameObject("Particulas");
        sparks.transform.SetParent(root.transform, false);
        for (int i = 0; i < 10; i++)
        {
            GameObject sp = Prim(PrimitiveType.Sphere, "Particula portal", pos,
                Vector3.one * 0.22f, color, sparks.transform, false);
            sp.GetComponent<Renderer>().sharedMaterial = CombatSystem.FxMaterial(color);
            sp.transform.localPosition = new Vector3(0f, 0.3f + i * 0.44f, 0f);
        }
        return root;
    }
}

public class IslandSystem : MonoBehaviour
{
    public static IslandSystem Instance;
    // true enquanto o prompt "E — Entrar no portal" esta na tela.
    // O GameManager usa isso para nao soltar o poder do slot E, e o
    // WorldLife para nao sobrescrever o prompt com o do bau.
    public static bool PromptActive { get; private set; }

    class Portal
    {
        public Vector3 Pos; public string Dest;
        public Transform T, Spin, Ring, Label;
        public readonly List<Transform> Sparks = new List<Transform>();
        public float Phase;
    }
    readonly List<Portal> _portals = new List<Portal>();
    float _cooldown;
    bool _promptShown; // fomos nos que colocamos o prompt: so limpamos o nosso

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<IslandSystem>() == null)
            new GameObject("IslandSystem").AddComponent<IslandSystem>();
    }

    void Awake() { Instance = this; }

    void Start()
    {
        // Ilhas: usa as da cena (Montar Tudo) ou monta em runtime.
        foreach (IslandDef d in Islands.All)
            if (GameObject.Find("Ilha_" + d.id) == null)
                IslandBuilder.BuildIsland(d, transform);
        // Portais na praça (ao redor da fonte) e de volta em cada ilha.
        AddPortal(new Vector3(9f, 0f, 9f), "gelo");
        AddPortal(new Vector3(-9f, 0f, 9f), "vulcao");
        AddPortal(new Vector3(0f, 0f, -12f), "sombria");
        AddPortal(new Vector3(15f, 0f, -4f), "floresta");
        AddPortal(new Vector3(-15f, 0f, -4f), "deserto");
        AddPortal(new Vector3(13f, 0f, 16f), "cristal");
        AddPortal(new Vector3(-13f, 0f, 16f), "cemiterio");
        foreach (IslandDef d in Islands.All)
            AddPortal(d.center + new Vector3(0f, 0f, 10f), "vila");
    }

    void AddPortal(Vector3 pos, string dest)
    {
        Color c = dest == "vila" ? new Color(0.4f, 0.95f, 0.5f) : Islands.Get(dest).color;
        GameObject go = IslandBuilder.BuildPortal("Portal_" + dest, pos, c, transform);
        // Rotulo grande, filho da raiz parada (nao gira com o anel),
        // com sombra escura atras para ler contra o ceu.
        GameObject label = new GameObject("RotuloPortal");
        label.transform.SetParent(go.transform, false);
        label.transform.localPosition = new Vector3(0f, 5.4f, 0f);
        TextMesh tm = label.AddComponent<TextMesh>();
        tm.text = Islands.MapName(dest);
        tm.fontSize = 64; tm.characterSize = 0.16f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.color = Color.Lerp(c, Color.white, 0.35f);
        GameObject shadow = new GameObject("RotuloSombra");
        shadow.transform.SetParent(label.transform, false);
        shadow.transform.localPosition = new Vector3(0.06f, -0.06f, 0.03f);
        TextMesh sm = shadow.AddComponent<TextMesh>();
        sm.text = tm.text;
        sm.fontSize = 64; sm.characterSize = 0.16f;
        sm.anchor = TextAnchor.MiddleCenter; sm.alignment = TextAlignment.Center;
        sm.color = new Color(0f, 0f, 0f, 0.75f);

        Portal p = new Portal
        {
            Pos = pos, Dest = dest, T = go.transform, Label = label.transform,
            Phase = pos.x * 0.7f + pos.z,
            Spin = go.transform.Find("AnelPortal"),
            Ring = go.transform.Find("AnelChao")
        };
        Transform sparks = go.transform.Find("Particulas");
        if (sparks != null) foreach (Transform s in sparks) p.Sparks.Add(s);
        _portals.Add(p);
    }

    void ClearPortalPrompt()
    {
        PromptActive = false;
        if (!_promptShown) return;
        _promptShown = false;
        if (UIManager.Instance != null) UIManager.SetPrompt("");
    }

    void Update()
    {
        _cooldown -= Time.deltaTime;
        // Animacao: so o anel gira/balanca; raiz, base e rotulo parados.
        foreach (Portal p in _portals)
        {
            if (p.T == null) continue;
            if (p.Spin != null)
            {
                p.Spin.Rotate(0f, 45f * Time.deltaTime, 0f, Space.Self);
                p.Spin.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 2f + p.Phase) * 0.18f, 0f);
            }
            if (p.Ring != null)
            {
                float s = 1f + Mathf.Sin(Time.time * 3f + p.Phase) * 0.09f;
                p.Ring.localScale = new Vector3(s, 1f, s);
            }
            for (int i = 0; i < p.Sparks.Count; i++)
            {
                Transform sp = p.Sparks[i];
                if (sp == null) continue;
                float t = Mathf.Repeat(Time.time * 0.32f + i * 0.137f + p.Phase * 0.01f, 1f);
                float a = i * 2.4f + Time.time * 0.9f;
                float r = 1.7f * (1f - t * 0.55f);
                sp.localPosition = new Vector3(Mathf.Cos(a) * r, 0.3f + t * 4.4f, Mathf.Sin(a) * r);
            }
            if (p.Label != null && Camera.main != null)
                p.Label.rotation = Camera.main.transform.rotation;
        }

        GameManager gm = GameManager.Instance;
        if (_cooldown > 0f || gm == null || gm.ActivePlayer == null || gm.ActivePlayer.Dead
            || gm.IsPaused || gm.IsGameOver)
        {
            ClearPortalPrompt();
            return;
        }

        // Portal mais perto: prompt a 5m, teleporte ao entrar (2.8m) ou no E.
        Portal near = null;
        float nearDist = 5f;
        foreach (Portal p in _portals)
        {
            Vector3 flat = gm.ActivePlayer.transform.position - p.Pos; flat.y = 0f;
            float d = flat.magnitude;
            if (d < nearDist) { nearDist = d; near = p; }
        }
        if (near == null) { ClearPortalPrompt(); return; }

        PromptActive = true;
        _promptShown = true;
        if (UIManager.Instance != null)
            UIManager.SetPrompt("E — Entrar no portal: " + Islands.MapName(near.Dest));

        if (nearDist < 2.8f || GameInput.KeyDown(UnityEngine.InputSystem.Key.E))
            Teleport(near.Dest);
    }

    // Teleporta o grupo inteiro (formação em círculo no ponto de chegada).
    public void Teleport(string mapId)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Party == null) return;
        ClearPortalPrompt();
        Vector3 dest = Islands.SpawnPoint(mapId);
        Vector3 center = mapId == "vila" ? Vector3.zero : Islands.Get(mapId).center;
        for (int i = 0; i < gm.Party.Count; i++)
        {
            PlayerStats p = gm.Party[i];
            if (p == null) continue;
            float a = i / (float)Mathf.Max(1, gm.Party.Count) * Mathf.PI * 2f;
            Vector3 offset = i == gm.ActiveIndex ? Vector3.zero
                : new Vector3(Mathf.Cos(a) * 3f, 0f, Mathf.Sin(a) * 3f);
            CharacterController cc = p.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            p.transform.position = dest + offset;
            if (cc != null) cc.enabled = true;
            // Grupo chega olhando para o centro do mapa.
            Vector3 toCenter = center - p.transform.position; toCenter.y = 0f;
            if (toCenter.sqrMagnitude > 0.01f)
                p.transform.rotation = Quaternion.LookRotation(toCenter.normalized);
            if (CombatSystem.Instance != null)
                CombatSystem.Instance.SpawnRingFx(dest + offset, 2.4f,
                    mapId == "vila" ? new Color(0.4f, 0.95f, 0.5f) : Islands.Get(mapId).color, 0.7f);
        }
        _cooldown = 2.5f;
        if (gm.ActiveController != null) gm.ActiveController.SnapCameraBehind();
        UiBridge.Toast("🌀 " + Islands.MapName(mapId));
        if (WaveSystem.Instance != null) WaveSystem.Instance.EnsureWave(mapId);
    }
}
