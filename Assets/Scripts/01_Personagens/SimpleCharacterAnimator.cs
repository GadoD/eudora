// SimpleCharacterAnimator.cs — animação por código do rig limpo (v22).
// Hierarquia de ossos (montada por RigBuilderEditor / Montar Tudo):
//   Quadril > Tronco > Pescoco > Cabeca
//   Tronco > Braco_E > Antebraco_E > Mao_E > Arma_E (socket)
//   Tronco > Braco_D > Antebraco_D > Mao_D > Arma_D (socket)
//   Tronco > Capa
//   Quadril > Coxa_E > Canela_E > Pe_E ; Coxa_D > Canela_D > Pe_D
//   Quadril > Robe (Francisca/Timóteo)
// Todas as rotações de repouso são identidade e a escala é 1: girar um
// osso no eixo X balança o membro para frente/trás (negativo = frente).
// API: SetMoving(bool), PlayAttack(), PlayCast(bool), PlayJump().
using UnityEngine;

public class SimpleCharacterAnimator : MonoBehaviour
{
    public Transform Quadril, Tronco, Cabeca, Capa, Robe;
    public Transform Braco_E, Antebraco_E, Mao_E;
    public Transform Braco_D, Antebraco_D, Mao_D;
    public Transform Coxa_E, Canela_E, Coxa_D, Canela_D;

    [Header("Ajustes")]
    public bool IsMoving;
    public float WalkSpeed = 8f;
    public float SwingAmount = 35f; // graus

    float _phase, _attackT = -1f, _castT = -1f, _jumpT = -1f;
    bool _castBoth;
    Vector3 _quadrilBase;

    void Awake()
    {
        Quadril = Find("Quadril"); Tronco = Find("Tronco"); Cabeca = Find("Cabeca");
        Capa = Find("Capa"); Robe = Find("Robe");
        Braco_E = Find("Braco_E"); Antebraco_E = Find("Antebraco_E"); Mao_E = Find("Mao_E");
        Braco_D = Find("Braco_D"); Antebraco_D = Find("Antebraco_D"); Mao_D = Find("Mao_D");
        Coxa_E = Find("Coxa_E"); Canela_E = Find("Canela_E");
        Coxa_D = Find("Coxa_D"); Canela_D = Find("Canela_D");
        if (Quadril != null) _quadrilBase = Quadril.localPosition;
    }

    Transform Find(string nome)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return null;
    }

    public virtual void SetMoving(bool moving) { IsMoving = moving; }
    public virtual void PlayAttack() { if (_attackT < 0f) _attackT = 0f; }
    public virtual void PlayCast(bool bothArms = false) { _castT = 0f; _castBoth = bothArms; }
    public virtual void PlayJump() { if (_jumpT < 0f) _jumpT = 0f; }

    static void Rot(Transform t, float x, float y = 0f, float z = 0f)
    {
        if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
    }

    protected virtual void Update()
    {
        float attack = 0f, cast = 0f, jump = 0f;
        if (_attackT >= 0f)
        {
            _attackT += Time.deltaTime;
            float k = _attackT / 0.45f;
            if (k >= 1f) _attackT = -1f; else attack = -160f * Mathf.Sin(k * Mathf.PI);
        }
        if (_castT >= 0f)
        {
            _castT += Time.deltaTime;
            float k = _castT / 0.6f;
            if (k >= 1f) _castT = -1f; else cast = -150f * Mathf.Sin(k * Mathf.PI);
        }
        if (_jumpT >= 0f)
        {
            _jumpT += Time.deltaTime;
            float k = _jumpT / 0.5f;
            if (k >= 1f) _jumpT = -1f; else jump = Mathf.Sin(k * Mathf.PI);
        }

        float s = 0f, c = 0f;
        if (IsMoving)
        {
            _phase += Time.deltaTime * WalkSpeed;
            s = Mathf.Sin(_phase);
            c = Mathf.Cos(_phase);
        }
        float breath = IsMoving ? 0f : Mathf.Sin(Time.time * 2f) * 2f;
        float swing = SwingAmount;

        // Braços: balanço oposto às pernas do mesmo lado; ataque/cast no direito.
        Rot(Braco_E, s * swing + (_castBoth ? cast : 0f) - jump * 40f, 0f, 4f);
        Rot(Braco_D, -s * swing + attack + cast - jump * 40f, 0f, -4f);
        Rot(Antebraco_E, -18f - Mathf.Max(0f, s) * 25f + (_castBoth ? cast * 0.25f : 0f));
        Rot(Antebraco_D, -18f - Mathf.Max(0f, -s) * 25f + attack * 0.3f + cast * 0.25f);
        Rot(Mao_E, -6f);
        Rot(Mao_D, -6f + attack * 0.2f);

        // Pernas: coxa balança, canela dobra só quando a perna volta.
        Rot(Coxa_E, -s * swing - jump * 45f);
        Rot(Coxa_D, s * swing - jump * 45f);
        Rot(Canela_E, Mathf.Max(0f, c) * 40f * (IsMoving ? 1f : 0f) + jump * 65f);
        Rot(Canela_D, Mathf.Max(0f, -c) * 40f * (IsMoving ? 1f : 0f) + jump * 65f);

        Rot(Tronco, (IsMoving ? 5f : breath) + cast * 0.08f, s * 5f);
        Rot(Cabeca, -breath * 0.5f, IsMoving ? 0f : Mathf.Sin(Time.time * 0.5f) * 7f);
        Rot(Capa, 8f + Mathf.Abs(s) * 10f + jump * 25f + breath);
        Rot(Robe, 4f + Mathf.Abs(s) * 6f, 0f, s * 3f);

        if (Quadril != null)
            Quadril.localPosition = _quadrilBase +
                Vector3.up * (IsMoving ? Mathf.Abs(Mathf.Sin(_phase)) * 0.035f : 0f);
    }
}
