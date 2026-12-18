using System.Collections.Generic;
using UnityEngine;

// Combate: lança os poderes do Loadout (Q/E/R/F/G) com os números da v15.
// Dano = base × multHabilidade × multNível(tipo)
//        × Dificuldade.Jogador × buff do personagem.
//   multHabilidade = 1 + 0.2 × (nvHabilidade - 1)
//   multNível = físico 1 + (nv-1) × 0.03 | mágico 1 + (nv-1) × 0.04
// Efeitos visuais com primitivas Unity (esferas, discos achatados = anéis,
// colunas) que crescem e somem. Projéteis com colisão por distância.
public class CombatSystem : MonoBehaviour
{
    public static CombatSystem Instance;

    readonly List<GameObject> _projectiles = new List<GameObject>();
    readonly List<GameObject> _fx = new List<GameObject>();

    void Awake() { Instance = this; }

    // ---------- entrada ----------

    public bool TryCast(PlayerStats caster, int slot)
    {
        if (caster == null || caster.Dead) return false;
        if (slot < 0 || slot >= 5 || caster.Loadout == null || slot >= caster.Loadout.Length) return false;
        PowerData power = caster.Loadout != null ? caster.Loadout[slot] : null;
        if (power == null)
        {
            UiBridge.Toast("Slot vazio — monte sua build no 🛠 Build");
            return false;
        }
        int sl = caster.SkillLevels[slot];
        if (sl == 0)
        {
            UiBridge.Toast("🔒 " + power.name + " bloqueada — compre na Loja da Taverna (L)");
            return false;
        }
        if (caster.Cooldowns[slot] > 0f) return false;

        if (!AdminPanel.InfiniteMana && caster.Mp < power.cost)
        {
            UiBridge.Toast("Mana insuficiente");
            return false;
        }
        if (!AdminPanel.InfiniteMana) caster.Mp -= power.cost;

        bool ok = CastPower(caster, power, slot);
        if (!ok)
        {
            if (!AdminPanel.InfiniteMana) caster.Mp += power.cost; // ex.: Controle Mental sem alvo
            return false;
        }

        float cd = AdminPanel.NoCooldown ? 0f : power.cooldown * caster.SkillCooldownMult(slot) * AdminPanel.CooldownMult * (1f - BuildItems.Stats().Cdr);
        caster.Cooldowns[slot] = cd;

        bool bothArms = slot == 4 || power.rarity >= 3;
        SimpleCharacterAnimator anim = caster.GetComponent<SimpleCharacterAnimator>();
        if (anim != null) anim.PlayCast(bothArms);
        SagaCharacterAnimator sagaAnim = caster.GetComponent<SagaCharacterAnimator>();
        if (sagaAnim != null) sagaAnim.PlayCast(bothArms);
        Color castColor = power.rarity > 0 ? Rarity.ColorOf(power.rarity)
            : ColorFromHex(caster.Data != null ? caster.Data.color : "#ffffff");
        SpawnRingFx(caster.transform.position, bothArms ? 3.2f : 2f, castColor, 0.65f);
        SpawnBurstFx(caster.transform.position + Vector3.up * 1.5f, castColor, bothArms ? 16 : 8, 1.6f);
        return true;
    }

    public static Vector3 Facing(PlayerStats caster)
    {
        PlayerController pc = caster != null ? caster.GetComponent<PlayerController>() : null;
        if (pc != null) return pc.FacingDirection;
        Vector3 fwd = caster != null ? -caster.transform.forward : Vector3.forward;
        fwd.y = 0f;
        return fwd.sqrMagnitude > 0.01f ? fwd.normalized : Vector3.forward;
    }

    float _basicCd;
    bool _slashVertical;

