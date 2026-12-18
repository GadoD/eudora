using System.Collections.Generic;
using UnityEngine;

// v24: auditoria/conserto de materiais ("texturas bugadas").
// Os .obj usam materiais mat_RRGGBB (cor no nome, .mtl completo), mas o
// material importado pela Unity pode vir com shader do pipeline errado
// (magenta/rosa no URP) ou material padrao cinza. Aqui todo renderer de
// personagem/monstro/arma com material mat_* ou shader de erro ganha um
// material proprio, com shader certo pro pipeline e a cor do nome.
// Material faltando/quebrado e logado UMA vez no Console.
public static class MaterialAudit
{
    static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
    static readonly HashSet<string> Logged = new HashSet<string>();

    public static Shader PipelineShader()
    {
        Shader s = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
        if (s == null) s = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
        return s;
    }

    public static bool TryParseMatColor(string name, out Color color)
    {
        color = Color.white;
        if (string.IsNullOrEmpty(name)) return false;
        string n = name.Replace(" (Instance)", "").Trim();
        if (!n.StartsWith("mat_") || n.Length < 10) return false;
        string hex = n.Substring(4, 6);
        if (!int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out int v)) return false;
        color = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);
        return true;
    }

    public static Material ForColor(string key, Color color)
    {
        if (Cache.TryGetValue(key, out Material m) && m != null) return m;
        m = new Material(PipelineShader()) { name = key, color = color };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        Cache[key] = m;
        return m;
    }

    static bool IsBroken(Material m)
    {
        if (m == null) return true;
        if (m.shader == null) return true;
        string sn = m.shader.name;
        return sn.Contains("InternalError") || sn.Contains("Hidden/");
    }

    // Conserta todos os renderers da hierarquia. Retorna quantos trocou.
    public static int FixHierarchy(GameObject root)
    {
        if (root == null) return 0;
        int fixedCount = 0;
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            if (mats == null || mats.Length == 0) continue;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m != null && TryParseMatColor(m.name, out Color c))
                {
                    // Material do OBJ: recria com shader do pipeline + cor do nome.
                    Material good = ForColor(m.name.Replace(" (Instance)", "").Trim(), c);
                    if (m != good) { mats[i] = good; changed = true; fixedCount++; }
                }
                else if (IsBroken(m))
                {
                    string key = "fallback_" + r.gameObject.name;
                    if (Logged.Add(key))
                        Debug.LogWarning("[MaterialAudit] Material quebrado/faltando em '" +
                            r.gameObject.name + "' — usando cor de reserva (nunca magenta).");
                    mats[i] = ForColor(key, new Color(0.75f, 0.72f, 0.68f));
                    changed = true; fixedCount++;
                }
            }
            if (changed) r.sharedMaterials = mats;
        }
        return fixedCount;
    }
}
