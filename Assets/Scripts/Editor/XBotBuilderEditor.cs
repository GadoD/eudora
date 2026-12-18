// XBotBuilderEditor.cs — v25: X Bot (Mixamo) como base de rig dos 6.
// Menu: Destino Cruzado > Montar Personagens (X Bot) — o Montar Tudo
// chama daqui via RigBuilderEditor (se o FBX faltar, volta pro rig limpo).
//
// O que faz, por personagem (francisco/thiago/paulo/francisca/timoteo/base):
//  1. Importador do FBX: Animation Type = Humanoid, avatar criado do
//     proprio modelo, materiais NAO importados (sem magenta do .mtl/FBX).
//  2. Instancia o X_Bot, mede a altura real e escala o embrulho
//     "Modelo" para 1,80 m com os pes em y=0 (serve p/ qualquer
//     escala que o FBX traga). Se os dedos do pe apontarem p/ -Z,
//     gira 180 graus (personagem sempre de frente p/ +Z da raiz).
//  3. Tinta por personagem: Beta_Surface = cor principal,
//     Beta_Joints = cor secundaria (materiais em Assets/Materials/XBot).
//  4. Acessorios simples presos aos ossos (bandana, lenco, diadema,
//     capa, ombreiras) SEM embutir arma na malha.
//  5. Armas separadas (Assets/Models/Armas/*.obj) nos sockets
//     Arma_D/Arma_E/Arma_Costas/Arma_Livro presos as maos/costas —
//     equipar/desequipar continua mostrando/escondendo (InventorySystem).
//  6. Raiz com HumanoidAnimator (animacao por codigo), Animator
//     Humanoid sem controller (pronto p/ clips Mixamo futuros),
//     CharacterController 1,8 x 0,35 e CameraPivot atras.
// Salva nos MESMOS caminhos do rig limpo: Assets/Prefabs/<Nome>.prefab e
// Assets/Resources/Prefabs/Heroes/<id>.prefab.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class XBotBuilderEditor
{
    const string FbxPath = "Assets/Models/XBot/X_Bot.fbx";

    static readonly string[] Characters =
        { "francisco", "thiago", "paulo", "francisca", "timoteo", "base" };

    // Cores fixas: corpo (Beta_Surface) e juntas (Beta_Joints).
    static void Colors(string c, out Color corpo, out Color juntas)
    {
        switch (c)
        {
            case "francisco": corpo = new Color(0.95f, 0.72f, 0.18f); juntas = new Color(0.93f, 0.93f, 0.96f); break;
            case "thiago":    corpo = new Color(0.68f, 0.13f, 0.13f); juntas = new Color(0.12f, 0.12f, 0.15f); break;
            case "paulo":     corpo = new Color(0.47f, 0.26f, 0.78f); juntas = new Color(0.13f, 0.11f, 0.18f); break;
            case "francisca": corpo = new Color(0.15f, 0.56f, 0.31f); juntas = new Color(0.08f, 0.30f, 0.18f); break;
            case "timoteo":   corpo = new Color(0.42f, 0.19f, 0.62f); juntas = new Color(0.72f, 0.16f, 0.20f); break;
            default:          corpo = new Color(0.87f, 0.66f, 0.26f); juntas = new Color(0.80f, 0.83f, 0.88f); break;
        }
    }

    struct WeaponDef
    {
        public string Char, File, Bone, Name;
        public Vector3 Pos, Euler;
        public WeaponDef(string c, string f, string b, string n, Vector3 p, Vector3 e)
        { Char = c; File = f; Bone = b; Name = n; Pos = p; Euler = e; }
    }

    // Arma separada: osso mixamorig pai + socket com o mesmo nome de
    // antes (Arma_D etc.), entao o inventario nao muda nada.
    static readonly WeaponDef[] Weapons =
    {
        new WeaponDef("francisco", "francisco_espada", "RightHand", "Arma_D", new Vector3(0f, -0.03f, 0.03f), Vector3.zero),
        new WeaponDef("francisco", "francisco_escudo", "LeftHand", "Arma_E", new Vector3(0f, 0.05f, 0.10f), Vector3.zero),
        new WeaponDef("thiago", "thiago_espadao", "Spine2", "Arma_Costas", new Vector3(0f, -0.05f, -0.27f), new Vector3(0f, 0f, 35f)),
        new WeaponDef("paulo", "paulo_violao", "Spine2", "Arma_Costas", new Vector3(0f, -0.10f, -0.26f), new Vector3(0f, 0f, -20f)),
        new WeaponDef("francisca", "francisca_cajado", "RightHand", "Arma_D", new Vector3(0f, -0.03f, 0.05f), Vector3.zero),
        new WeaponDef("timoteo", "timoteo_cajado", "RightHand", "Arma_D", new Vector3(0f, -0.03f, 0.05f), Vector3.zero),
        new WeaponDef("timoteo", "timoteo_livro", "LeftHand", "Arma_Livro", new Vector3(0f, -0.05f, 0.09f), Vector3.zero),
        new WeaponDef("base", "base_espada", "RightHand", "Arma_D", new Vector3(0f, -0.03f, 0.03f), Vector3.zero),
    };

    [MenuItem("Destino Cruzado/Montar Personagens (X Bot)")]
    public static void BuildAllMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila do Paulo",
                "Pare o Play antes de montar.\n\nClique no botao Play para sair do modo de jogo e rode Destino Cruzado > Montar Tudo de novo.", "Entendi");
            return;
        }
        if (!TryBuildAll())
            Debug.LogError("[XBotBuilder] FBX nao encontrado: " + FbxPath +
                " — rode Destino Cruzado > Montar Personagens (Rig) p/ usar o rig limpo.");
    }

    // Retorna false se o FBX nao existir (RigBuilder usa o rig limpo).
    public static bool TryBuildAll()
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (asset == null) return false;
        ConfigureImporter();

        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Prefabs");
        EnsureFolder("Assets/Resources/Prefabs", "Heroes");
        EnsureFolder("Assets", "Materials");
        EnsureFolder("Assets/Materials", "XBot");

        foreach (string c in Characters)
            BuildCharacter(c, asset);

        AssetDatabase.Refresh();
        Debug.Log("X Bot pronto: 6 personagens no rig Mixamo Humanoid, armas separadas nos sockets.");
        return true;
    }

    static void ConfigureImporter()
    {
        ModelImporter importer = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
        if (importer == null) return;
        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Humanoid)
        { importer.animationType = ModelImporterAnimationType.Humanoid; changed = true; }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        { importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; changed = true; }
        if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
        { importer.materialImportMode = ModelImporterMaterialImportMode.None; changed = true; }
        if (!importer.importAnimation)
        { importer.importAnimation = true; changed = true; }
        if (changed)
        {
            importer.SaveAndReimport();
            Debug.Log("[XBotBuilder] Importador ajustado: Humanoid + avatar do modelo + sem materiais importados.");
        }
    }

    static void BuildCharacter(string c, GameObject asset)
    {
        GameObject root = new GameObject(char.ToUpper(c[0]) + c.Substring(1));
        root.AddComponent<HumanoidAnimator>();
        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.08f;

        GameObject modelo = new GameObject("Modelo");
        modelo.transform.SetParent(root.transform, false);

        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        if (inst == null) inst = Object.Instantiate(asset);
        inst.name = "X_Bot";
        inst.transform.SetParent(modelo.transform, false);
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localRotation = Quaternion.identity;
        inst.transform.localScale = Vector3.one;
        StripColliders(inst);

        // Animator Humanoid fica (avatar pronto p/ clips Mixamo), mas
        // sem controller: quem anima e o HumanoidAnimator por codigo.
        Animator animator = inst.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
        }

        // Mede altura real, escala p/ 1,80 m, pes em y=0, centro em xz=0.
        Bounds bounds = MeasureBounds(inst);
        float scale = bounds.size.y > 0.01f ? 1.8f / bounds.size.y : 1f;
        bool facesBack = FacesBack(inst);
        Quaternion flip = facesBack ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        inst.transform.localRotation = flip;
        Vector3 center = flip * new Vector3(bounds.center.x, 0f, bounds.center.z);
        inst.transform.localPosition = new Vector3(-center.x, -bounds.min.y, -center.z);
        modelo.transform.localScale = Vector3.one * scale;

        Tint(c, inst);
        AddAccessories(c, inst);
        AddWeapons(c, inst);

        GameObject cameraPivot = new GameObject("CameraPivot");
        cameraPivot.transform.SetParent(root.transform, false);
        cameraPivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        cameraPivot.transform.localRotation = Quaternion.identity;

        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/" + root.name + ".prefab");
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Prefabs/Heroes/" + c + ".prefab");
        Debug.Log("Prefab X Bot criado: " + c + " (escala do modelo " + scale.ToString("0.###") + ")");
        Object.DestroyImmediate(root);
    }

    static Bounds MeasureBounds(GameObject inst)
    {
        Bounds bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool first = true;
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        return bounds;
    }

    // Dedos do pe atras do quadril = modelo de costas p/ +Z.
    static bool FacesBack(GameObject inst)
    {
        Transform hips = FindBone(inst.transform, "Hips");
        Transform toe = FindBone(inst.transform, "LeftToeBase");
        if (hips == null || toe == null) return false;
        return toe.position.z < hips.position.z - 0.03f;
    }

    static Material MatAsset(string name, Color color)
    {
        string path = "Assets/Materials/XBot/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(MaterialAudit.PipelineShader()) { name = name, color = color };
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.shader = MaterialAudit.PipelineShader();
            m.color = color;
            EditorUtility.SetDirty(m);
        }
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        return m;
    }

    static void Tint(string c, GameObject inst)
    {
        Color corpo, juntas;
        Colors(c, out corpo, out juntas);
        Material matCorpo = MatAsset(c + "_corpo", corpo);
        Material matJuntas = MatAsset(c + "_juntas", juntas);
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            bool isJoints = r.gameObject.name.Contains("Joints");
            Material[] mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = isJoints ? matJuntas : matCorpo;
            r.sharedMaterials = mats;
        }
    }

    static Transform FindBone(Transform root, string suffix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            int i = n.IndexOf(':');
            if (i >= 0) n = n.Substring(i + 1);
            if (n == suffix) return t;
        }
        return null;
    }

    // Prende um objeto ao osso com deslocamento/tamanho em metros de
    // mundo (compensa a escala do FBX/embrulho), orientacao de mundo.
    static void Attach(Transform bone, GameObject go, Vector3 worldOffset,
        Vector3 worldScale, Vector3 worldEuler)
    {
        go.transform.SetParent(bone, false);
        Vector3 ls = bone.lossyScale;
        go.transform.localPosition = new Vector3(
            ls.x != 0f ? worldOffset.x / ls.x : 0f,
            ls.y != 0f ? worldOffset.y / ls.y : 0f,
            ls.z != 0f ? worldOffset.z / ls.z : 0f);
        go.transform.localRotation = Quaternion.Inverse(bone.rotation) *
            Quaternion.Euler(worldEuler);
        go.transform.localScale = new Vector3(
            ls.x != 0f ? worldScale.x / Mathf.Abs(ls.x) : 1f,
            ls.y != 0f ? worldScale.y / Mathf.Abs(ls.y) : 1f,
            ls.z != 0f ? worldScale.z / Mathf.Abs(ls.z) : 1f);
        StripColliders(go);
    }

    static void Detail(GameObject inst, string bone, string name, PrimitiveType type,
        Vector3 worldOffset, Vector3 worldScale, Color color, Vector3 worldEuler)
    {
        Transform parent = FindBone(inst.transform, bone);
        if (parent == null) return;
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.GetComponent<Renderer>().sharedMaterial = IslandBuilder.Mat(color);
        Attach(parent, g, worldOffset, worldScale, worldEuler);
    }

    // Acessorios por personagem (cores fixas). Arma NAO entra aqui.
    static void AddAccessories(string c, GameObject inst)
    {
        Color gold = new Color(0.95f, 0.72f, 0.18f);
        Color red = new Color(0.78f, 0.14f, 0.14f);
        Color silver = new Color(0.80f, 0.83f, 0.88f);
        switch (c)
        {
            case "francisco":
                Detail(inst, "Head", "Diadema dourado", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.17f, 0f), new Vector3(0.27f, 0.03f, 0.27f), gold, Vector3.zero);
                Detail(inst, "LeftArm", "Ombreira dourada E", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.30f, gold, Vector3.zero);
                Detail(inst, "RightArm", "Ombreira dourada D", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.30f, gold, Vector3.zero);
                Detail(inst, "Spine2", "Capa branca", PrimitiveType.Cube,
                    new Vector3(0f, -0.38f, -0.20f), new Vector3(0.56f, 0.95f, 0.05f),
                    new Color(0.94f, 0.94f, 0.97f), Vector3.zero);
                break;
            case "thiago":
                Detail(inst, "Head", "Bandana vermelha", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.16f, 0f), new Vector3(0.28f, 0.07f, 0.28f), red, Vector3.zero);
                Detail(inst, "LeftForeArm", "Bracadeira E", PrimitiveType.Cylinder,
                    new Vector3(-0.12f, 0f, 0f), new Vector3(0.17f, 0.07f, 0.17f), red, new Vector3(0f, 0f, 90f));
                Detail(inst, "RightForeArm", "Bracadeira D", PrimitiveType.Cylinder,
                    new Vector3(0.12f, 0f, 0f), new Vector3(0.17f, 0.07f, 0.17f), red, new Vector3(0f, 0f, 90f));
                break;
            case "paulo":
                Detail(inst, "Neck", "Lenco vermelho", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.03f, 0f), new Vector3(0.30f, 0.06f, 0.30f), red, Vector3.zero);
                Detail(inst, "Spine2", "Broche roxo", PrimitiveType.Sphere,
                    new Vector3(0f, 0.06f, 0.20f), Vector3.one * 0.12f,
                    new Color(0.62f, 0.30f, 1f), Vector3.zero);
                break;
            case "francisca":
                Detail(inst, "Head", "Diadema", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.17f, 0f), new Vector3(0.26f, 0.03f, 0.26f), gold, Vector3.zero);
                Detail(inst, "Head", "Gema verde", PrimitiveType.Sphere,
                    new Vector3(0f, 0.17f, 0.13f), Vector3.one * 0.10f,
                    new Color(0.15f, 0.95f, 0.45f), Vector3.zero);
                Detail(inst, "Spine2", "Manto verde", PrimitiveType.Cube,
                    new Vector3(0f, -0.38f, -0.20f), new Vector3(0.54f, 0.95f, 0.05f),
                    new Color(0.08f, 0.34f, 0.20f), Vector3.zero);
                break;
            case "timoteo":
                Detail(inst, "Spine2", "Acabamento vermelho", PrimitiveType.Cube,
                    new Vector3(0f, 0.10f, 0.19f), new Vector3(0.40f, 0.06f, 0.04f), red, Vector3.zero);
                Detail(inst, "Head", "Diadema roxo", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.17f, 0f), new Vector3(0.26f, 0.03f, 0.26f),
                    new Color(0.42f, 0.19f, 0.62f), Vector3.zero);
                break;
            case "base":
                Detail(inst, "Spine2", "Capa vermelha", PrimitiveType.Cube,
                    new Vector3(0f, -0.38f, -0.20f), new Vector3(0.56f, 0.95f, 0.05f), red, Vector3.zero);
                Detail(inst, "LeftArm", "Ombreira prateada E", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.28f, silver, Vector3.zero);
                Detail(inst, "RightArm", "Ombreira prateada D", PrimitiveType.Sphere,
                    Vector3.zero, Vector3.one * 0.28f, silver, Vector3.zero);
                break;
        }
    }

    static void AddWeapons(string c, GameObject inst)
    {
        foreach (WeaponDef w in Weapons)
        {
            if (w.Char != c) continue;
            string path = "Assets/Models/Armas/" + w.File + ".obj";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Transform bone = FindBone(inst.transform, w.Bone);
            if (asset == null || bone == null)
            {
                Debug.LogWarning("[XBotBuilder] Arma/osso nao encontrado: " + path + " / " + w.Bone);
                continue;
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            if (go == null) go = Object.Instantiate(asset);
            go.name = w.Name;
            ObjMaterialFix.Fix(go, path); // v24: sem textura bugada/magenta
            Attach(bone, go, w.Pos, Vector3.one, w.Euler);
        }
    }

    static void StripColliders(GameObject go)
    {
        foreach (Collider col in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
