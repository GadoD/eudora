using UnityEngine;

// Movimento e camera do heroi ativo.
// WASD move em relacao a camera, Shift corre, Espaco pula, mouse gira.
// FacingDirection e a direcao real do movimento/ataque e a camera
// fica atras do personagem, vendo as costas dele.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public PlayerStats Stats;
    public Transform CameraPivot;
    public bool FirstPerson;

    public float JumpSpeed = 8.5f;
    public float Gravity = -22f;
    public float RunMultiplier = 1.6f;
    public float MouseSensitivity = 0.16f;
    public float WorldBound = 76f;

    CharacterController _cc;
    SimpleCharacterAnimator _anim;
    SagaCharacterAnimator _sagaAnim;
    float _vy;
    float _yaw = 180f;
    float _pitch = 16f;
    float _coyote;
    bool _grounded;
    float _dashT;
    Vector3 _dashDir = Vector3.forward;
    float _dashSpeed = 28f;

    public float Yaw { get => _yaw; set => _yaw = value; }
    public float Pitch { get => _pitch; set => _pitch = value; }
    public Vector3 FacingDirection => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;
    public Vector3 RightDirection => Quaternion.Euler(0f, _yaw, 0f) * Vector3.right;

    void Awake()
    {
        _cc = GetComponent<CharacterController>() ?? gameObject.AddComponent<CharacterController>();
        _cc.height = 1.8f;
        _cc.radius = 0.35f;
        _cc.center = new Vector3(0f, 0.9f, 0f);
        _cc.stepOffset = 0.3f;
        _cc.skinWidth = 0.08f;
        Stats = GetComponent<PlayerStats>();
        _anim = GetComponent<SimpleCharacterAnimator>();
        if (_anim == null) _sagaAnim = GetComponent<SagaCharacterAnimator>();
        EnsurePivot();
        ApplyRotation();
    }

    void Start()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.ActivePlayer != null && gm.ActivePlayer.gameObject == gameObject)
            AttachCamera();
    }

    public void SetStats(PlayerStats stats) { Stats = stats; }

    public void EnsurePivot()
    {
        if (CameraPivot != null) return;
        Transform found = transform.Find("CameraPivot");
        if (found != null) { CameraPivot = found; return; }
        GameObject pivot = new GameObject("CameraPivot");
        pivot.transform.SetParent(transform, false);
        pivot.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        CameraPivot = pivot.transform;
    }

    public void AttachCamera()
    {
        // Sem camera na cena o jogador "nao spawna" na tela: cria uma.
        if (Camera.main == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        if (_cc != null) _cc.enabled = true;
        Camera cam = Camera.main;
        if (cam != null && cam.transform.parent != null)
            cam.transform.SetParent(null, true);
        UpdateCamera();
    }

    // Depois do teleporte: camera atras do heroi (pitch 16), olhando
    // para o centro do mapa atual (praca da Vila / centro da ilha).
    public void SnapCameraBehind()
    {
        string map = Islands.MapIdAt(transform.position);
        Vector3 center = map == "vila" ? Vector3.zero : Islands.Get(map).center;
        Vector3 dir = center - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
            _yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        _pitch = 16f;
        ApplyRotation();
        UpdateCamera();
    }

    public void ReleaseCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void StartDash(Vector3 dir, float duration = 0.28f, float speed = 28f)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = FacingDirection;
        _dashDir = dir.normalized;
        _dashT = duration;
        _dashSpeed = speed;
        if (Stats != null) Stats.InvulnT = Mathf.Max(Stats.InvulnT, 0.3f);
    }

    public void Blink(float distance)
    {
        Vector3 target = Islands.ClampToArea(transform.position + FacingDirection * distance);
        if (_cc != null) _cc.enabled = false;
        transform.position = new Vector3(target.x, transform.position.y, target.z);
        if (_cc != null) _cc.enabled = true;
        if (Stats != null) Stats.InvulnT = Mathf.Max(Stats.InvulnT, 0.5f);
    }

    void ApplyRotation()
    {
        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
    }

    void Update()
    {
        if (AdminPanel.IsOpen || MapPanel.IsOpen) return;
        // v24: painel aberto = mouse livre. Sem isto, clicar num item do
        // inventario TRAVAVA o cursor (mouse sumia e nao mexia mais).
        if (UIManager.Instance != null && UIManager.Instance.AnyPanelOpen()) return;
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.IsGameOver)) return;
        if (Stats == null) Stats = GetComponent<PlayerStats>();
        if (_cc == null) _cc = GetComponent<CharacterController>();

        if (GameInput.MouseLeftDown && Cursor.lockState != CursorLockMode.Locked)
            LockCursor();

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 delta = GameInput.MouseDelta;
            _yaw += delta.x * MouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - delta.y * MouseSensitivity, -35f, 55f);
        }
        ApplyRotation();

        Vector2 axis = GameInput.MoveAxis;
        float run = GameInput.KeyHeld(UnityEngine.InputSystem.Key.LeftShift)
                 || GameInput.KeyHeld(UnityEngine.InputSystem.Key.RightShift)
            ? RunMultiplier : 1f;
        float speed = (Stats != null && Stats.Data != null ? Stats.Data.speed : 5f) * (1f + BuildItems.Stats().Speed) * AdminPanel.SpeedMult;
        Vector3 move = FacingDirection * axis.y + RightDirection * axis.x;
        if (move.sqrMagnitude > 1f) move.Normalize();
        move *= speed * run;

        if (_dashT > 0f)
        {
            _dashT -= Time.deltaTime;
            move = _dashDir * _dashSpeed;
        }

        if (_grounded)
        {
            _coyote = 0.12f;
            if (_vy < 0f) _vy = -2f;
        }
        else
        {
            _coyote -= Time.deltaTime;
        }

        if (_coyote > 0f && GameInput.KeyDown(UnityEngine.InputSystem.Key.Space))
        {
            _vy = JumpSpeed;
            _coyote = 0f;
            _grounded = false;
            if (_anim != null) _anim.PlayJump();
            if (_sagaAnim != null) _sagaAnim.PlayJump();
        }

        float gravityScale = _vy < 0f ? 1.7f : 1f;
        _vy = Mathf.Max(-32f, _vy + Gravity * gravityScale * Time.deltaTime);
        if (AdminPanel.Fly)
        {
            float flyY = 0f;
            if (GameInput.KeyHeld(UnityEngine.InputSystem.Key.Space)) flyY = 8f;
            if (GameInput.KeyHeld(UnityEngine.InputSystem.Key.LeftCtrl)) flyY = -8f; // C abre Personagens
            _vy = flyY;
        }
        move.y = _vy;

        CollisionFlags flags = _cc.Move(move * Time.deltaTime);
        _grounded = (flags & CollisionFlags.Below) != 0 || _cc.isGrounded;
        if ((flags & CollisionFlags.Above) != 0 && _vy > 0f) _vy = 0f;
        if (_grounded && _vy < 0f) _vy = -2f;

        if (transform.position.y < -2f)
        {
            _cc.enabled = false;
            transform.position = Islands.SpawnPoint(Islands.MapIdAt(transform.position));
            _cc.enabled = true;
            _vy = 0f;
        }

        Vector3 p = transform.position;
        Vector3 clamped = Islands.ClampToArea(p);
        if (clamped != p)
        {
            _cc.enabled = false;
            transform.position = clamped;
            _cc.enabled = true;
        }

        bool moving = axis.sqrMagnitude > 0.01f || _dashT > 0f;
        if (_anim != null) _anim.SetMoving(moving);
        if (_sagaAnim != null) _sagaAnim.SetMoving(moving);
    }

    void LateUpdate()
    {
        UpdateCamera();
    }

    void UpdateCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        if (cam.transform.parent != null) cam.transform.SetParent(null, true);

        Vector3 head = transform.position + Vector3.up * 1.6f;
        if (FirstPerson)
        {
            cam.transform.position = head + FacingDirection * 0.15f;
            cam.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            return;
        }

        Vector3 offset = Quaternion.Euler(_pitch, _yaw, 0f) * new Vector3(0f, 0f, -6.5f);
        cam.transform.position = head + offset + Vector3.up * 0.6f;
        cam.transform.LookAt(head);
    }
}
