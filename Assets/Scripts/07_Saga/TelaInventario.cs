using UnityEngine;

namespace SagaRPG
{
    // Coloque em um objeto vazio e aperte Play. Tecla I abre e fecha.
    public class TelaInventario : MonoBehaviour
    {
        public bool aberto = true;
        public bool ajustarCamera = true;

        readonly string[] nomes = { "Paulo", "Timoteo", "Thiago", "Francisco", "Francisca" };
        Inventario[] inventarios;
        int atual;
        Vector2 rolagem;

        void Awake()
        {
            inventarios = new Inventario[nomes.Length];
            for (int i = 0; i < nomes.Length; i++)
            {
                var objeto = new GameObject(nomes[i]);
                objeto.transform.SetParent(transform, false);
                objeto.transform.localPosition = new Vector3((i - 2) * 1.3f, 0f, 0f);
                // Os modelos olham para +Z; gira para ficarem de frente para a câmera.
                objeto.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                inventarios[i] = objeto.AddComponent<Inventario>();
                inventarios[i].personagem = nomes[i];
            }

            var camera = Camera.main;
            if (ajustarCamera && camera != null)
            {
                camera.transform.position = transform.position + new Vector3(1.3f, 1.2f, -6.5f);
                camera.transform.rotation = Quaternion.identity;
            }
        }

        void OnGUI()
        {
            var tecla = Event.current;
            if (tecla.type == EventType.KeyDown && tecla.keyCode == KeyCode.I) aberto = !aberto;
            if (!aberto)
            {
                GUI.Label(new Rect(10, 10, 300, 24), "Pressione I para abrir o inventário");
                return;
            }

            GUILayout.BeginArea(new Rect(10, 10, 360, Screen.height - 20), GUI.skin.box);
            atual = GUILayout.SelectionGrid(atual, nomes, 3);
            var inv = inventarios[atual];

            GUILayout.Space(8);
            GUILayout.Label("Ataque " + inv.Ataque + "   Defesa " + inv.Defesa + "   Mana " + inv.Mana);

            GUILayout.Space(8);
            GUILayout.Label("EQUIPADO");
            foreach (Slot slot in System.Enum.GetValues(typeof(Slot)))
            {
                var item = inv.Equipado(slot);
                GUILayout.BeginHorizontal();
                GUILayout.Label(slot + ": " + (item != null ? item.nome : "vazio"));
                if (item != null && GUILayout.Button("Tirar", GUILayout.Width(60))) inv.Desequipar(slot);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("MOCHILA");
            rolagem = GUILayout.BeginScrollView(rolagem);
            foreach (var item in inv.mochila)
            {
                bool emUso = inv.Equipado(item.slot) == item;
                GUILayout.BeginHorizontal();
                GUILayout.Label(item.nome + "  (A" + item.ataque + " D" + item.defesa + " M" + item.mana + ")");
                GUI.enabled = !emUso;
                if (GUILayout.Button(emUso ? "Em uso" : "Equipar", GUILayout.Width(70))) inv.Equipar(item);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