    // Ataque basico de espada com o clique esquerdo.
    public void BasicAttack(PlayerStats caster)
    {
        if (caster == null || caster.Dead || _basicCd > 0f) return;
        _basicCd = 0.45f;
        PowerData basic = new PowerData { name = "Ataque", type = "melee", range = 2.6f, arc = 0.1f, knock = 1f };
        BuildStats bs = BuildItems.Stats();
        float dmg = (caster.Data != null ? caster.Data.damage : 8f) * caster.DamageMult * AdminPanel.DamageMultFor("fisico") * (1f + bs.Dmg + bs.Phys);
        MeleeHit(caster, basic, dmg);
        SpawnSlashFx(caster, basic, Color.white);
        SimpleCharacterAnimator anim = caster.GetComponent<SimpleCharacterAnimator>();
        if (anim != null) anim.PlayAttack();
        SagaCharacterAnimator sagaAnim = caster.GetComponent<SagaCharacterAnimator>();
        if (sagaAnim != null) sagaAnim.PlayAttack();
    }

    void Update()
    {
        if (_basicCd > 0f) _basicCd -= Time.deltaTime;
    }

    // Retorna false quando o poder falhou e deve ser reembolsado (sem alvo).
    public bool CastPower(PlayerStats caster, PowerData power, int slot)
    {
        if (caster == null || power == null) return false;
        float dmg = ScaledDamage(caster, power, slot);
        Vector3 pos = caster.transform.position;
        Color color = ColorFromHex(caster.Data != null ? caster.Data.color : "#ffffff");

        switch (power.type)
        {
            case "projectile":
                SpawnProjectile(caster, power, dmg);
                break;

            case "melee":
                {
                    int n = MeleeHit(caster, power, dmg);
                    SpawnSlashFx(caster, power, color);
                    return n >= 0;
                }

            case "aoe":
                {
                    if (power.distance > 0f)
                    {
                        PlayerController pc2 = caster.GetComponent<PlayerController>();
                        if (pc2 != null) pc2.Blink(power.distance);
                        pos = caster.transform.position;
                    }
                    Vector3 center = power.distance > 0f ? pos : AimTargetPoint(caster, 7f);
                    SpawnRingFx(center, power.range, color, 0.7f);
                    SpawnBurstFx(center + Vector3.up, color, 18, power.range);
                    int hits = DamageInRadius(caster, center, power.range, dmg, power);
                    if (power.resist > 0f && power.duration > 0f)
                    {
                        caster.ResistMult = power.resist;
                        caster.ResistT = power.duration;
                    }
                    if (power.healSelf > 0f && hits > 0) caster.Heal(power.healSelf);
                    if (power.healParty > 0f || power.revivePct > 0f)
                    {
                        GameManager gm2 = GameManager.Instance;
                        if (gm2 != null)
                        {
                            if (power.revivePct > 0f) gm2.ReviveAllies(power.revivePct);
                            if (gm2.Party != null)
                                foreach (PlayerStats ally in gm2.Party)
                                    if (ally != null && !ally.Dead) ally.Heal(power.healParty);
                        }
                    }
                    break;
                }

            case "heal":
                {
                    SpawnRingFx(pos, 6f, new Color(0.49f, 1f, 0.61f), 0.8f);
                    caster.Heal(power.healSelf);
                    GameManager gm = GameManager.Instance;
                    if (gm != null && gm.Party != null)
                        foreach (PlayerStats p in gm.Party)
                            if (p != null && p != caster && !p.Dead) p.Heal(power.healAllies);
                    break;
                }

            case "shield":
                {
                    SpawnRingFx(pos, power.range, new Color(1f, 0.89f, 0.48f), 0.8f);
                    GameManager gm = GameManager.Instance;
                    if (gm != null && gm.Party != null)
                        foreach (PlayerStats p in gm.Party)
                        {
                            if (p == null || p.Dead) continue;
                            float d = Vector3.Distance(p.transform.position, pos);
                            if (p == caster || d <= power.range)
                            {
                                p.Shield = power.shield;
                                p.ShieldT = power.duration;
                            }
                        }
                    break;
                }

            case "summon":
                {
                    SpawnRingFx(pos, 2f, new Color(0.22f, 0.88f, 0.48f), 0.9f);
                    for (int i = 0; i < power.count; i++)
                    {
                        float ang = (i / (float)Mathf.Max(1, power.count)) * Mathf.PI * 2f;
                        Vector3 sp = pos + new Vector3(Mathf.Cos(ang) * 2.4f, 0f, Mathf.Sin(ang) * 2.4f);
                        SummonSkeleton(sp, power.strong, power.duration);
                    }
                    // Vida ao Morto também atordoa ao redor (raio 6, 1.5 s).
                    if (power.range > 0f && power.stun > 0f)
                        DamageInRadius(caster, pos, power.range, 0f, power);
                    break;
                }

            case "blink":
                {
                    SpawnBurstFx(pos + Vector3.up, new Color(0.22f, 0.88f, 0.48f), 10, 2f);
                    PlayerController pc = caster.GetComponent<PlayerController>();
                    if (pc != null) pc.Blink(power.distance > 0f ? power.distance : 9f);
                    SpawnBurstFx(caster.transform.position + Vector3.up, new Color(0.22f, 0.88f, 0.48f), 10, 2f);
                    break;
                }

            case "dash":
                {
                    PlayerController pc = caster.GetComponent<PlayerController>();
                    if (pc != null) pc.StartDash(Facing(caster));
                    SpawnBurstFx(pos + Vector3.up * 0.6f, new Color(1f, 0.69f, 0.54f), 10, 3f);
                    break;
                }

            case "charm":
                {
                    EnemyAI best = NearestEnemy(pos, power.range > 0f ? power.range : 14f,
                        e => e != null && !e.IsFriendly && e.Data != null && e.Data.type != "knight");
                    if (best == null)
                    {
                        UiBridge.Toast("Nenhum alvo ao alcance");
                        return false;
                    }
                    best.Charm(power.duration);
                    best.Heal(Mathf.Min(best.MaxHp, best.Hp + 20f));
                    SpawnRingFx(best.transform.position, 2.5f, new Color(0.6f, 0.16f, 1f), 0.6f);
                    break;
                }

            case "buff":
                {
                    caster.DamageMult = power.damageMult > 0f ? power.damageMult : 1.6f;
                    caster.DamageT = power.duration;
                    if (power.resetCooldowns && caster.Cooldowns != null)
                        for (int i = 0; i < caster.Cooldowns.Length; i++) caster.Cooldowns[i] = 0f;
                    SpawnRingFx(pos, power.range > 0f ? power.range : 6f, new Color(1f, 0.19f, 0.19f), 0.7f);
                    // Grito de Guerra também atordoa ao redor (1 s, sem dano).
                    if (power.range > 0f && power.stun > 0f)
                        DamageInRadius(caster, pos, power.range, 0f, power);
                    break;
                }

            case "reviveAll":
                {
                    SpawnRingFx(pos, 14f, new Color(0.69f, 0.24f, 1f), 1f);
                    GameManager gm = GameManager.Instance;
                    if (gm != null)
                    {
                        float pct = power.revivePct > 0f ? power.revivePct : 0.4f;
                        gm.ReviveAllies(pct);
                        foreach (PlayerStats p in gm.Party)
                        {
                            if (p == null || p.Dead) continue;
                            p.HealFull();
                            if (p != caster) p.Cooldowns = new float[5];
                        }
                    }
                    UiBridge.Toast("O destino foi reescrito…");
                    break;
                }

            default:
                Debug.LogWarning("[Combat] Tipo de poder desconhecido: " + power.type);
                return false;
        }
        return true;
    }

