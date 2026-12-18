// SagaCharacterAnimator.cs — animação básica dos ossos do FBX SagaRPG.
// Mesma API pública do SimpleCharacterAnimator: SetMoving(bool), PlayAttack(),
// PlayJump(). Funciona com os prefabs montados por SagaRigBuilderEditor.cs,
// que instanciam os FBX de OPCIONAL_Saga_NAO_COPIAR_PARA_ASSETS/Personagens_com_rig/ (aposentado na v22).
// Ossos (em português, buscados recursivamente — no FBX eles são aninhados):
// Quadril > Tronco > Pescoco > Cabeca; Braco_E/D > Antebraco_E/D > Mao_E/D;
// Capa (filha do Tronco); Coxa_E/D > Canela_E/D > Pe_E/D.
// Andar, parado (respiração), ataque e pulo são feitos só girando os ossos,
// com os mesmos valores/tempos do SimpleCharacterAnimator (balanço 0.6 rad,
// ataque 0.45 s com -2.2 rad no braço direito, pulo 0.5 s com 0.7 rad).
// Como o FBX pode ter rotações de repouso diferentes de zero, cada osso
// guarda sua rotação inicial e a animação é aplicada como um delta sobre
// ela — o repouso nunca é perdido. Osso inexistente é ignorado em silêncio.
using UnityEngine;

public class SagaCharacterAnimator : MonoBehaviour
{
    [Header("Ossos do FBX (preenchidos sozinhos se estiverem vazios)")]
    public Transform Tronco;
    public Transform Cabeca;
    public Transform Braco_E;
    public Transform Braco_D;
    public Transform Antebraco_D;
    public Transform Capa;
    public Transform Coxa_E;
    public Transform Coxa_D;
    public Transform Canela_E;
    public Transform Canela_D;

    [Header("Ajustes")]
    public bool IsMoving;
    public float WalkSpeed = 8f;
    public float SwingAmount = 0.6f;

    float walkPhase;
    float attackT = -1f;
    float jumpT = -1f;
    float castT = -1f;
    bool castBoth;

    Quaternion _baseTronco = Quaternion.identity;
    Quaternion _baseCabeca = Quaternion.identity;
    Quaternion _baseBracoE = Quaternion.identity;
    Quaternion _baseBracoD = Quaternion.identity;
    Quaternion _baseAntebracoD = Quaternion.identity;
    Quaternion _baseCapa = Quaternion.identity;
    Quaternion _baseCoxaE = Quaternion.identity;
    Quaternion _baseCoxaD = Quaternion.identity;
    Quaternion _baseCanelaE = Quaternion.identity;
    Quaternion _baseCanelaD = Quaternion.identity;

    void Awake()
    {
        // Busca recursiva: no FBX os ossos são aninhados (Quadril > Tronco...).
        if (Tronco == null) Tronco = FindDeep("Tronco");
        if (Cabeca == null) Cabeca = FindDeep("Cabeca");
        if (Braco_E == null) Braco_E = FindDeep("Braco_E");
        if (Braco_D == null) Braco_D = FindDeep("Braco_D");
        if (Antebraco_D == null) Antebraco_D = FindDeep("Antebraco_D");
        if (Capa == null) Capa = FindDeep("Capa");
        if (Coxa_E == null) Coxa_E = FindDeep("Coxa_E");
        if (Coxa_D == null) Coxa_D = FindDeep("Coxa_D");
        if (Canela_E == null) Canela_E = FindDeep("Canela_E");
        if (Canela_D == null) Canela_D = FindDeep("Canela_D");

        _baseTronco = BaseOf(Tronco);
        _baseCabeca = BaseOf(Cabeca);
        _baseBracoE = BaseOf(Braco_E);
        _baseBracoD = BaseOf(Braco_D);
        _baseAntebracoD = BaseOf(Antebraco_D);
        _baseCapa = BaseOf(Capa);
        _baseCoxaE = BaseOf(Coxa_E);
        _baseCoxaD = BaseOf(Coxa_D);
        _baseCanelaE = BaseOf(Canela_E);
        _baseCanelaD = BaseOf(Canela_D);
    }

