using System;
using System.Collections.Generic;
using UnityEngine;

namespace SagaRPG
{
    // Inventário de um personagem: mochila, equipamento e modelos 3D.
    public class Inventario : MonoBehaviour
    {
        public string personagem = "Paulo";

        public readonly List<ItemSaga> mochila = new List<ItemSaga>();
        readonly Dictionary<Slot, ItemSaga> equipados = new Dictionary<Slot, ItemSaga>();
        readonly Dictionary<Slot, List<GameObject>> modelos = new Dictionary<Slot, List<GameObject>>();
        readonly Dictionary<string, Transform> ossos = new Dictionary<string, Transform>();
        readonly Dictionary<string, Vector3> repouso = new Dictionary<string, Vector3>();

        public event Action AoMudar;

        void Start()
        {
            MontarCorpo();

            // Para testes, todos começam com todos os próprios itens.
            foreach (var item in CatalogoItens.Todos)
                if (item.dono == personagem) AdicionarItem(item.id);

            foreach (Slot slot in Enum.GetValues(typeof(Slot)))
            {
                string chave = Chave(slot);
                string padrao = personagem + "_" + slot + "_Padrao";
                string id = PlayerPrefs.GetString(chave, padrao);
                var item = mochila.Find(i => i.id == id);
                if (item != null) Equipar(item);
            }
        }

        // Use este método quando o personagem pegar um item no jogo.
        public bool AdicionarItem(string id)
        {
            var item = CatalogoItens.Buscar(id);
            if (item == null || item.dono != personagem || mochila.Contains(item)) return false;
            mochila.Add(item);
            Avisar();
            return true;
        }

        public bool RemoverItem(string id)
        {
            var item = mochila.Find(i => i.id == id);
            if (item == null) return false;
            if (Equipado(item.slot) == item) Desequipar(item.slot);
            mochila.Remove(item);
            Avisar();
            return true;
        }

        public ItemSaga Equipado(Slot slot)
        {
            ItemSaga item;
            return equipados.TryGetValue(slot, out item) ? item : null;
        }

        public void Equipar(ItemSaga item)
        {
            if (item == null || !mochila.Contains(item)) return;
            Retirar(item.slot);
            equipados[item.slot] = item;
            modelos[item.slot] = CriarPecas(item);
            PlayerPrefs.SetString(Chave(item.slot), item.id);
            Avisar();
        }

        public void Desequipar(Slot slot)
        {
            Retirar(slot);
            PlayerPrefs.SetString(Chave(slot), "");
            Avisar();
        }

        public int Ataque { get { return Somar(i => i.ataque); } }
        public int Defesa { get { return Somar(i => i.defesa); } }
        public int Mana { get { return Somar(i => i.mana); } }

        int Somar(Func<ItemSaga, int> valor)
        {
            int total = 0;
            foreach (var item in equipados.Values) total += valor(item);
            return total;
        }

        void Retirar(Slot slot)
        {
            List<GameObject> pecas;
            if (modelos.TryGetValue(slot, out pecas))
                foreach (var peca in pecas) Destroy(peca);
            modelos.Remove(slot);
            equipados.Remove(slot);
        }

        // Osso do personagem, para animar por código: Osso("Cabeca"), Osso("Mao_D")...
        public Transform Osso(string nome)
        {
            Transform osso;
            return ossos.TryGetValue(nome, out osso) ? osso : null;
        }

        void MontarCorpo()
        {
            var prefab = Carregar(personagem + "_Corpo");
            if (prefab == null) return;
            var corpo = Instantiate(prefab, transform, false);
            corpo.name = "Corpo";
            // Guarda a posição de cada osso em repouso, antes de qualquer animação.
            foreach (var t in corpo.GetComponentsInChildren<Transform>())
            {
                ossos[t.name] = t;
                repouso[t.name] = transform.InverseTransformPoint(t.position);
            }
        }

        List<GameObject> CriarPecas(ItemSaga item)
        {
            var pecas = new List<GameObject>();
            foreach (var nome in item.ossos)
            {
                var osso = Osso(nome);
                var prefab = Carregar(item.id + "__" + nome);
                if (osso == null || prefab == null) continue;
                // A peça vira filha do osso e passa a acompanhar a animação.
                var peca = Instantiate(prefab, osso, false);
                peca.transform.localPosition = -repouso[nome];
                peca.name = item.id;
                pecas.Add(peca);
            }
            return pecas;
        }

        GameObject Carregar(string id)
        {
            string caminho = "Saga/" + personagem + "/" + id;
            var prefab = Resources.Load<GameObject>(caminho);
            if (prefab == null) Debug.LogError("Modelo não encontrado em Resources: " + caminho);
            return prefab;
        }

        string Chave(Slot slot) { return "saga_" + personagem + "_" + slot; }

        void Avisar() { if (AoMudar != null) AoMudar(); }
    }
}