    // ---------- dano ----------

    public float ScaledDamage(PlayerStats caster, PowerData power, int slot)
    {
        GameManager gm = GameManager.Instance;
        int level = gm != null && gm.Levels != null ? gm.Levels.Level : 1;
        float mult = caster.SkillDamageMult(slot)
            * LevelSystem.LevelDamageMult(power.dtype, level)
            * caster.DamageMult;
        if (gm != null && gm.Difficulty != null) mult *= gm.Difficulty.PlayerMult;
        mult *= AdminPanel.DamageMultFor(power.dtype);
        BuildStats bs = BuildItems.Stats();
        mult *= 1f + bs.Dmg + (power.dtype == "magico" ? bs.Magic : bs.Phys);
        return power.damage * mult;
    }

    // Aplica dano com os afixos da build: crítico x2, roubo de vida,
    // queimadura (item + poder) e chance de gelo desacelerar.
    public void ApplyHit(PlayerStats caster, EnemyAI e, float dmg, Vector3 from,
        float knock, float stun, float slow, float powerBurn = 0f)
    {
        if (e == null || dmg <= 0f) return;
        BuildStats bs = BuildItems.Stats();
        bool crit = Random.value < bs.Crit;
        float dealt = crit ? dmg * 2f : dmg;
        e.TakeDamage(dealt, from, knock, stun, slow);
        if (crit) DamageNumber.Spawn(e.transform.position, Mathf.RoundToInt(dealt), new Color(1f, 0.55f, 0.1f));
        if (caster != null && bs.Lifesteal > 0f && !caster.Dead)
            caster.Heal(dealt * bs.Lifesteal);
        float burn = bs.Burn + powerBurn;
        if (burn > 0f) e.ApplyBurn(burn, 3f);
        if (bs.Frost > 0f && Random.value < bs.Frost) e.ApplyStatus(0f, 0f, 2f, from);
    }

