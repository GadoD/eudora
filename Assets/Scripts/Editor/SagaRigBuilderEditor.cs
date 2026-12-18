// SagaRigBuilderEditor.cs — monta os prefabs com os FBX SagaRPG dentro da Unity.
// Coloque este arquivo em Assets/Scripts/Editor/.
// Depois, no menu da Unity: Destino Cruzado > Montar Personagens (Saga FBX).
// O que ele faz, por personagem (Francisco, Timoteo, Thiago, Paulo, Francisca):
//  1. Ajusta o importador do FBX em Assets/Opcional_Saga_NAO_USADO/Personagens_com_rig/
//     para animação Generic (o rig é rígido; Humanoid/Mixamo não foram preparados).
//  2. Instancia o FBX, adiciona SagaCharacterAnimator + CharacterController.
//  3. Cria um filho vazio "CameraPivot" em (0, 1.6, 0) — o PlayerController
//     procura este filho (e cria um em runtime se não existir).
//  4. Salva o prefab em Assets/Prefabs/Saga/<id>.prefab e também em
//     Assets/Resources/Prefabs/Saga/<id>.prefab (o GameManager carrega por
//     Resources.Load e prefere o Saga ao OBJ quando ele existe).
// O Herói Base NÃO tem FBX e continua usando o modelo OBJ/rig atual.
// Os FBX já vêm com o equipamento padrão; as peças dos 4 conjuntos de
// armadura (Padrao, Viajante, Batalha, Reliquia) ficam em
// Assets/Resources/Saga/<Personagem>/ e são carregadas em runtime pelo
// Inventario.cs (namespace SagaRPG).
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class SagaRigBuilderEditor
{
    static readonly string[] Characters = { "francisco", "timoteo", "thiago", "paulo", "francisca" };

    [MenuItem("Destino Cruzado/OPCIONAL Montar Personagens (Saga FBX antigo)")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Vila do Paulo",
                "Pare o Play antes de montar.\n\nClique no botao Play para sair do modo de jogo e rode Destino Cruzado > Montar Tudo de novo.", "Entendi");
            return;
        }
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "Saga");
        EnsureFolder("Assets", "Resources");
        EnsureFolder("Assets/Resources", "Prefabs");
        EnsureFolder("Assets/Resources/Prefabs", "Saga");

        foreach (string id in Characters)
        {
            string nome = char.ToUpper(id[0]) + id.Substring(1);
            string fbxPath = "Assets/Opcional_Saga_NAO_USADO/Personagens_com_rig/" + nome + ".fbx";

            // Animação Generic (rig rígido; Humanoid não foi preparado).
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer != null && importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.SaveAndReimport();
                Debug.Log("Importador ajustado para Generic: " + fbxPath);
            }

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null)
            {
                Debug.LogError("[SagaRigBuilder] FBX não encontrado: " + fbxPath);
                continue;
            }

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            if (root == null) root = Object.Instantiate(asset);
            root.name = nome;
            root.AddComponent<SagaCharacterAnimator>();
            root.AddComponent<CharacterController>();

            // Pivô da câmera: o PlayerController procura este filho.
            GameObject cameraPivot = new GameObject("CameraPivot");
            cameraPivot.transform.SetParent(root.transform, false);
            cameraPivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            cameraPivot.transform.localRotation = Quaternion.identity;

            string prefabPath = "Assets/Prefabs/Saga/" + id + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Debug.Log("Prefab Saga criado: " + prefabPath);

            string resPath = "Assets/Resources/Prefabs/Saga/" + id + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(root, resPath);
            Debug.Log("Prefab Saga criado: " + resPath);

            Object.DestroyImmediate(root);
        }

        AssetDatabase.Refresh();
        Debug.Log("Personagens Saga prontos. Prefabs em Assets/Prefabs/Saga/ e Assets/Resources/Prefabs/Saga/ — depois rode Destino Cruzado > Montar Tudo.");
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
