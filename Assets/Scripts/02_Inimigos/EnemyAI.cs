using System.Collections.Generic;
using UnityEngine;

// Inimigo: patrulha perto de casa, persegue o jogador dentro do aggro,
// ataca corpo a corpo com windup/cooldown, recebe slow/stun/knockback,
// Barra de HP sobre o inimigo + numero de dano flutuante.
// Esqueletos aliados (IsFriendly) atacam inimigos próximos.
// Os números vêm de monsters.json (ETYPES do HTML v15).
public class EnemyAI : MonoBehaviour
{
    public MonsterData Data;
    public float Hp;
    public float MaxHp;
    public int HpTier = 1;
    public bool IsBoss;
    public bool IsFriendly; // esqueleto aliado (Levantar Mortos / Exército de Ossos)
    public float AttackCooldown; // tempo restante para o próximo ataque
    // Ondas por mapa (WaveSystem) e mini-bosses/chefões temáticos:
    public string MapId = "";     // vila | gelo | vulcao | sombria
    public string WaveTag = "";   // monstros | mini | chefao (vazio = ambiente)
    public string DisplayName = "";
    public float DmgMult = 1f;

    public bool IsCharmed => _charmT > 0f;
    public bool IsDying => _dying;

    // Esqueleto aliado:
    public float FriendlyDamage = 9f;
    public float FriendlyLife = 14f;

    Vector3 _home;
    float _moveSpeed; // velocidade efetiva (não muta o MonsterData compartilhado)
    float _windup;   // ataque em preparação (segundos restantes)
    float _atkCd;    // cooldown entre ataques
    float _stunT;
    float _slowT;
    float _charmT;
    float _flashT;
    Vector3 _knockVel;
    float _wanderT;
    Vector3 _wanderTarget;
    bool _wanderIdle = true;
    float _t;
    bool _dying;
    float _dieT;
    float _baseScale = 1f;
    float _riseT = 1f; // esqueletos aliados nascem do chão (rise 0→1)
    Transform _barAnchor;
    Transform _barFill;
    float _burnDps, _burnT, _burnTick, _stompT = 5f;
    EnemyAI _attackTarget; // alvo do ataque com windup (jogador = null, usa ActivePlayer)
    bool _attackingPlayer;

    // Flash de dano:
    readonly List<Renderer> _renderers = new List<Renderer>();
    readonly List<Color> _origColors = new List<Color>();

    void Awake()
    {
        _home = transform.position;
        _wanderTarget = _home;
        _baseScale = transform.localScale.x;
    }

    void Start()
    {
        _home = transform.position;
        CaptureRenderers();
        CreateBar();
    }