    // Dano em cone à frente (melee). Retorna nº de acertos.
    public int MeleeHit(PlayerStats caster, PowerData power, float dmg)
    {
        int n = 0;
        Vector3 pos = caster.transform.position;
        Vector3 fwd = Facing(caster);
        SpawnSystem sp = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
        if (sp == null) return 0;
        float arc = power.arc > 0f ? power.arc : 0.25f;
        foreach (EnemyAI e in new List<EnemyAI>(sp.Enemies))
        {
            if (e == null || e.IsFriendly) continue;
            Vector3 d = e.transform.position - pos;
            d.y = 0f;
            float dist = d.magnitude;
            float r = e.Data != null ? e.Data.radius : 0.5f;
            if (dist - r <= power.range && (dist < 0.2f || Vector3.Dot(d.normalized, fwd) >= arc))
            {
                ApplyHit(caster, e, dmg, pos, power.knock, power.stun, 0f, power.burn);
                n++;
            }
        }
        return n;
    }

    // Dano em raio ao redor de um ponto. Retorna nº de acertos.
    public int DamageInRadius(PlayerStats caster, Vector3 center, float radius, float dmg, PowerData power)
    {
        int n = 0;
        SpawnSystem sp = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
        if (sp == null) return 0;
        foreach (EnemyAI e in new List<EnemyAI>(sp.Enemies))
        {
            if (e == null || e.IsFriendly) continue;
            Vector3 d = e.transform.position - center;
            d.y = 0f;
            float r = e.Data != null ? e.Data.radius : 0.5f;
            if (d.magnitude - r <= radius)
            {
                if (dmg > 0f)
                    ApplyHit(caster, e, dmg, center, power != null ? power.knock : 0f,
                        power != null ? power.stun : 0f, power != null ? power.slow : 0f,
                        power != null ? power.burn : 0f);
                else if (power != null)
                    e.ApplyStatus(power.knock, power.stun, power.slow, center);
                n++;
            }
        }
        return n;
    }