    Transform FindDeep(string nome)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return null;
    }

    static Quaternion BaseOf(Transform t)
    {
        return t != null ? t.localRotation : Quaternion.identity;
    }

    public void SetMoving(bool moving) { IsMoving = moving; }

    public void PlayAttack()
    {
        if (attackT < 0f) attackT = 0f;
    }

    // Levantar cajado/arma; bothArms = 5º poder ou épico/lendário.
    public void PlayCast(bool bothArms = false)
    {
        castT = 0f;
        castBoth = bothArms;
    }

    public void PlayJump()
    {
        if (jumpT < 0f) jumpT = 0f;
    }

    static void Rot(Transform t, Quaternion baseRot, float x, float y, float z)
    {
        if (t != null) t.localRotation = baseRot * Quaternion.Euler(x, y, z);
    }

    void Update()
    {
        float t = Time.time;

        // --- ataque: braço direito levanta e desce em 0,45 s ---
        float armRAttack = 0f;
        if (attackT >= 0f)
        {
            attackT += Time.deltaTime;
            float k = attackT / 0.45f;
            if (k >= 1f) { attackT = -1f; }
            else armRAttack = -Mathf.Sin(k * Mathf.PI) * 2.2f;
        }

        // --- poder: os dois bracos sobem em 0,6 s ---
        float armCast = 0f;
        if (castT >= 0f)
        {
            castT += Time.deltaTime;
            float k = castT / 0.6f;
            if (k >= 1f) castT = -1f;
            else armCast = -Mathf.Sin(k * Mathf.PI) * 2.6f;
        }

        // --- pulo: pernas encolhem em 0,5 s ---
        float legJump = 0f;
        float kneeJump = 0f;
        if (jumpT >= 0f)
        {
            jumpT += Time.deltaTime;
            float k = jumpT / 0.5f;
            if (k >= 1f) { jumpT = -1f; }
            else { legJump = Mathf.Sin(k * Mathf.PI) * 0.7f; kneeJump = Mathf.Sin(k * Mathf.PI) * 0.8f; }
        }

        if (IsMoving)
        {
            walkPhase += Time.deltaTime * WalkSpeed;
            float s = Mathf.Sin(walkPhase);
            Rot(Coxa_E, _baseCoxaE, s * SwingAmount + legJump, 0f, 0f);
            Rot(Coxa_D, _baseCoxaD, -s * SwingAmount + legJump, 0f, 0f);
            Rot(Canela_E, _baseCanelaE, Mathf.Max(0f, -s) * 0.9f + kneeJump, 0f, 0f);
            Rot(Canela_D, _baseCanelaD, Mathf.Max(0f, s) * 0.9f + kneeJump, 0f, 0f);
            Rot(Braco_E, _baseBracoE, -s * SwingAmount * 0.8f + (castBoth ? armCast : 0f), 0f, 0f);
            Rot(Braco_D, _baseBracoD, s * SwingAmount * 0.8f + armRAttack + armCast, 0f, 0f);
            Rot(Antebraco_D, _baseAntebracoD, -Mathf.Sin(Mathf.Clamp01(attackT / 0.45f)) * 0.6f * (attackT >= 0f ? 1f : 0f), 0f, 0f);
            Rot(Tronco, _baseTronco, 0.06f, s * 0.05f, 0f);
            Rot(Capa, _baseCapa, 0.15f + s * 0.08f, 0f, 0f);
        }
        else
        {
            // parado: respiração leve, braços descem, pernas voltam
            float b = Mathf.Sin(t * 2f) * 0.03f;
            Rot(Coxa_E, _baseCoxaE, legJump, 0f, 0f);
            Rot(Coxa_D, _baseCoxaD, legJump, 0f, 0f);
            Rot(Canela_E, _baseCanelaE, kneeJump, 0f, 0f);
            Rot(Canela_D, _baseCanelaD, kneeJump, 0f, 0f);
            Rot(Braco_E, _baseBracoE, b + (castBoth ? armCast : 0f), 0f, 0.05f);
            Rot(Braco_D, _baseBracoD, b + armRAttack + armCast, 0f, -0.05f);
            Rot(Antebraco_D, _baseAntebracoD, -Mathf.Sin(Mathf.Clamp01(attackT / 0.45f)) * 0.6f * (attackT >= 0f ? 1f : 0f), 0f, 0f);
            Rot(Tronco, _baseTronco, b, 0f, 0f);
            Rot(Cabeca, _baseCabeca, 0f, Mathf.Sin(t * 0.5f) * 0.1f, 0f);
            Rot(Capa, _baseCapa, b, 0f, 0f);
        }
    }
}
