// RigBuilderEditor.cs — monta os prefabs dos personagens com o rig LIMPO (v22).
// Menu: Destino Cruzado > Montar Personagens (Rig) — também roda no Montar Tudo.
//
// O que mudou na v22 (correção do esqueleto):
//  - Hierarquia de ossos nomeada, rotações de repouso = identidade, escala 1:
//      Quadril > Tronco > Pescoco > Cabeca
//      Tronco > Braco_E > Antebraco_E > Mao_E > Arma_E (socket)
//      Tronco > Braco_D > Antebraco_D > Mao_D > Arma_D (socket)
//      Tronco > Capa
//      Quadril > Coxa_E > Canela_E > Pe_E ; Coxa_D > Canela_D > Pe_D
//      Quadril > Robe (Francisca/Timóteo, sem pernas)
//  - As malhas em Assets/Models/Rig/<personagem>/<Osso>.obj são LIMPAS,
//    sem arma embutida, com origem no pivô do osso.
//  - As armas são arquivos separados em Assets/Models/Armas/*.obj e entram
//    como objetos próprios nos sockets (Arma_D, Arma_E, Arma_Costas,
//    Arma_Livro) — dá para esconder/trocar sem tocar na malha do corpo.
//  - Esferas nas juntas (ombro/cotovelo/joelho/quadril) cobrem os cortes
//    entre as peças rígidas.
// Salva em Assets/Prefabs/<Nome>.prefab e
// Assets/Resources/Prefabs/Heroes/<id>.prefab (o GameManager carrega daí).
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class RigBuilderEditor
{
    static readonly string[] Characters =
        { "francisco", "thiago", "paulo", "francisca", "timoteo", "base" };

    // Arma separada: arquivo, osso/socket pai, posição local, nome no prefab.
    struct WeaponDef
    {
        public string Char, File, Bone, Name;
        public Vector3 Pos;
        public WeaponDef(string c, string f, string b, string n, Vector3 p)
        { Char = c; File = f; Bone = b; Name = n; Pos = p; }
    }

    static readonly WeaponDef[] Weapons =
    {
        new WeaponDef("francisco", "francisco_espada", "Mao_D", "Arma_D", new Vector3(0f, -0.07f, 0f)),
        new WeaponDef("francisco", "francisco_escudo", "Mao_E", "Arma_E", new Vector3(0f, 0.23f, 0f)),
        new WeaponDef("thiago", "thiago_espadao", "Tronco", "Arma_Costas", new Vector3(0.31f, -0.22f, -0.28f)),
        new WeaponDef("paulo", "paulo_violao", "Tronco", "Arma_Costas", new Vector3(0f, -0.08f, -0.25f)),
        new WeaponDef("francisca", "francisca_cajado", "Mao_D", "Arma_D", new Vector3(0f, -0.07f, 0.11f)),
        new WeaponDef("timoteo", "timoteo_cajado", "Mao_D", "Arma_D", new Vector3(0f, -0.07f, 0.11f)),
        new WeaponDef("timoteo", "timoteo_livro", "Quadril", "Arma_Livro", new Vector3(0f, -0.08f, 0.07f)),
        new WeaponDef("base", "base_espada", "Mao_D", "Arma_D", new Vector3(0f, -0.07f, 0f)),
    };

    [MenuItem("Destino Cruzado/Montar Personagens (Rig)")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila do Paulo",
                "Pare o Play antes de montar.\n\nClique no botao Play para sair do modo de jogo e rode Destino Cruzado > Montar Tudo de novo.", "Entendi");
            return;
        }
        // v25: X Bot (Mixamo) e a base de rig dos 6; sem o FBX, cai
        // para o rig limpo abaixo (fallback v22).
        if (XBotBuilderEditor.TryBuildAll()) return;
        if (!System.IO.Directory.Exists("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Prefabs");
        EnsureFolder("Assets/Resources/Prefabs", "Heroes");

        foreach (string c in Characters)
        {
            GameObject root = new GameObject(char.ToUpper(c[0]) + c.Substring(1));
            root.AddComponent<SimpleCharacterAnimator>();
            CharacterController cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.08f;

            // ---- esqueleto (ossos vazios, identidade, escala 1) ----
            Transform quadril = Bone(root.transform, "Quadril", new Vector3(0f, 0.95f, 0f));
            Transform tronco = Bone(quadril, "Tronco", new Vector3(0f, 0.15f, 0f));
            Transform pescoco = Bone(tronco, "Pescoco", new Vector3(0f, 0.32f, 0f));
            Bone(pescoco, "Cabeca", new Vector3(0f, 0.06f, 0f));
            Bone(tronco, "Capa", new Vector3(0f, 0.38f, -0.15f));
            foreach (string side in new[] { "E", "D" })
            {
                float sx = side == "E" ? -0.29f : 0.29f;
                Transform braco = Bone(tronco, "Braco_" + side, new Vector3(sx, 0.35f, 0f));
                Transform ante = Bone(braco, "Antebraco_" + side, new Vector3(0f, -0.30f, 0f));
                Transform mao = Bone(ante, "Mao_" + side, new Vector3(0f, -0.28f, 0f));
                Bone(mao, "Arma_" + side, Vector3.zero); // socket da arma
                float lx = side == "E" ? -0.11f : 0.11f;
                Transform coxa = Bone(quadril, "Coxa_" + side, new Vector3(lx, 0f, 0f));
                Transform canela = Bone(coxa, "Canela_" + side, new Vector3(0f, -0.45f, 0f));
                Bone(canela, "Pe_" + side, new Vector3(0f, -0.40f, 0f));
            }
            Bone(quadril, "Robe", Vector3.zero);

            // ---- malhas limpas presas aos ossos ----
            string[] pieces = { "Quadril", "Tronco", "Cabeca", "Capa", "Robe",
                "Braco_E", "Antebraco_E", "Mao_E", "Braco_D", "Antebraco_D", "Mao_D",
                "Coxa_E", "Canela_E", "Pe_E", "Coxa_D", "Canela_D", "Pe_D" };
            foreach (string piece in pieces)
            {
                string path = "Assets/Models/Rig/" + c + "/" + piece + ".obj";
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null) continue; // nem todo personagem tem todas
                Transform bone = FindDeep(root.transform, piece);
                if (bone == null) continue;
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                if (inst == null) inst = Object.Instantiate(asset);
                inst.name = "Malha_" + piece;
                inst.transform.SetParent(bone, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                ObjMaterialFix.Fix(inst, path); // v24: sem textura bugada/magenta
                StripColliders(inst);
            }

            // ---- armas separadas nos sockets ----
            foreach (WeaponDef w in Weapons)
            {
                if (w.Char != c) continue;
                string path = "Assets/Models/Armas/" + w.File + ".obj";
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (asset == null)
                {
                    Debug.LogWarning("[RigBuilder] Arma não encontrada: " + path);
                    continue;
                }
                Transform bone = FindDeep(root.transform, w.Bone);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                if (inst == null) inst = Object.Instantiate(asset);
                inst.name = w.Name;
                inst.transform.SetParent(bone != null ? bone : root.transform, false);
                inst.transform.localPosition = w.Pos;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                ObjMaterialFix.Fix(inst, path);
                StripColliders(inst);
            }

            AddJointSpheres(c, root);
            AddFaithfulDetails(c, root);

            GameObject cameraPivot = new GameObject("CameraPivot");
            cameraPivot.transform.SetParent(root.transform, false);
            cameraPivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cameraPivot.transform.localRotation = Quaternion.identity;

            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/" + root.name + ".prefab");
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Prefabs/Heroes/" + c + ".prefab");
            Debug.Log("Prefab rig limpo criado: " + c);
            Object.DestroyImmediate(root);
        }

        AssetDatabase.Refresh();
        Debug.Log("Rig limpo pronto: ossos nomeados, armas separadas nos sockets.");
    }

    static Transform Bone(Transform parent, string name, Vector3 localPos)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localRotation = Quaternion.identity;
        g.transform.localScale = Vector3.one;
        return g.transform;
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    static void StripColliders(GameObject go)
    {
        foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
    }

    static void Detail(GameObject root, string joint, string name, PrimitiveType type,
        Vector3 localPos, Vector3 scale, Color color)
    {
        Transform parent = FindDeep(root.transform, joint);
        if (parent == null) parent = root.transform;
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = IslandBuilder.Mat(color);
        Collider col = g.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
    }

    // Esferas nas juntas para não abrir buraco entre as peças rígidas.
    static void AddJointSpheres(string c, GameObject root)
    {
        Color skin = c == "francisca" ? new Color(0.95f, 0.86f, 0.80f)
            : new Color(0.88f, 0.69f, 0.55f);
        foreach (string side in new[] { "E", "D" })
        {
            Detail(root, "Braco_" + side, "JuntaOmbro", PrimitiveType.Sphere,
                Vector3.zero, Vector3.one * 0.21f, skin);
            Detail(root, "Antebraco_" + side, "JuntaCotovelo", PrimitiveType.Sphere,
                Vector3.zero, Vector3.one * 0.17f, skin);
            Detail(root, "Coxa_" + side, "JuntaQuadril", PrimitiveType.Sphere,
                Vector3.zero, Vector3.one * 0.24f, skin);
            Detail(root, "Canela_" + side, "JuntaJoelho", PrimitiveType.Sphere,
                Vector3.zero, Vector3.one * 0.20f, skin);
        }
        Detail(root, "Pescoco", "JuntaPescoco", PrimitiveType.Sphere,
            new Vector3(0f, 0.03f, 0f), Vector3.one * 0.16f, skin);
    }

    // Detalhes fiéis básicos (cores fixas). Armas NÃO entram aqui: são os
    // arquivos separados de Assets/Models/Armas nos sockets.
    static void AddFaithfulDetails(string c, GameObject root)
    {
        Color gold = new Color(0.95f, 0.72f, 0.18f);
        Color red = new Color(0.78f, 0.14f, 0.14f);
        Detail(root, "Cabeca", "Olho E", PrimitiveType.Sphere, new Vector3(-0.07f, 0.20f, 0.17f), Vector3.one * 0.045f, Color.black);
        Detail(root, "Cabeca", "Olho D", PrimitiveType.Sphere, new Vector3(0.07f, 0.20f, 0.17f), Vector3.one * 0.045f, Color.black);
        Detail(root, "Quadril", "Fivela dourada", PrimitiveType.Cube, new Vector3(0f, -0.13f, 0.30f), new Vector3(0.16f, 0.12f, 0.05f), gold);
        switch (c)
        {
            case "francisco":
                Detail(root, "Cabeca", "Diadema dourado", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.34f, 0f), new Vector3(0.40f, 0.05f, 0.40f), gold);
                Detail(root, "Braco_E", "Ombreira dourada E", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.30f, gold);
                Detail(root, "Braco_D", "Ombreira dourada D", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.30f, gold);
                break;
            case "thiago":
                Detail(root, "Cabeca", "Bandana vermelha", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.36f, 0f), new Vector3(0.42f, 0.13f, 0.42f), red);
                Detail(root, "Antebraco_E", "Bracadeira E", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.12f, 0f), new Vector3(0.24f, 0.14f, 0.24f), red);
                Detail(root, "Antebraco_D", "Bracadeira D", PrimitiveType.Cylinder,
                    new Vector3(0f, -0.12f, 0f), new Vector3(0.24f, 0.14f, 0.24f), red);
                break;
            case "paulo":
                Detail(root, "Tronco", "Lenco vermelho", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.36f, 0f), new Vector3(0.40f, 0.11f, 0.40f), red);
                Detail(root, "Tronco", "Broche roxo", PrimitiveType.Sphere,
                    new Vector3(0f, 0.20f, 0.24f), Vector3.one * 0.13f, new Color(0.62f, 0.3f, 1f));
                break;
            case "francisca":
                Detail(root, "Cabeca", "Diadema", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.34f, 0f), new Vector3(0.38f, 0.05f, 0.38f), gold);
                Detail(root, "Cabeca", "Gema verde", PrimitiveType.Sphere,
                    new Vector3(0f, 0.34f, 0.20f), Vector3.one * 0.11f, new Color(0.15f, 0.95f, 0.45f));
                break;
            case "timoteo":
                Detail(root, "Tronco", "Acabamento vermelho", PrimitiveType.Cube,
                    new Vector3(0f, 0.28f, 0.24f), new Vector3(0.44f, 0.06f, 0.04f), red);
                break;
            case "base":
                Detail(root, "Capa", "Capa vermelha", PrimitiveType.Cube,
                    new Vector3(0f, -0.55f, -0.06f), new Vector3(0.56f, 1.10f, 0.05f), red);
                Detail(root, "Braco_E", "Ombreira prateada E", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.28f, new Color(0.8f, 0.83f, 0.88f));
                Detail(root, "Braco_D", "Ombreira prateada D", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.28f, new Color(0.8f, 0.83f, 0.88f));
                break;
        }
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
