using UnityEngine;

// Numero de dano flutuante: sobe, encara a camera e some.
// Nao e barra de vida, so mostra quanto HP o golpe tirou.
public class DamageNumber : MonoBehaviour
{
    float _t;

    public static void Spawn(Vector3 pos, float amount)
    {
        Spawn(pos, amount, new Color(1f, 0.85f, 0.25f));
    }

    public static void Spawn(Vector3 pos, float amount, Color color)
    {
        GameObject go = new GameObject("Dano " + Mathf.RoundToInt(amount));
        go.transform.position = pos + Vector3.up * 2.1f;
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = "-" + Mathf.RoundToInt(amount);
        text.fontSize = 64;
        text.characterSize = 0.09f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        go.AddComponent<DamageNumber>();
    }

    void Update()
    {
        _t += Time.deltaTime;
        transform.position += Vector3.up * Time.deltaTime * 1.4f;
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
        if (_t >= 0.85f) Destroy(gameObject);
    }
}
