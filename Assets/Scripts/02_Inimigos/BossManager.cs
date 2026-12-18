using System.Collections.Generic;
using UnityEngine;

// Bosses: um por canto do mapa (colosso, dragão, rainha, rei troll), cada um
// renasce 90 s depois de morto no seu canto. Boss morto dropa 2 corações
// + 2 manas. A barra de HP do boss mais próximo é da UI (NearestAliveBoss).
public class BossManager : MonoBehaviour
{
    class BossState
    {
        public BossData data;
        public bool alive;
        public float respawnT;
        public EnemyAI enemy;
    }

    readonly List<BossState> _bosses = new List<BossState>();
    int _bossCycle;
    float _age;

    void Awake()
    {
        MonstersFile mf = GameData.LoadMonsters();
        if (mf != null && mf.bosses != null)
            foreach (BossData b in mf.bosses)
                if (b != null) _bosses.Add(new BossState { data = b, alive = false, respawnT = 0f });
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsPaused || gm.IsGameOver) return;
        _age += Time.deltaTime;
        foreach (BossState b in _bosses)
        {
            if (b.alive) continue;
            b.respawnT -= Time.deltaTime;
            if (b.respawnT <= 0f)
            {
                SpawnBoss(b.data.type, true, _age > 1f);
                b.respawnT = b.data.respawnSeconds > 0f ? b.data.respawnSeconds : 90f;
            }
        }
    }

    public void SpawnAllBosses()
    {
        foreach (BossState b in _bosses) SpawnBoss(b.data.type, true, false);
    }

    public EnemyAI SpawnBoss(string type, bool force = false, bool announce = true)
    {
        BossState state = null;
        foreach (BossState b in _bosses)
            if (b.data.type == type) { state = b; break; }
        if (state == null) return null;
        if (state.alive && !force) return null;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.Spawner == null) return null;
        float x = state.data.position != null && state.data.position.Length > 0 ? state.data.position[0] : 0f;
        float z = state.data.position != null && state.data.position.Length > 1 ? state.data.position[1] : 0f;
        GameObject go = gm.Spawner.SpawnEnemy(type, new Vector3(x, 0f, z), 1f, 1);
        if (go == null) return null;
        EnemyAI ai = go.GetComponent<EnemyAI>();
        if (ai == null) return null;
        state.alive = true;
        state.enemy = ai;
        state.respawnT = state.data.respawnSeconds > 0f ? state.data.respawnSeconds : 90f;
        if (announce) UiBridge.Toast(state.data.name + " despertou!");
        return ai;
    }

    // /boss [n]: gira pelos 4 bosses em ordem (colosso, dragão, rainha, rei troll).
    public EnemyAI SpawnNextBoss()
    {
        if (_bosses.Count == 0) return null;
        BossState b = _bosses[_bossCycle % _bosses.Count];
        _bossCycle++;
        return SpawnBoss(b.data.type, true);
    }

    public EnemyAI NearestAliveBoss(Vector3 fromPos)
    {
        EnemyAI best = null;
        float bd = float.MaxValue;
        foreach (BossState b in _bosses)
        {
            if (!b.alive || b.enemy == null) continue;
            float d = Vector3.Distance(b.enemy.transform.position, fromPos);
            if (d < bd) { bd = d; best = b.enemy; }
        }
        return best;
    }

    public void OnBossDied(EnemyAI enemy)
    {
        if (enemy == null || enemy.Data == null) return;
        BossState state = null;
        foreach (BossState b in _bosses)
            if (b.data.type == enemy.Data.type) { state = b; break; }
        if (state == null) return;
        state.alive = false;
        state.enemy = null;
        state.respawnT = state.data.respawnSeconds > 0f ? state.data.respawnSeconds : 90f;
        // Drop do boss: 2 corações + 2 manas ao redor.
        Vector3 p = enemy.transform.position;
        int hearts = state.data.dropsHearts > 0 ? state.data.dropsHearts : 2;
        int manas = state.data.dropsMana > 0 ? state.data.dropsMana : 2;
        for (int i = 0; i < hearts; i++)
            Pickup.Spawn("heart", p + new Vector3(-1.2f + i * 2.4f, 0f, 0f));
        for (int i = 0; i < manas; i++)
            Pickup.Spawn("mana", p + new Vector3(0f, 0f, -1.2f + i * 2.4f));
        UiBridge.Toast(enemy.Data.name + " derrotado!");
    }

    // Usado pelo RestartGame: zera os estados para respawnar os 4.
    public void ResetAll()
    {
        foreach (BossState b in _bosses)
        {
            b.alive = false;
            b.enemy = null;
            b.respawnT = 0f;
        }
        _bossCycle = 0;
    }
}
