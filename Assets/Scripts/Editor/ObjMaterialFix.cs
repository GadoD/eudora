// ObjMaterialFix.cs — v24: materiais dos .obj sem textura bugada.
// O importador da Unity pode gerar material com shader do pipeline
// errado (magenta no URP) a partir do .mtl. Aqui o Montar Tudo atribui
// material ASSET proprio (Assets/Materials/Auto/mat_RRGGBB.mat) com o
// shader certo pro pipeline e a cor que esta no nome do material,
// seguindo a ordem dos usemtl do .obj (ordem das submalhas).
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ObjMaterialFix
{
    static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

    static Material AssetFor(string matName)
    {
        if (Cache.TryGetValue(matName, out Material cached) && cached != null) return cached;
        if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Auto"))
            AssetDatabase.CreateFolder("Assets/Materials", "Auto");
        string path = "Assets/Materials/Auto/" + matName + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Color color = Color.white;
        MaterialAudit.TryParseMatColor(matName, out color);
        if (m == null)
        {
            m = new Material(MaterialAudit.PipelineShader()) { name = matName, color = color };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            // Garante shader do pipeline atual + cor do nome.
            m.shader = MaterialAudit.PipelineShader();
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
        }
        Cache[matName] = m;
        return m;
    }

    static List<string> UsemtlOrder(string objPath)
    {
        List<string> order = new List<string>();
        try
        {
            foreach (string line in System.IO.File.ReadAllLines(objPath))
            {
                string t = line.Trim();
                if (!t.StartsWith("usemtl ")) continue;
                string name = t.Substring(7).Trim();
                if (!order.Contains(name)) order.Add(name);
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[ObjMaterialFix] Nao li " + objPath + ": " + e.Message);
        }
        return order;
    }

    // Atribui os materiais certos a todos os renderers do objeto instanciado.
    public static void Fix(GameObject inst, string objPath)
    {
        if (inst == null) return;
        List<string> order = UsemtlOrder(objPath);
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) continue;
            for (int i = 0; i < mats.Length; i++)
            {
                string name = null;
                if (mats[i] != null && MaterialAudit.TryParseMatColor(mats[i].name, out Color _))
                    name = mats[i].name.Replace(" (Instance)", "").Trim();
                else if (i < order.Count) name = order[i];
                else if (order.Count > 0) name = order[order.Count - 1];
                if (name != null) mats[i] = AssetFor(name);
            }
            r.sharedMaterials = mats;
        }
    }
}
#endif
