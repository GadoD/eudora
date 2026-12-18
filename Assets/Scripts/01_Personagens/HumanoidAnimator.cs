// HumanoidAnimator.cs — v25: animacao por codigo do rig X Bot (Mixamo).
// Herda de SimpleCharacterAnimator de proposito: PlayerController,
// CombatSystem e GameManager ja procuram SimpleCharacterAnimator, entao
// nenhum hook precisa mudar — eles chamam SetMoving/PlayAttack/PlayCast/
// PlayJump e caem aqui (metodos virtuais).
//
// Como funciona: os ossos mixamorig tem rotacao de repouso propria
// (T-pose). Guardamos a rotacao de repouso de cada osso RELATIVA a raiz
// do personagem e, a cada frame, aplicamos giros em eixos do espaco da
// raiz (X = direita, Y = cima, Z = frente do personagem):
//   giro em X negativo = membro (apontando p/ baixo) balanca p/ frente
//   giro em X positivo = tronco/cabeca inclinam p/ frente, canela dobra
//   giro em Z = bracos descem da T-pose para o lado do corpo
// Isso nao depende dos eixos locais de cada osso do FBX.
// O Animator do Unity fica no prefab com avatar Humanoid e SEM
// controller (nao sobrescreve esta animacao); clips Mixamo futuros
// podem ser ligados nele depois.
using System.Collections.Generic;
using UnityEngine;

public class HumanoidAnimator : SimpleCharacterAnimator
{
    class Bone
    {
        public Transform T;
        public Quaternion RestRel; // rotacao de repouso relativa a raiz
    }

    readonly Dictionary<string, Bone> _bones = new Dictionary<string, Bone>();
    Transform _hips;
    Vector3 _hipsRestPos;
    float _hipsScale = 1f;

    float _phase, _attackT = -1f, _castT = -1f, _jumpT = -1f;
    bool _castBoth;
    bool _ready;

    void Awake()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            int i = n.IndexOf(':');
            if (i >= 0) n = n.Substring(i + 1); // "mixamorig:Hips" -> "Hips"
            if (_bones.ContainsKey(n)) continue;
            _bones[n] = new Bone
            {
                T = t,
                RestRel = Quaternion.Inverse(transform.rotation) * t.rotation,
            };
        }
        Bone hips;
        if (_bones.TryGetValue("Hips", out hips))
        {
            _hips = hips.T;
            _hipsRestPos = _hips.localPosition;
            if (_hips.parent != null && _hips.parent.lossyScale.y > 0.0001f)
                _hipsScale = _hips.parent.lossyScale.y;
        }
        _ready = _bones.ContainsKey("LeftArm") && _bones.ContainsKey("RightArm")
            && _bones.ContainsKey("LeftUpLeg") && _bones.ContainsKey("RightUpLeg");
        if (!_ready)
            Debug.LogWarning("[HumanoidAnimator] Ossos mixamorig nao encontrados em " + name);
    }

    public override void SetMoving(bool moving) { IsMoving = moving; }
    public override void PlayAttack() { if (_attackT < 0f) _attackT = 0f; }
    public override void PlayCast(bool bothArms = false) { _castT = 0f; _castBoth = bothArms; }
    public override void PlayJump() { if (_jumpT < 0f) _jumpT = 0f; }

    // Aplica giros (graus, eixos da raiz) sobre o repouso do osso.
    void Pose(string name, float x, float y, float z)
    {
        Bone b;
        if (!_bones.TryGetValue(name, out b) || b.T == null || b.T.parent == null) return;
        Quaternion desiredRel =
            Quaternion.AngleAxis(x, Vector3.right) *
            Quaternion.AngleAxis(y, Vector3.up) *
            Quaternion.AngleAxis(z, Vector3.forward) *
            b.RestRel;
        Quaternion parentRel = Quaternion.Inverse(transform.rotation) * b.T.parent.rotation;
        b.T.localRotation = Quaternion.Inverse(parentRel) * desiredRel;
    }

    protected override void Update()
    {
        if (!_ready) return;

        float attack = 0f, cast = 0f, jump = 0f;
        if (_attackT >= 0f)
        {
            _attackT += Time.deltaTime;
            float k = _attackT / 0.45f;
            if (k >= 1f) _attackT = -1f; else attack = Mathf.Sin(k * Mathf.PI);
        }
        if (_castT >= 0f)
        {
            _castT += Time.deltaTime;
            float k = _castT / 0.6f;
            if (k >= 1f) _castT = -1f; else cast = Mathf.Sin(k * Mathf.PI);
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
        float breath = IsMoving ? 0f : Mathf.Sin(Time.time * 2f);
        float swing = SwingAmount;

        // Tronco/cabeca: respiracao no idle, inclinacao andando/conjurando.
        Pose("Hips", 0f, s * 4f, s * 2f);
        Pose("Spine", (IsMoving ? 4f : breath * 1.5f) + cast * 6f, s * 3f, 0f);
        Pose("Spine1", IsMoving ? 3f : breath * 1f, s * 3f, 0f);
        Pose("Spine2", cast * 4f, s * 2f, 0f);
        Pose("Neck", -breath * 1f, 0f, 0f);
        Pose("Head", -breath * 1.5f, IsMoving ? 0f : Mathf.Sin(Time.time * 0.5f) * 8f, 0f);

        // Bracos: Z desce da T-pose (esquerdo +72, direito -72);
        // X balanca frente/tras; ataque/cast levantam o braco direito
        // (e o esquerdo tambem no cast grande).
        float armDown = 72f;
        Pose("LeftShoulder", 0f, 0f, 6f);
        Pose("LeftArm",
            s * swing - jump * 50f - (_castBoth ? cast * 150f : 0f),
            0f, armDown - jump * 25f - (_castBoth ? cast * 30f : 0f));
        Pose("LeftForeArm", -16f - Mathf.Max(0f, s) * 28f - (_castBoth ? cast * 20f : 0f), 0f, 0f);
        Pose("LeftHand", -6f, 0f, 0f);

        Pose("RightShoulder", 0f, 0f, -6f);
        Pose("RightArm",
            -s * swing - jump * 50f - attack * 165f - cast * 150f,
            0f, -armDown + jump * 25f + attack * 18f + cast * 30f);
        Pose("RightForeArm", -16f - Mathf.Max(0f, -s) * 28f - attack * 35f - cast * 20f, 0f, 0f);
        Pose("RightHand", -6f - attack * 15f, 0f, 0f);

        // Pernas: coxa balanca, canela dobra atras, pe compensa.
        Pose("LeftUpLeg", -s * swing - jump * 45f, 0f, 2f);
        Pose("LeftLeg", (IsMoving ? Mathf.Max(0f, c) * 42f : 2f) + jump * 70f, 0f, 0f);
        Pose("LeftFoot", s * 14f - jump * 25f, 0f, 0f);
        Pose("RightUpLeg", s * swing - jump * 45f, 0f, -2f);
        Pose("RightLeg", (IsMoving ? Mathf.Max(0f, -c) * 42f : 2f) + jump * 70f, 0f, 0f);
        Pose("RightFoot", -s * 14f - jump * 25f, 0f, 0f);

        // Sobe/desce do quadril andando (bob), na escala do FBX.
        if (_hips != null)
        {
            float bob = IsMoving ? Mathf.Abs(Mathf.Sin(_phase)) * 0.035f : breath * 0.006f;
            _hips.localPosition = _hipsRestPos + Vector3.up * (bob / _hipsScale);
        }
    }
}
