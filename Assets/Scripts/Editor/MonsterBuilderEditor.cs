// MonsterBuilderEditor.cs — monta os prefabs dos monstros dentro da Unity.
// Coloque este arquivo em Assets/Scripts/Editor/ (ao lado do RigBuilderEditor.cs).
// Depois, no menu da Unity: Destino Cruzado > Montar Monstros.
// O que ele faz, por monstro (25 tipos, modelos em Assets/Models/Monsters/):
//  1. Carrega o .obj de Assets/Models/Monsters/<tipo>.obj e instancia.
//  2. Adiciona o componente EnemyAI (sem configurar campos — o runtime
//     configura hp, dano, velocidade etc. quando faz o spawn).
//  3. Salva o prefab em Assets/Resources/Prefabs/Monsters/<tipo>.prefab,
//     pronto para o runtime carregar com Resources.Load.
// Os .obj já vêm com origem no chão e frente em +Z, na altura aproximada h.
// Os materiais vêm do monsters.mtl, que a Unity importa junto com cada .obj.
// Para regenerar os modelos: python3 generate_monsters.py (na pasta
// Assets/Models/Monsters/) e depois rode este menu de novo.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class MonsterBuilderEditor
{
    static readonly string[] Types =
    {
        "slime", "goblin", "knight", "morcego", "lobo", "orc", "golem",
        "colosso", "dragao", "rainha", "reitroll", "esqueleto", "bruxa",
        "aranha", "troll", "javali", "serpente", "minotauro",
        "necromante", "golemgelo", "vampiro", "hidra", "lich",
        "fenix", "tita"
    };

    [MenuItem("Destino Cruzado/Montar Monstros")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila do Paulo",
                "Pare o Play antes de montar.\n\nClique no botao Play para sair do modo de jogo e rode Destino Cruzado > Montar Tudo de novo.", "Entendi");
            return;
        }
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Prefabs");
        EnsureFolder("Assets/Resources/Prefabs", "Monsters");

        int built = 0;
        foreach (string t in Types)
        {
            string path = "Assets/Models/Monsters/" + t + ".obj";
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning("Monstro não encontrado: " + path +
                    " — rode generate_monsters.py e tente de novo.");
                continue;
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            if (inst == null) inst = Object.Instantiate(asset);
            inst.name = char.ToUpper(t[0]) + t.Substring(1);
            ObjMaterialFix.Fix(inst, path); // v24: sem textura bugada/magenta

            // O runtime configura os campos; aqui só garantimos o componente.
            inst.AddComponent<EnemyAI>();


            string prefabPath = "Assets/Resources/Prefabs/Monsters/" + t + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(inst, prefabPath);
            Object.DestroyImmediate(inst);
            built++;
            Debug.Log("Prefab de monstro criado: " + prefabPath);
        }

        AssetDatabase.Refresh();
        Debug.Log("Monstros prontos: " + built + "/" + Types.Length +
            " prefabs em Assets/Resources/Prefabs/Monsters/.");
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