    public void Setup(MonsterData data, float hpMult, int tier, bool isBoss)
    {
        Data = data;
        HpTier = Mathf.Max(1, tier);
        IsBoss = isBoss;
        float diffMult = 1f;
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.Difficulty != null) diffMult = gm.Difficulty.MonsterHpMult;
        MaxHp = Hp = Mathf.Round(data.hp * hpMult * diffMult * HpTier);
        _moveSpeed = data.speed;
        if (HpTier >= 2) transform.localScale *= 1f + 0.1f * (HpTier - 1);
        _baseScale = transform.localScale.x;
        _home = transform.position;
        EnsureCollider();
        CreateBar();
    }

    void EnsureCollider()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();
        if (col == null) col = gameObject.AddComponent<CapsuleCollider>();
        float h = Data != null ? Data.height : 2f;
        col.height = Mathf.Max(0.6f, h);
        col.radius = Mathf.Clamp(Data != null ? Data.radius * 0.75f : 0.4f, 0.25f, 0.9f);
        col.center = new Vector3(0f, col.height * 0.5f, 0f);
        col.isTrigger = false;
    }

    // Esqueleto aliado invocado por Levantar Mortos / Vida ao Morto / Exército.
    public void SetupFriendly(float damage, float life, float speed)
    {
        IsFriendly = true;
        FriendlyDamage = damage;
        FriendlyLife = life;
        _moveSpeed = speed; // NÃO muta Data.speed (o MonsterData é compartilhado)
        _riseT = 0f;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, -1.6f, p.z);
    }

    void CaptureRenderers()
    {
        if (_renderers.Count > 0) return;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r == null || r.GetComponent<TextMesh>() != null) continue;
            if (r.gameObject.name == "FundoHP" || r.gameObject.name == "HP") continue;
            _renderers.Add(r);
            _origColors.Add(r.material.color);
        }
    }

    // Mini-boss/chefão temático: maior, tingido, com nome flutuante.
    public void SetThemed(Color tint, float scale, string displayName, float dmgMult)
    {
        DisplayName = displayName;
        DmgMult = dmgMult;
        if (scale > 0f)
        {
            transform.localScale *= scale;
            _baseScale = transform.localScale.x;
        }
        CaptureRenderers();
        for (int i = 0; i < _renderers.Count; i++)
        {
            if (_renderers[i] == null) continue;
            Color c = Color.Lerp(_origColors[i], tint, 0.65f);
            _origColors[i] = c;
            _renderers[i].material.color = c;
        }
        CreateBar();
        if (_barAnchor != null && !string.IsNullOrEmpty(displayName))
        {
            GameObject label = new GameObject("NameLabel");
            label.transform.SetParent(_barAnchor, false);
            label.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            TextMesh text = label.AddComponent<TextMesh>();
            text.text = displayName;
            text.fontSize = 48;
            text.characterSize = 0.11f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, 0.85f, 0.3f);
        }
        RefreshBar();
    }

    public void AddLegendaryAura(Color c)
    {
        for (int i = 0; i < 10; i++)
        {
            float a = i / 10f * Mathf.PI * 2f;
            GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "AuraLendaria";
            orb.transform.SetParent(transform, false);
            orb.transform.localPosition = new Vector3(Mathf.Cos(a) * 1.6f, 1.2f + (i % 3) * 0.7f, Mathf.Sin(a) * 1.6f);
            orb.transform.localScale = Vector3.one * 0.35f;
            orb.GetComponent<Renderer>().material = CombatSystem.FxMaterial(c);
            Collider col = orb.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
        GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beam.name = "FeixeLendario";
        beam.transform.SetParent(transform, false);
        beam.transform.localPosition = new Vector3(0f, 8f, 0f);
        beam.transform.localScale = new Vector3(0.8f, 8f, 0.8f);
        Color bc = c; bc.a = 0.35f;
        beam.GetComponent<Renderer>().material = CombatSystem.FxMaterial(bc);
        Collider bcol = beam.GetComponent<Collider>();
        if (bcol != null) Destroy(bcol);
    }

    public void ApplyBurn(float dps, float seconds)
    {
        if (dps <= 0f || _dying) return;
        _burnDps = Mathf.Max(_burnDps, dps);
        _burnT = Mathf.Max(_burnT, seconds);
    }

    public void CreateHpBar() => CreateBar();

    public void CreateBar()
    {
        if (IsFriendly || MaxHp <= 0f || _barAnchor != null) return;
        GameObject anchor = new GameObject("BarAnchor");
        anchor.transform.SetParent(transform, false);
        anchor.transform.localPosition = new Vector3(0f, IsBoss ? 3.4f : 2.35f, 0f);
        _barAnchor = anchor.transform;
        float w = IsBoss ? 2.6f : 1.35f;
        GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bg.name = "FundoHP";
        bg.transform.SetParent(_barAnchor, false);
        bg.transform.localScale = new Vector3(w, 0.16f, 0.04f);
        bg.GetComponent<Renderer>().material = CombatSystem.FxMaterial(new Color(0.08f, 0.08f, 0.1f));
        Destroy(bg.GetComponent<Collider>());
        GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        fill.name = "HP";
        fill.transform.SetParent(_barAnchor, false);
        fill.transform.localPosition = new Vector3(0f, 0f, -0.035f);
        fill.transform.localScale = new Vector3(w - 0.08f, 0.1f, 0.04f);
        fill.GetComponent<Renderer>().material = CombatSystem.FxMaterial(new Color(0.2f, 0.9f, 0.3f));
        Destroy(fill.GetComponent<Collider>());
        _barFill = fill.transform;
        RefreshBar();
    }

    void RefreshBar()
    {
        if (_barFill == null || MaxHp <= 0f) return;
        float w = IsBoss ? 2.52f : 1.27f;
        float k = Mathf.Clamp01(Hp / MaxHp);
        Vector3 s = _barFill.localScale;
        _barFill.localScale = new Vector3(Mathf.Max(0.001f, w * k), s.y, s.z);
        _barFill.localPosition = new Vector3(-w * (1f - k) * 0.5f, 0f, -0.035f);
        _barFill.GetComponent<Renderer>().material =
            CombatSystem.FxMaterial(k > 0.45f ? new Color(0.2f, 0.9f, 0.3f)
                : k > 0.2f ? new Color(1f, 0.75f, 0.2f) : new Color(1f, 0.25f, 0.2f));
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.IsGameOver)) return;
        _t += Time.deltaTime;
        if (_barAnchor != null && Camera.main != null)
            _barAnchor.rotation = Camera.main.transform.rotation;

        if (_dying)
        {
            _dieT += Time.deltaTime;
            float k = _dieT / 0.45f;
            float s = Mathf.Max(0.001f, _baseScale * (1f - k));
            transform.localScale = Vector3.one * s;
            if (k >= 1f) Destroy(gameObject);
            return;
        }
        if (Data == null) return; // sem Setup (ainda não spawnado), não faz nada

        _atkCd -= Time.deltaTime;
        _stunT -= Time.deltaTime;
        _slowT -= Time.deltaTime;
        _charmT -= Time.deltaTime;
        _flashT -= Time.deltaTime;
        if (_flashT <= 0f) RestoreTint();

        // Queimadura (build de fogo / Bola de Fogo): dano por segundo.
        if (_burnT > 0f && !IsFriendly)
        {
            _burnT -= Time.deltaTime;
            _burnTick += Time.deltaTime;
            if (_burnTick >= 0.5f)
            {
                _burnTick = 0f;
                TakeDamage(_burnDps * 0.5f, transform.position, 0f, 0f, 0f);
                if (_dying) return;
            }
            if (_burnT <= 0f) _burnDps = 0f;
        }

        // Mini-boss/chefão: pisão em área de tempos em tempos.
        if ((WaveTag == "mini" || WaveTag == "chefao") && !IsCharmed)
        {
            _stompT -= Time.deltaTime;
            if (_stompT <= 0f)
            {
                _stompT = WaveTag == "lendario" ? 3.5f : 6f;
                if (CombatSystem.Instance != null)
                    CombatSystem.Instance.SpawnRingFx(transform.position, 5f, new Color(1f, 0.35f, 0.15f), 0.6f);
                PlayerStats ap = gm != null ? gm.ActivePlayer : null;
                if (ap != null && !ap.Dead && Data != null &&
                    Vector3.Distance(ap.transform.position, transform.position) <= 5f &&
                    !(gm != null && gm.IsInSafeZone(ap.transform.position)))
                    ap.TakeDamage(Data.damage * DmgMult * 1.2f);
            }
        }

        // Esqueleto aliado: nasce do chão e some quando a vida acaba.
        if (IsFriendly)
        {
            if (_riseT < 1f)
            {
                _riseT = Mathf.Min(1f, _riseT + Time.deltaTime * 2.2f);
                Vector3 p = transform.position;
                transform.position = new Vector3(p.x, -1.6f * (1f - _riseT), p.z);
            }
            FriendlyLife -= Time.deltaTime;
            if (FriendlyLife <= 0f)
            {
                Vector3 p = transform.position;
                p.y -= Time.deltaTime * 2.5f;
                transform.position = p;
                if (p.y < -1.8f) Destroy(gameObject);
                return;
            }
        }

        // Knockback com atrito.
        if (_knockVel.sqrMagnitude > 0.001f)
        {
            transform.position += _knockVel * Time.deltaTime;
            _knockVel *= Mathf.Max(0f, 1f - 9f * Time.deltaTime);
            if (_knockVel.magnitude < 0.05f) _knockVel = Vector3.zero;
        }

        bool stunned = _stunT > 0f;
        Vector3 goal = Vector3.zero;
        bool hasGoal = false;
        bool attackEnemy = false;
        bool attackPlayer = false;
        float goalDist = 0f;

        PlayerStats active = gm != null ? gm.ActivePlayer : null;
        Vector3 playerPos = active != null ? active.transform.position : transform.position;
        bool inSafe = gm != null && gm.IsInSafeZone(playerPos);

        if (IsFriendly)
        {
            EnemyAI best = NearestEnemy(transform.position, 30f);
            if (best != null && _riseT >= 1f)
            {
                goal = best.transform.position;
                goalDist = Vector3.Distance(goal, transform.position);
                hasGoal = true;
                attackEnemy = true;
                _attackTarget = best;
            }
            else if (active != null)
            {
                float dp = Vector3.Distance(playerPos, transform.position);
                if (dp > 4f) { goal = playerPos; goalDist = dp; hasGoal = true; }
            }
        }
        else if (IsCharmed)
        {
            EnemyAI best = NearestOtherEnemy(transform.position, 22f);
            if (best != null)
            {
                goal = best.transform.position;
                goalDist = Vector3.Distance(goal, transform.position);
                hasGoal = true;
                attackEnemy = true;
                _attackTarget = best;
            }
            else if (active != null)
            {
                float dp = Vector3.Distance(playerPos, transform.position);
                if (dp > 5f) { goal = playerPos; goalDist = dp; hasGoal = true; }
            }
        }
        else
        {
            if (active != null && !active.Dead && !inSafe)
            {
                float d0 = Vector3.Distance(playerPos, transform.position);
                if (Data != null && d0 < Data.aggro)
                {
                    goal = playerPos;
                    goalDist = d0;
                    hasGoal = true;
                    attackPlayer = true;
                }
            }
        }

        bool moving = false;
        if (!stunned && hasGoal && Data != null)
        {
            Vector3 d = goal - transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(d.normalized), Mathf.Min(1f, Time.deltaTime * 10f));
            float reach = Data.attackRange * 0.85f;
            if (dist > reach)
            {
                float sp = _moveSpeed * (_slowT > 0f ? 0.45f : 1f) * (IsCharmed ? 1.25f : 1f);
                transform.position += d.normalized * sp * Time.deltaTime;
                moving = true;
            }
            float atkReach = Data.attackRange + (attackEnemy && _attackTarget != null
                ? (_attackTarget.Data != null ? _attackTarget.Data.radius : 0.3f) : 0.3f);
            if (_atkCd <= 0f && _windup <= 0f && goalDist <= atkReach && (attackEnemy || attackPlayer))
            {
                _windup = Data.windup;
                _atkCd = Data.attackCooldown;
                _attackTarget = attackEnemy ? _attackTarget : null;
                _attackingPlayer = attackPlayer;
            }
        }
        else if (!stunned && !hasGoal && !IsFriendly)
        {
            // Patrulha perto de casa.
            _wanderT -= Time.deltaTime;
            if (_wanderT <= 0f)
            {
                _wanderT = Random.Range(2f, 5f);
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float rr = Random.Range(0f, 7f);
                _wanderTarget = _home + new Vector3(Mathf.Cos(ang) * rr, 0f, Mathf.Sin(ang) * rr);
                _wanderIdle = Random.value < 0.4f;
            }
            if (!_wanderIdle)
            {
                Vector3 w = _wanderTarget - transform.position;
                w.y = 0f;
                if (w.magnitude > 0.7f)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation,
                        Quaternion.LookRotation(w.normalized), Mathf.Min(1f, Time.deltaTime * 10f));
                    transform.position += w.normalized * _moveSpeed * 0.4f * Time.deltaTime;
                    moving = true;
                }
            }
        }

        // Windup: o golpe sai quando o tempo acaba (se o alvo ainda estiver perto).
        if (_windup > 0f)
        {
            _windup -= Time.deltaTime;
            if (_windup <= 0f && !stunned)
            {
                if (_attackTarget != null && !_attackTarget._dying)
                {
                    float hitDmg = IsFriendly ? FriendlyDamage : Data.damage * 1.6f * DmgMult;
                    _attackTarget.TakeDamage(hitDmg, transform.position, 1f, 0f, 0f);
                }
                else if (_attackingPlayer && active != null && !active.Dead && !inSafe)
                {
                    float dpp = Vector3.Distance(playerPos, transform.position);
                    if (dpp <= Data.attackRange + 0.9f)
                    {
                        float mult = gm != null && gm.Difficulty != null ? gm.Difficulty.MonsterDamageMult : 1f;
                        active.TakeDamage(Data.damage * mult * DmgMult);
                    }
                }
                _attackTarget = null;
                _attackingPlayer = false;
            }
        }

        // Inimigos não entram na vila (raio seguro 38), salvo encantados.
        if (!IsCharmed && !IsFriendly)
        {
            Vector2 flat = new Vector2(transform.position.x, transform.position.z);
            float safeR = gm != null ? gm.SafeRadius : 38f;
            if (flat.magnitude < safeR && flat.magnitude > 0.01f)
            {
                flat = flat.normalized * safeR;
                transform.position = new Vector3(flat.x, transform.position.y, flat.y);
            }
        }

        // Nao atravessa o jogador: mantem distancia minima do corpo dele.
        if (!IsFriendly && active != null && !active.Dead)
        {
            Vector3 away = transform.position - active.transform.position;
            away.y = 0f;
            float minDist = (Data != null ? Data.radius * 0.75f : 0.4f) + 0.42f;
            if (away.sqrMagnitude > 0.0001f && away.magnitude < minDist)
                transform.position = active.transform.position + away.normalized * minDist;
        }

        // Morcego voa; os outros ficam no chão.
        Vector3 pp = transform.position;
        if (Data != null && Data.type == "morcego")
            transform.position = new Vector3(pp.x, 1.2f + Mathf.Sin(_t * 6f) * 0.25f, pp.z);
        else if (!IsFriendly || _riseT >= 1f)
            transform.position = new Vector3(pp.x, 0f, pp.z);

        Animate(moving);
    }

    void Animate(bool moving)
    {
        // Balanço simples das pernas/braços do rig, se existirem.
        Transform legL = transform.Find("LegL");
        Transform legR = transform.Find("LegR");
        Transform armL = transform.Find("ArmL");
        Transform armR = transform.Find("ArmR");
        float sw = moving ? Mathf.Sin(_t * (_moveSpeed * 2.6f)) * 0.8f : 0f;
        if (legL != null) legL.localRotation = Quaternion.Euler(sw * 57f, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-sw * 57f, 0f, 0f);
        if (armL != null) armL.localRotation = Quaternion.Euler(-sw * 0.6f * 57f, 0f, 0f);
        if (armR != null) armR.localRotation = Quaternion.Euler(sw * 0.6f * 57f, 0f, 0f);
    }

    EnemyAI NearestEnemy(Vector3 pos, float maxDist)
    {
        SpawnSystem sp = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
        if (sp == null) return null;
        EnemyAI best = null;
        float bd = maxDist;
        foreach (EnemyAI e in sp.Enemies)
        {
            if (e == null || e == this || e.IsFriendly || e._dying || e.IsCharmed) continue;
            float d = Vector3.Distance(e.transform.position, pos);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    EnemyAI NearestOtherEnemy(Vector3 pos, float maxDist)
    {
        SpawnSystem sp = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
        if (sp == null) return null;
        EnemyAI best = null;
        float bd = maxDist;
        foreach (EnemyAI e in sp.Enemies)
        {
            if (e == null || e == this || e._dying || e.IsCharmed) continue;
            float d = Vector3.Distance(e.transform.position, pos);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    // ---------- dano ----------

    public void TakeDamage(float amount, Vector3 from)
    {
        TakeDamage(amount, from, 0f, 0f, 0f);
    }

    public void TakeDamage(float amount, Vector3 from, float knock, float stun, float slow)
    {
        if (_dying) return;
        if (amount > 0f)
        {
            float dealt = Mathf.Max(1f, Mathf.Round(amount));
            Hp -= dealt;
            DamageNumber.Spawn(transform.position, dealt);
            _flashT = 0.12f;
            ApplyTint(new Color(0.67f, 0f, 0f));
        }
        if (knock > 0f)
        {
            Vector3 d = transform.position - from;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) d = transform.forward;
            d.Normalize();
            _knockVel = d * knock * 3f;
        }
        ApplyStatus(knock, stun, slow, from);
        RefreshBar();
        if (Hp <= 0f) Die(true);
    }

    public void ApplyStatus(float knock, float stun, float slow, Vector3 from)
    {
        if (stun > 0f) _stunT = Mathf.Max(_stunT, stun);
        if (slow > 0f) _slowT = Mathf.Max(_slowT, slow);
    }

    public void Charm(float seconds)
    {
        _charmT = Mathf.Max(_charmT, seconds);
        ApplyTint(new Color(0.48f, 0.13f, 0.8f));
    }

    public void Heal(float amount)
    {
        Hp = Mathf.Min(MaxHp, Hp + amount);
        RefreshBar();
    }

    void ApplyTint(Color c)
    {
        for (int i = 0; i < _renderers.Count; i++)
        {
            Renderer r = _renderers[i];
            if (r != null) r.material.color = c;
        }
    }

    void RestoreTint()
    {
        for (int i = 0; i < _renderers.Count; i++)
        {
            Renderer r = _renderers[i];
            if (r != null) r.material.color = _origColors[i];
        }
    }

    public void Die() => Die(true);

    public void Die(bool awardRewards)
    {
        if (_dying) return;
        _dying = true;
        _dieT = 0f;
        if (awardRewards && GameManager.Instance != null)
            GameManager.Instance.OnEnemyKilled(this);
        else if (GameManager.Instance != null && GameManager.Instance.Spawner != null)
            GameManager.Instance.Spawner.RemoveEnemy(this);
    }

    void OnDestroy()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.Spawner != null) gm.Spawner.RemoveEnemy(this);
    }
}