    public EnemyAI NearestEnemy(Vector3 pos, float maxDist, System.Func<EnemyAI, bool> filter = null)
    {
        SpawnSystem sp = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
        if (sp == null) return null;
        EnemyAI best = null;
        float bd = maxDist;
        foreach (EnemyAI e in sp.Enemies)
        {
            if (e == null || e.IsFriendly) continue;
            if (filter != null && !filter(e)) continue;
            float d = Vector3.Distance(e.transform.position, pos);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    // Ponto do AoE: inimigo mais próximo em até 14 m, senão 7 m à frente.
    public Vector3 AimTargetPoint(PlayerStats caster, float aheadDist)
    {
        Vector3 pos = caster.transform.position;
        EnemyAI target = NearestEnemy(pos, 14f);
        if (target != null) return target.transform.position;
        Vector3 fwd = Facing(caster);
        return pos + fwd * aheadDist;
    }

    void SummonSkeleton(Vector3 pos, bool strong, float life)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Spawner == null) return;
        GameObject go = gm.Spawner.SpawnEnemy("esqueleto", pos, 1f, 1);
        if (go == null) return;
        EnemyAI ai = go.GetComponent<EnemyAI>();
        float summonMult = 1f + BuildItems.Stats().Summon;
        if (ai != null) ai.SetupFriendly((strong ? 18f : 9f) * summonMult, (life > 0f ? life : 14f) * summonMult, strong ? 5.4f : 4.6f);
    }

    // ---------- projéteis e efeitos ----------

    void SpawnProjectile(PlayerStats caster, PowerData power, float dmg)
    {
        Vector3 pos = caster.transform.position;
        Vector3 fwd = Facing(caster);
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Projétil " + power.name;
        go.transform.position = pos + fwd * 0.9f + Vector3.up * 1.25f;
        float size = power.rarity >= 3 ? 0.38f : 0.24f;
        go.transform.localScale = Vector3.one * size * 2f;
        var rend = go.GetComponent<Renderer>();
        if (rend != null) rend.material = FxMaterial(ColorFromHex(caster.Data != null ? caster.Data.color : "#ffffff"));
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        TrailRenderer trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.28f;
        trail.startWidth = 0.32f;
        trail.endWidth = 0f;
        trail.material = FxMaterial(ColorFromHex(caster.Data != null ? caster.Data.color : "#ffffff"));
        var proj = go.AddComponent<ProjectileBehaviour>();
        proj.Setup(fwd * (power.speed > 0f ? power.speed : 20f), dmg,
            power.range > 0f ? power.range : 26f, power.pierce, 0.9f,
            power.knock, power.stun, power.slow, caster, power.burn);
        _projectiles.Add(go);
    }

    public void SpawnRingFx(Vector3 center, float radius, Color color, float duration)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Anel FX";
        go.transform.position = new Vector3(center.x, 0.15f, center.z);
        go.transform.localScale = new Vector3(radius * 2f, 0.05f, radius * 2f);
        var rend = go.GetComponent<Renderer>();
        if (rend != null) rend.material = FxMaterial(color);
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        var fx = go.AddComponent<TempFx>();
        fx.Setup(duration, 1.4f); // cresce até 1.4x o tamanho inicial
        _fx.Add(go);
    }

    public void SpawnBurstFx(Vector3 center, Color color, int count, float spread)
    {
        for (int i = 0; i < count; i++)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Explosão FX";
            Vector3 off = new Vector3(Random.Range(-spread, spread), Random.Range(0f, spread), Random.Range(-spread, spread));
            go.transform.position = center + off * 0.3f;
            go.transform.localScale = Vector3.one * Random.Range(0.2f, 0.5f);
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.material = FxMaterial(color);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var fx = go.AddComponent<TempFx>();
            fx.Setup(Random.Range(0.4f, 0.8f), 0f);
            _fx.Add(go);
        }
    }

    void SpawnSlashFx(PlayerStats caster, PowerData power, Color color)
    {
        // Traco de espada na frente do personagem, alternando
        // horizontal e vertical a cada golpe.
        _slashVertical = !_slashVertical;
        Vector3 fwd = Facing(caster);
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Corte FX";
        go.transform.position = caster.transform.position + fwd * 1.35f + Vector3.up * 1.25f;
        float len = Mathf.Max(1.8f, power.range * 0.9f);
        go.transform.localScale = _slashVertical
            ? new Vector3(0.09f, len, 0.28f)
            : new Vector3(len, 0.09f, 0.28f);
        float yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, yaw, _slashVertical ? 12f : -18f);
        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null) rend.material = FxMaterial(color);
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        TempFx fx = go.AddComponent<TempFx>();
        fx.Setup(0.22f, 1.25f);
        _fx.Add(go);
    }

    public static Material FxMaterial(Color color)
    {
        Shader s = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null
            ? Shader.Find("Universal Render Pipeline/Unlit")
            : Shader.Find("Unlit/Transparent");
        if (s == null) s = Shader.Find("Unlit/Transparent") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        Material m = new Material(s);
        m.color = color;
        return m;
    }

    public static Color ColorFromHex(string hex)
    {
        Color c = Color.white;
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out Color parsed)) c = parsed;
        return c;
    }

    public void ClearAll()
    {
        foreach (GameObject go in _projectiles) if (go != null) Object.Destroy(go);
        foreach (GameObject go in _fx) if (go != null) Object.Destroy(go);
        _projectiles.Clear();
        _fx.Clear();
    }

    // ---------- comportamentos internos ----------
    // Projétil e efeito temporário são classes públicas de nível superior
    // (no fim do arquivo): MonoBehaviours aninhados/privados podem falhar
    // no AddComponent em algumas versões da Unity.
}

