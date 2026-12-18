using UnityEngine;

namespace SagaRPG
{
    // Arraste para um personagem e aperte Play: balança braços e pernas.
    public class TesteDeRig : MonoBehaviour
    {
        public float velocidade = 5f;
        public float angulo = 30f;

        void LateUpdate()
        {
            float a = Mathf.Sin(Time.time * velocidade) * angulo;
            Girar("Coxa_E", a);
            Girar("Coxa_D", -a);
            Girar("Braco_E", -a);
            Girar("Braco_D", a);
            Girar("Canela_E", Mathf.Max(0f, -a));
            Girar("Canela_D", Mathf.Max(0f, a));
        }

        void Girar(string nome, float graus)
        {
            foreach (var osso in GetComponentsInChildren<Transform>())
                if (osso.name == nome) osso.localRotation = Quaternion.Euler(graus, 0f, 0f);
        }
    }
}
