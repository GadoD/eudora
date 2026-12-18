// MapBuilderEditor.cs — monta o mapa da Vila do Paulo numa cena Unity com 1 clique.
// Coloque este arquivo em Assets/Scripts/Editor/ (ao lado do RigBuilderEditor.cs).
// Depois, no menu da Unity: Destino Cruzado > Montar Mapa (Cena VilaDoPaulo)
//   ou Destino Cruzado > Montar Tudo (Personagens + Monstros + Mapa).
//
// O que ele cria (mesmas medidas do jogo de navegador, em metros):
//  Chão 240x240 verde, praça da vila (raio seguro 38), fonte no centro,
//  Taverna em (-13, 25), 6 casas ao redor, caminhos para os 4 lados,
//  Castelo do Timóteo ao norte (0, -62) com o Baú em (0, -58),
//  anel de montanhas (raio 108-122), Boss Colosso em (-68, -68),
//  marcadores dos 16 pontos fixos de monstros e dos 5 cavaleiros do castelo,
//  GameManager com os sistemas do jogo, Main Camera em (0, 26, 46) olhando
//  para a vila, luz do sol com sombras suaves e o Canvas "HUD" com UIManager
//  (a UI é construída em runtime pelo UIManager.Awake).
//  Os 6 personagens NÃO são criados aqui: o GameManager cria o party em
//  runtime (o fix de 07/12 mostrou que adicionar PlayerController/
//  PlayerStats no editor quebrava o jogo).
// A cena é salva em Assets/Scenes/VilaDoPaulo.unity — é só dar 2 cliques nela
// para abrir o mapa. Para andar no jogo, aperte Play (Francisco é o inicial).
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MapBuilderEditor
{
    // 16 pontos fixos de monstros (de monsters.json): tipo, x, z.
    static readonly string[,] FixedSpots =
    {
        { "lobo", "-58", "48" }, { "golem", "58", "-48" }, { "orc", "60", "55" },
        { "morcego", "-60", "-30" }, { "lobo", "45", "62" }, { "golem", "-48", "62" },
        { "orc", "-62", "10" }, { "morcego", "62", "-10" }, { "lobo", "-35", "-62" },
        { "orc", "35", "-62" }, { "esqueleto", "-55", "-55" }, { "bruxa", "55", "-20" },
        { "aranha", "-20", "60" }, { "troll", "65", "35" }, { "esqueleto", "20", "-60" },
        { "bruxa", "-65", "30" },
    };
    static readonly float[,] CastleKnights =
    {
        { -10f, -56f }, { 10f, -56f }, { -10f, -67f }, { 10f, -67f }, { 0f, -56f },
    };

    static Material Mat(Color c)
    {
        Shader s = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (s == null) s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
        Material m = new Material(s);
        m.color = c;
        return m;
    }

    // Material com emissao suave (janelas acesas, lampadas, agua).
    static Material MatGlow(Color c, float intensity = 0.55f)
    {
        Material m = Mat(c);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(c.r, c.g, c.b, 1f) * intensity);
        }
        return m;
    }

    static int _lampLights; // luz pontual so em parte dos postes (perf)

    static GameObject Box(string name, Vector3 pos, Vector3 scale, Color c, Transform parent)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        return g;
    }

    static GameObject Cyl(string name, Vector3 pos, float radius, float height, Color c, Transform parent)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = new Vector3(radius * 2f, height / 2f, radius * 2f);
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        // O cilindro primitivo da Unity vem com CapsuleCollider: num disco
        // achatado (praca, lago) isso vira um domo invisivel gigante.
        // Troca por caixa fina, que acompanha a altura real do objeto.
        Collider capsule = g.GetComponent<Collider>();
        if (capsule != null) Object.DestroyImmediate(capsule);
        BoxCollider box = g.AddComponent<BoxCollider>();
        box.size = new Vector3(0.72f, 2f, 0.72f);
        return g;
    }

    // Cone simples (a Unity não tem primitiva de cone).
    static GameObject Cone(string name, Vector3 pos, float radius, float height, Color c, Transform parent)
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

    // Telhado de duas aguas: duas placas inclinadas que se encontram
    // na cumeeira, cobrindo a casa inteira com beiral dos lados.
    static void GableRoof(Transform parent, float width, float depth, float baseY, float height, Color c)
    {
        float halfDepth = depth * 0.5f + 0.5f;
        float slopeLen = Mathf.Sqrt(halfDepth * halfDepth + height * height);
        float angle = Mathf.Atan2(height, halfDepth) * Mathf.Rad2Deg;
        for (int side = -1; side <= 1; side += 2)
        {
            GameObject slab = Box("Telhado", Vector3.zero,
                new Vector3(width + 1f, 0.35f, slopeLen), c, parent);
            slab.transform.localPosition = new Vector3(0f, baseY + height * 0.5f, side * halfDepth * 0.5f);
            slab.transform.localRotation = Quaternion.Euler(side * angle, 0f, 0f);
        }
    }

    static GameObject House(Vector3 pos, float rotY, Color wall, Color roof, Transform parent)
    {
        GameObject h = new GameObject("Casa");
        h.transform.SetParent(parent, false);
        h.transform.position = pos;
        h.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        GameObject walls = Box("Paredes", Vector3.zero, new Vector3(6f, 4f, 5f), wall, h.transform);
        walls.transform.localPosition = new Vector3(0f, 2f, 0f);
        walls.transform.localRotation = Quaternion.identity;
        GableRoof(h.transform, 6f, 5f, 4f, 1.8f, roof);
        GameObject door = Box("Porta", Vector3.zero, new Vector3(1.4f, 2.2f, 0.2f), new Color(0.3f, 0.17f, 0.09f), h.transform);
        door.transform.localPosition = new Vector3(0f, 1.1f, 2.6f);
        door.transform.localRotation = Quaternion.identity;
        GameObject foundation = Box("Fundacao", Vector3.zero, new Vector3(6.5f, 0.45f, 5.5f),
            new Color(0.48f, 0.47f, 0.45f), h.transform);
        foundation.transform.localPosition = new Vector3(0f, 0.22f, 0f);
        foundation.transform.localRotation = Quaternion.identity;
        foreach (float x in new[] { -1.9f, 1.9f })
        {
            GameObject window = Box("Janela", Vector3.zero, new Vector3(1f, 1.1f, 0.16f),
                new Color(1f, 0.82f, 0.42f), h.transform);
            window.GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.82f, 0.42f), 0.75f);
            Object.DestroyImmediate(window.GetComponent<Collider>());
            window.transform.localPosition = new Vector3(x, 2.45f, 2.58f);
            window.transform.localRotation = Quaternion.identity;
            GameObject flowers = Box("Floreira", Vector3.zero, new Vector3(1.25f, 0.28f, 0.35f),
                new Color(0.75f, 0.3f, 0.4f), h.transform);
            flowers.transform.localPosition = new Vector3(x, 1.78f, 2.72f);
            flowers.transform.localRotation = Quaternion.identity;
        }
        GameObject chimney = Box("Chamine", Vector3.zero, new Vector3(0.75f, 1.8f, 0.75f),
            new Color(0.55f, 0.36f, 0.3f), h.transform);
        chimney.transform.localPosition = new Vector3(1.8f, 5.35f, -0.7f);
        chimney.transform.localRotation = Quaternion.identity;
        return h;
    }

    static GameObject Sphere(string name, Vector3 pos, Vector3 scale, Color c, Transform parent, bool collider = true)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c);
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static void Lamp(Vector3 pos, Transform parent)
    {
        Cyl("Poste", pos + new Vector3(0f, 1.6f, 0f), 0.09f, 3.2f, new Color(0.16f, 0.14f, 0.12f), parent);
        GameObject bulb = Sphere("Lampada", pos + new Vector3(0f, 3.35f, 0f), Vector3.one * 0.55f,
            new Color(1f, 0.78f, 0.35f), parent, false);
        bulb.GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.78f, 0.35f), 0.9f);
        Cone("Capuz do poste", pos + new Vector3(0f, 3.62f, 0f), 0.48f, 0.45f,
            new Color(0.22f, 0.2f, 0.18f), parent);
        // Luz pontual quente, sem sombra, so nos primeiros postes.
        if (_lampLights < 6)
        {
            _lampLights++;
            Light l = bulb.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.72f, 0.38f);
            l.intensity = 0.9f;
            l.range = 10f;
            l.shadows = LightShadows.None;
        }
    }

    static void Bench(Vector3 pos, float rotY, Transform parent)
    {
        GameObject b = new GameObject("Banco");
        b.transform.SetParent(parent, false);
        b.transform.position = pos;
        b.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        GameObject seat = Box("Assento", Vector3.zero, new Vector3(2.2f, 0.18f, 0.65f),
            new Color(0.45f, 0.3f, 0.16f), b.transform);
        seat.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        seat.transform.localRotation = Quaternion.identity;
        GameObject back = Box("Encosto", Vector3.zero, new Vector3(2.2f, 0.65f, 0.14f),
            new Color(0.45f, 0.3f, 0.16f), b.transform);
        back.transform.localPosition = new Vector3(0f, 0.95f, -0.3f);
        back.transform.localRotation = Quaternion.identity;
        foreach (float x in new[] { -0.9f, 0.9f })
        {
            GameObject leg = Box("Pe do banco", Vector3.zero, new Vector3(0.16f, 0.55f, 0.55f),
                new Color(0.25f, 0.18f, 0.1f), b.transform);
            leg.transform.localPosition = new Vector3(x, 0.27f, 0f);
            leg.transform.localRotation = Quaternion.identity;
        }
    }

    static void Decorations(Transform parent, System.Random rng)
    {
        GameObject decor = new GameObject("Decoracao");
        decor.transform.SetParent(parent, false);

        // Aneis decorativos da praca e caminho circular.
        Cyl("Anel praca", new Vector3(0f, 0.12f, 0f), 12f, 0.06f, new Color(0.55f, 0.48f, 0.4f), decor.transform);
        Cyl("Centro praca", new Vector3(0f, 0.15f, 0f), 8f, 0.06f, new Color(0.72f, 0.66f, 0.55f), decor.transform);

        // Fonte mais detalhada.
        Cyl("Pilar fonte", new Vector3(0f, 1.35f, 0f), 0.45f, 1.7f, new Color(0.58f, 0.58f, 0.62f), decor.transform);
        Cyl("Bacia superior", new Vector3(0f, 2.25f, 0f), 1.35f, 0.3f, new Color(0.58f, 0.58f, 0.62f), decor.transform);
        Cyl("Agua superior", new Vector3(0f, 2.42f, 0f), 1.1f, 0.12f, new Color(0.3f, 0.65f, 1f), decor.transform)
            .GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(0.3f, 0.65f, 1f), 0.35f);
        Sphere("Jato fonte", new Vector3(0f, 2.85f, 0f), new Vector3(0.45f, 0.8f, 0.45f),
            new Color(0.55f, 0.82f, 1f), decor.transform, false);

        // Postes e bancos ao redor da praca.
        for (int i = 0; i < 8; i++)
        {
            float a = i / 8f * Mathf.PI * 2f + 0.39f;
            Lamp(new Vector3(Mathf.Cos(a) * 15f, 0f, Mathf.Sin(a) * 15f), decor.transform);
            if (i % 2 == 0)
                Bench(new Vector3(Mathf.Cos(a) * 9.5f, 0f, Mathf.Sin(a) * 9.5f),
                    -a * Mathf.Rad2Deg + 90f, decor.transform);
        }

        // Lago decorativo a leste, com pedras e junco.
        GameObject lake = Cyl("Lago", new Vector3(54f, 0.08f, 18f), 9f, 0.12f,
            new Color(0.18f, 0.48f, 0.78f), decor.transform);
        lake.transform.localScale = new Vector3(20f, 0.06f, 13f);
        Object.DestroyImmediate(lake.GetComponent<Collider>());
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * Mathf.PI * 2f;
            Vector3 p = new Vector3(54f + Mathf.Cos(a) * 10f, 0.25f, 18f + Mathf.Sin(a) * 6.7f);
            Sphere("Pedra lago", p, new Vector3(0.8f, 0.5f, 0.7f),
                new Color(0.48f, 0.5f, 0.52f), decor.transform);
            if (i % 2 == 0)
                Cone("Junco", p + new Vector3(0f, 0.25f, 0f), 0.16f, 1.3f,
                    new Color(0.2f, 0.55f, 0.25f), decor.transform);
        }

        // Arbustos, flores, pedras e tufos de grama fora dos caminhos.
        Color[] flowers = {
            new Color(0.95f, 0.35f, 0.45f), new Color(1f, 0.8f, 0.25f),
            new Color(0.75f, 0.45f, 1f), new Color(1f, 1f, 1f)
        };
        for (int i = 0; i < 90; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 40f + (float)rng.NextDouble() * 34f;
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (Mathf.Abs(p.x) < 15f && p.z < -48f) continue;
            int kind = i % 4;
            if (kind == 0)
                Sphere("Arbusto", p + new Vector3(0f, 0.45f, 0f), new Vector3(1.3f, 0.9f, 1.3f),
                    new Color(0.16f, 0.42f, 0.2f), decor.transform);
            else if (kind == 1)
                Sphere("Flor", p + new Vector3(0f, 0.35f, 0f), Vector3.one * 0.32f,
                    flowers[i % flowers.Length], decor.transform, false);
            else if (kind == 2)
                Sphere("Pedra", p + new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.8f),
                    new Color(0.5f, 0.52f, 0.55f), decor.transform);
            else
                Cone("Grama alta", p, 0.42f, 0.9f, new Color(0.25f, 0.58f, 0.22f), decor.transform);
        }
    }

    [MenuItem("Destino Cruzado/Montar Mapa (Cena VilaDoPaulo)")]
    public static void BuildMap()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila do Paulo",
                "Pare o Play antes de montar.\n\nClique no botao Play para sair do modo de jogo e rode Destino Cruzado > Montar Tudo de novo.", "Entendi");
            return;
        }
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        _lampLights = 0;

        GameObject mapa = new GameObject("Mapa");
        GameObject cenario = new GameObject("Cenario");
        cenario.transform.SetParent(mapa.transform, false);

        // Chão 240x240 verde (o plano da Unity tem 10x10, escala 24 = 240).
        GameObject chao = GameObject.CreatePrimitive(PrimitiveType.Plane);
        chao.name = "Chao";
        chao.transform.SetParent(cenario.transform, false);
        chao.transform.localScale = new Vector3(24f, 1f, 24f);
        chao.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.16f, 0.55f, 0.16f));
        // Chao solido de verdade: caixa grossa com o topo em y=0, em vez
        // do MeshCollider fino do plano (facil de atravessar).
        MeshCollider meshCollider = chao.GetComponent<MeshCollider>();
        if (meshCollider != null) Object.DestroyImmediate(meshCollider);
        BoxCollider groundCollider = chao.AddComponent<BoxCollider>();
        groundCollider.size = new Vector3(10f, 0.2f, 10f);
        groundCollider.center = new Vector3(0f, -0.1f, 0f);

        // Praça da vila: círculo de pedra, raio 38 (área segura).
        Cyl("Praca (area segura, raio 38)", new Vector3(0f, 0.05f, 0f), 38f, 0.1f, new Color(0.66f, 0.6f, 0.5f), cenario.transform);

        // Caminhos de pedra para norte, sul, leste e oeste.
        Box("Caminho Norte", new Vector3(0f, 0.08f, -19f), new Vector3(4f, 0.1f, 38f), new Color(0.74f, 0.66f, 0.5f), cenario.transform);
        Box("Caminho Sul", new Vector3(0f, 0.08f, 19f), new Vector3(4f, 0.1f, 38f), new Color(0.74f, 0.66f, 0.5f), cenario.transform);
        Box("Caminho Leste", new Vector3(19f, 0.08f, 0f), new Vector3(38f, 0.1f, 4f), new Color(0.74f, 0.66f, 0.5f), cenario.transform);
        Box("Caminho Oeste", new Vector3(-19f, 0.08f, 0f), new Vector3(38f, 0.1f, 4f), new Color(0.74f, 0.66f, 0.5f), cenario.transform);

        // Fonte no centro da praça.
        Cyl("Fonte", new Vector3(0f, 0.5f, 0f), 3f, 1f, new Color(0.55f, 0.55f, 0.58f), cenario.transform);
        Cyl("Agua da fonte", new Vector3(0f, 0.95f, 0f), 2.6f, 0.2f, new Color(0.25f, 0.55f, 0.9f), cenario.transform)
            .GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(0.25f, 0.55f, 0.9f), 0.35f);

        // Taverna em (-13, 25) — onde os 5 começam e fica a loja.
        GameObject taverna = new GameObject("Taverna (loja)");
        taverna.transform.SetParent(cenario.transform, false);
        taverna.transform.position = new Vector3(-13f, 0f, 25f);
        Box("Paredes", new Vector3(-13f, 2.5f, 25f), new Vector3(11f, 5f, 8f), new Color(0.72f, 0.58f, 0.38f), taverna.transform);
        GableRoof(taverna.transform, 11f, 8f, 5f, 2.2f, new Color(0.55f, 0.25f, 0.15f));
        Box("Porta", new Vector3(-13f, 1.3f, 29.1f), new Vector3(1.8f, 2.6f, 0.2f), new Color(0.35f, 0.22f, 0.12f), taverna.transform);
        foreach (float x in new[] { -17.5f, -8.5f })
        {
            GameObject tavernWindow = Box("Janela taverna", new Vector3(x, 2.8f, 29.08f),
                new Vector3(1.6f, 1.5f, 0.16f), new Color(1f, 0.8f, 0.4f), taverna.transform);
            tavernWindow.GetComponent<Renderer>().sharedMaterial = MatGlow(new Color(1f, 0.8f, 0.4f), 0.75f);
            Object.DestroyImmediate(tavernWindow.GetComponent<Collider>());
        }
        Box("Letreiro taverna", new Vector3(-13f, 4.25f, 29.25f), new Vector3(4.6f, 0.9f, 0.2f),
            new Color(0.42f, 0.24f, 0.1f), taverna.transform);
        Box("Toldo taverna", new Vector3(-13f, 3.35f, 29.75f), new Vector3(5.4f, 0.18f, 1.7f),
            new Color(0.65f, 0.2f, 0.18f), taverna.transform);
        Cyl("Barril", new Vector3(-18.2f, 0.65f, 29.6f), 0.55f, 1.3f, new Color(0.5f, 0.32f, 0.16f), taverna.transform);
        Cyl("Barril", new Vector3(-7.8f, 0.65f, 29.6f), 0.55f, 1.3f, new Color(0.5f, 0.32f, 0.16f), taverna.transform);
        Lamp(new Vector3(-16.5f, 0f, 30.5f), taverna.transform);
        Lamp(new Vector3(-9.5f, 0f, 30.5f), taverna.transform);

        // 6 casas ao redor da praça.
        Color[] paredes =
        {
            new Color(0.88f, 0.8f, 0.62f), new Color(0.85f, 0.72f, 0.55f),
            new Color(0.8f, 0.78f, 0.7f), new Color(0.88f, 0.75f, 0.6f),
            new Color(0.75f, 0.8f, 0.72f), new Color(0.86f, 0.7f, 0.62f)
        };
        Color[] telhas =
        {
            new Color(0.65f, 0.24f, 0.13f), new Color(0.2f, 0.45f, 0.55f),
            new Color(0.55f, 0.2f, 0.45f), new Color(0.75f, 0.42f, 0.14f),
            new Color(0.25f, 0.5f, 0.3f), new Color(0.6f, 0.28f, 0.16f)
        };
        House(new Vector3(18f, 0f, 14f), 200f, paredes[0], telhas[0], cenario.transform);
        House(new Vector3(-24f, 0f, 8f), 90f, paredes[1], telhas[1], cenario.transform);
        House(new Vector3(10f, 0f, -26f), 0f, paredes[2], telhas[2], cenario.transform);
        House(new Vector3(-20f, 0f, -20f), 45f, paredes[3], telhas[3], cenario.transform);
        House(new Vector3(26f, 0f, -8f), 270f, paredes[4], telhas[4], cenario.transform);
        House(new Vector3(-6f, 0f, 30f), 180f, paredes[5], telhas[5], cenario.transform);

        // Castelo do Timóteo ao norte (0, -62) e Baú do Castelo (0, -58).
        GameObject castelo = new GameObject("Castelo do Timoteo");
        castelo.transform.SetParent(cenario.transform, false);
        Box("Muralha", new Vector3(0f, 3f, -62f), new Vector3(24f, 6f, 3f), new Color(0.32f, 0.32f, 0.38f), castelo.transform);
        Cyl("Torre esquerda", new Vector3(-12f, 5f, -62f), 3f, 10f, new Color(0.32f, 0.32f, 0.38f), castelo.transform);
        Cyl("Torre direita", new Vector3(12f, 5f, -62f), 3f, 10f, new Color(0.32f, 0.32f, 0.38f), castelo.transform);
        Cone("Telhado torre esquerda", new Vector3(-12f, 10f, -62f), 3.6f, 4f, new Color(0.45f, 0.15f, 0.6f), castelo.transform);
        Cone("Telhado torre direita", new Vector3(12f, 10f, -62f), 3.6f, 4f, new Color(0.45f, 0.15f, 0.6f), castelo.transform);
        Box("Bau do Castelo", new Vector3(0f, 0.6f, -58f), new Vector3(1.6f, 1.2f, 1.1f), new Color(0.85f, 0.65f, 0.15f), castelo.transform);
        Box("Portao castelo", new Vector3(0f, 2.2f, -60.35f), new Vector3(4.2f, 4.4f, 0.25f),
            new Color(0.3f, 0.18f, 0.1f), castelo.transform);
        foreach (float x in new[] { -7f, 7f })
            Box("Estandarte", new Vector3(x, 3.8f, -60.35f), new Vector3(1.5f, 3.4f, 0.14f),
                new Color(0.5f, 0.16f, 0.65f), castelo.transform);
        for (int i = -5; i <= 5; i++)
            Box("Ameia", new Vector3(i * 2.2f, 6.45f, -62f), new Vector3(1.15f, 0.9f, 3.2f),
                new Color(0.38f, 0.38f, 0.44f), castelo.transform);

        // Anel de montanhas (raio 108 a 122), fora do limite do mundo (76).
        GameObject montanhas = new GameObject("Montanhas");
        montanhas.transform.SetParent(cenario.transform, false);
        System.Random rng = new System.Random(7);
        for (int i = 0; i < 16; i++)
        {
            float a = i / 16f * Mathf.PI * 2f;
            float r = 108f + (float)rng.NextDouble() * 14f;
            float h = 18f + (float)rng.NextDouble() * 12f;
            Vector3 mountainPos = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            float mountainRadius = 9f + (float)rng.NextDouble() * 4f;
            Cone("Montanha " + (i + 1), mountainPos, mountainRadius, h,
                new Color(0.45f, 0.47f, 0.52f), montanhas.transform);
            Cone("Neve", mountainPos + new Vector3(0f, h * 0.72f, 0f), mountainRadius * 0.3f, h * 0.3f,
                new Color(0.94f, 0.97f, 1f), montanhas.transform);
        }

        // Boss Colosso das Montanhas no canto noroeste (-68, -68).
        GameObject boss = new GameObject("Boss Colosso das Montanhas (HP 1200)");
        boss.transform.SetParent(mapa.transform, false);
        boss.transform.position = new Vector3(-68f, 0f, -68f);
        GameObject pedra = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pedra.name = "Colosso (marcador)";
        pedra.transform.SetParent(boss.transform, false);
        pedra.transform.localPosition = new Vector3(0f, 2f, 0f);
        pedra.transform.localScale = new Vector3(4f, 3f, 4f);
        pedra.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.35f, 0.35f, 0.4f));
        Cyl("Base do Boss", new Vector3(0f, 0.15f, 0f), 5f, 0.3f, new Color(0.7f, 0.15f, 0.15f), boss.transform);

        // Árvores espalhadas fora da vila (só visual).
        GameObject arvores = new GameObject("Arvores");
        arvores.transform.SetParent(cenario.transform, false);
        Color[] folhas =
        {
            new Color(0.14f, 0.48f, 0.18f), new Color(0.2f, 0.58f, 0.2f),
            new Color(0.1f, 0.42f, 0.24f), new Color(0.85f, 0.5f, 0.16f),
            new Color(0.9f, 0.6f, 0.7f), new Color(0.25f, 0.62f, 0.28f)
        };
        for (int i = 0; i < 24; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = 44f + (float)rng.NextDouble() * 55f;
            Vector3 p = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            if (Mathf.Abs(p.x) < 14f && p.z < -50f && p.z > -70f) continue; // não tapar o castelo
            float ts = 0.8f + (float)rng.NextDouble() * 0.7f; // tamanho variado
            Color folha = folhas[i % folhas.Length];
            Cyl("Tronco", p + new Vector3(0f, 1f * ts, 0f), 0.35f * ts, 2f * ts,
                new Color(0.4f, 0.26f, 0.14f), arvores.transform);
            if (i % 3 == 0)
            {
                Sphere("Copa redonda", p + new Vector3(0f, 3.2f * ts, 0f),
                    new Vector3(3.4f, 3f, 3.4f) * ts, folha, arvores.transform);
                Sphere("Copa redonda", p + new Vector3(0.9f * ts, 2.6f * ts, 0.3f * ts),
                    new Vector3(2.3f, 2.1f, 2.3f) * ts,
                    Color.Lerp(folha, Color.white, 0.18f), arvores.transform);
            }
            else
            {
                Cone("Copa", p + new Vector3(0f, 2f * ts, 0f), 1.8f * ts, 3.5f * ts, folha, arvores.transform);
                Cone("Copa superior", p + new Vector3(0f, 3.7f * ts, 0f), 1.25f * ts, 2.6f * ts,
                    Color.Lerp(folha, Color.white, 0.15f), arvores.transform);
            }
        }

        Decorations(cenario.transform, rng);

        // Ilhas do teleporte (paridade navegador v16-v18): Gelo/Vulcão/Sombria
        // longe da Vila, com estruturas temáticas de primitivas. Os portais
        // brilhantes são criados em runtime pelo IslandSystem.
        foreach (IslandDef island in Islands.All)
            IslandBuilder.BuildIsland(island, cenario.transform);

        // Marcadores dos pontos fixos de monstros (para ligar ao EnemyAI depois).
        GameObject spawns = new GameObject("SpawnsFixos (16 pontos de monstros)");
        spawns.transform.SetParent(mapa.transform, false);
        for (int i = 0; i < FixedSpots.GetLength(0); i++)
        {
            GameObject s = new GameObject(FixedSpots[i, 0] + "_" + (i + 1));
            s.transform.SetParent(spawns.transform, false);
            s.transform.position = new Vector3(float.Parse(FixedSpots[i, 1]), 0f, float.Parse(FixedSpots[i, 2]));
        }
        GameObject cavaleiros = new GameObject("Cavaleiros do Castelo (5)");
        cavaleiros.transform.SetParent(mapa.transform, false);
        for (int i = 0; i < CastleKnights.GetLength(0); i++)
        {
            GameObject s = new GameObject("cavaleiro_" + (i + 1));
            s.transform.SetParent(cavaleiros.transform, false);
            s.transform.position = new Vector3(CastleKnights[i, 0], 0f, CastleKnights[i, 1]);
        }

        // Personagens: NÃO criar aqui. O GameManager cria o party em runtime
        // (PlayerController + PlayerStats com os dados de characters.json).
        // Adicionar PlayerController/PlayerStats no editor quebrava o jogo
        // (fix de 07/12: PlayerStats.Data nulo e câmera sem pivot). As
        // posições iniciais continuam em characters.json (start).

        // GameManager com os scripts do jogo (todos existem no pacote v15).
        GameObject gm = new GameObject("GameManager");
        gm.transform.SetParent(mapa.transform, false);
        if (gm.GetComponent<GameManager>() == null) gm.AddComponent<GameManager>();
        LevelSystem ls = gm.GetComponent<LevelSystem>();
        if (ls == null) ls = gm.AddComponent<LevelSystem>();
        if (gm.GetComponent<DifficultySystem>() == null) gm.AddComponent<DifficultySystem>();
        if (gm.GetComponent<ShopSystem>() == null) gm.AddComponent<ShopSystem>();
        if (gm.GetComponent<BuildSystem>() == null) gm.AddComponent<BuildSystem>();
        if (gm.GetComponent<SpawnSystem>() == null) gm.AddComponent<SpawnSystem>();
        if (gm.GetComponent<BossManager>() == null) gm.AddComponent<BossManager>();
        if (gm.GetComponent<CombatSystem>() == null) gm.AddComponent<CombatSystem>();
        if (gm.GetComponent<InventorySystem>() == null) gm.AddComponent<InventorySystem>();
        if (gm.GetComponent<IslandSystem>() == null) gm.AddComponent<IslandSystem>();
        if (gm.GetComponent<WaveSystem>() == null) gm.AddComponent<WaveSystem>();
        gm.GetComponent<GameManager>().Levels = ls;

        // Canvas "HUD" com o UIManager (a UI é construída em runtime no Awake).
        GameObject hud = new GameObject("HUD");
        hud.transform.SetParent(mapa.transform, false);
        Canvas hudCanvas = hud.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 10;
        UnityEngine.UI.CanvasScaler hudScaler = hud.AddComponent<UnityEngine.UI.CanvasScaler>();
        hudScaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        hudScaler.referenceResolution = new Vector2(1920f, 1080f);
        hudScaler.matchWidthOrHeight = 0.5f;
        hud.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        if (hud.GetComponent<UIManager>() == null) hud.AddComponent<UIManager>();
        if (GameObject.Find("EventSystem") == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            System.Type inputSystemUI = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputSystemUI != null) es.AddComponent(inputSystemUI);
            else es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        // Câmera principal em (0, 26, 46) olhando para a vila. O
        // PlayerController reparenta/assume a câmera em runtime (CameraPivot);
        // aqui ela fica parada como vista inicial da cena — não crie pivô
        // nem parenteie a câmera a nenhum personagem no editor.
        GameObject camObj = GameObject.Find("Main Camera");
        if (camObj == null)
        {
            camObj = new GameObject("Main Camera");
            camObj.AddComponent<Camera>();
        }
        camObj.transform.SetParent(mapa.transform, false);
        camObj.transform.position = new Vector3(0f, 26f, 46f);
        camObj.transform.LookAt(new Vector3(0f, 0f, 0f));
        camObj.tag = "MainCamera";

        // Luz do sol (a cena nova já traz a luz; só reposicionar).
        GameObject sol = GameObject.Find("Directional Light");
        if (sol != null)
        {
            sol.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light l = sol.GetComponent<Light>();
            if (l != null)
            {
                l.shadows = LightShadows.Soft;
                l.color = new Color(1f, 0.93f, 0.8f);
                l.intensity = 0.85f; // quente e moderado: sem estourar o branco
            }
        }

        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.55f, 0.7f, 0.88f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 300f;
        RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.48f);
        Camera mainCamera = camObj.GetComponent<Camera>();
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.35f, 0.6f, 0.9f);
            mainCamera.farClipPlane = 700f;
        }

        // Qualidade (o WorldLife repete isso em runtime p/ cena antiga).
        QualitySettings.shadowDistance = 120f;
        QualitySettings.antiAliasing = 4;
        QualitySettings.pixelLightCount = 4;
        QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;

        if (!System.IO.Directory.Exists("Assets/Scenes"))
            AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/VilaDoPaulo.unity");
        AssetDatabase.Refresh();
        Debug.Log("Mapa + 3 ilhas pronto! Cena salva em Assets/Scenes/VilaDoPaulo.unity — dê 2 cliques nela para abrir o mapa. Aperte Play para andar com o Francisco (WASD).");
    }

    [MenuItem("Destino Cruzado/Montar Tudo (Personagens + Monstros + Mapa)")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila do Paulo",
                "Pare o Play antes de montar.\n\nClique no botao Play para sair do modo de jogo e rode Destino Cruzado > Montar Tudo de novo.", "Entendi");
            return;
        }
        // v22: FBX Saga é opcional (menu próprio) — padrão é o rig limpo.
        RigBuilderEditor.BuildAll();
        MonsterBuilderEditor.BuildAll();
        BuildMap();
    }
}
#endif