// Projétil: voa em linha reta e dá dano por distância (com perfuração).
public class ProjectileBehaviour : MonoBehaviour
{
    Vector3 _vel;
    float _dmg;
    float _rangeLeft;
    int _pierce;
    float _radius;
    float _knock, _stun, _slow, _burn;
    PlayerStats _caster;
    float _life = 3f;
    readonly List<EnemyAI> _hit = new List<EnemyAI>();

    public void Setup(Vector3 vel, float dmg, float range, int pierce, float radius, float knock = 0f, float stun = 0f, float slow = 0f, PlayerStats caster = null, float burn = 0f)
    {
        _vel = vel;
        _dmg = dmg;
        _rangeLeft = range;
        _pierce = pierce;
        _radius = radius;
        _knock = knock; _stun = stun; _slow = slow; _caster = caster; _burn = burn;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        transform.position += _vel * dt;
        _rangeLeft -= _vel.magnitude * dt;
        _life -= dt;
        if (_life <= 0f || _rangeLeft <= 0f) { Destroy(gameObject); return; }
        SpawnSystem sp = GameManager.Instance != null ? GameManager.Instance.Spawner : null;
        if (sp == null) return;
        foreach (EnemyAI e in new List<EnemyAI>(sp.Enemies))
        {
            if (e == null || e.IsFriendly || _hit.Contains(e)) continue;
            float r = (e.Data != null ? e.Data.radius : 0.5f) + _radius;
            Vector3 flat = e.transform.position - transform.position;
            flat.y = 0f;
            float h = e.Data != null ? e.Data.height : 2f;
            if (flat.magnitude <= r && transform.position.y >= -0.2f && transform.position.y <= h + 0.4f)
            {
                _hit.Add(e);
                if (CombatSystem.Instance != null)
                    CombatSystem.Instance.ApplyHit(_caster, e, _dmg, transform.position - _vel.normalized, _knock, _stun, _slow, _burn);
                else
                    e.TakeDamage(_dmg, transform.position - _vel.normalized, _knock, _stun, _slow);
                if (_pierce > 0) { _pierce--; }
                else { Destroy(gameObject); return; }
            }
        }
    }
}

// Efeito temporário: cresce um pouco, some e se destrói.
public class TempFx : MonoBehaviour
{
    float _t;
    float _dur = 0.6f;
    float _growTo;
    Vector3 _startScale;

    public void Setup(float duration, float growFactor)
    {
        _dur = Mathf.Max(0.1f, duration);
        _growTo = growFactor;
        _startScale = transform.localScale;
    }

    void Update()
    {
        _t += Time.deltaTime;
        float k = Mathf.Clamp01(_t / _dur);
        if (_growTo > 0f)
        {
            float s = Mathf.Lerp(1f, _growTo, k);
            transform.localScale = _startScale * s;
        }
        if (k >= 1f) Destroy(gameObject);
    }
}
