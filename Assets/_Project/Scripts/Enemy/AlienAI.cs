using UnityEngine;
using UnityEngine.AI;

namespace DeadRoute
{
    public enum AlienState { Idle, Chase, Attack, SpecialWindup, SpecialActive, SpecialRecovery, Hit, Death }

    public class AlienAI : MonoBehaviour, IDamageable
    {
        public NavMeshAgent agent;
        public Animator model;
        [Min(1)] public int health = 40, power = 7;
        [Min(.1f)] public float speed = 1.65f, detection = 60, interval = 1.4f;
        public float reach = 1.6f;
        DayManager game;
        float nextAttack, recover, repath;
        MonsterAnimation animationDriver;
        MonsterAudio voice;
        AlienSpecialAbility ability;
        public AlienState State { get; private set; }
        internal void Animate(AlienState state, string key)
        {
            State = state;
            animationDriver.Play(key);
        }
        public MonsterData Data { get; private set; }
        public int MaxHealth { get; private set; }

        public void Init(DayManager owner, MonsterData data, SpawnManager.Wave wave)
        {
            game = owner;
            Data = data;
            voice = gameObject.AddComponent<MonsterAudio>();
            voice.Setup(data);
            MaxHealth = health = Mathf.Max(1, Mathf.RoundToInt(data.maxHealth * wave.health * (data.bossOnly ? 1 : game.spawnManager.healthScale)));
            power = Mathf.Max(1, Mathf.RoundToInt(data.attackDamage * wave.damage));
            agent.speed = speed = data.movementSpeed * wave.speed * (data.bossOnly ? 1 : game.spawnManager.speedScale);
            detection = data.detectionRange;
            reach = data.attackRange;
            animationDriver = GetComponent<MonsterAnimation>();
            if (!animationDriver) animationDriver = gameObject.AddComponent<MonsterAnimation>();
            animationDriver.animator = model;
            if (data.bossOnly) GetComponent<BossRush>().Setup(this, owner);
            else if (data.monsterType != MonsterType.Basic)
            {
                ability = gameObject.AddComponent<AlienSpecialAbility>();
                ability.Init(this, game);
            }
            agent.stoppingDistance = reach * .72f;
            Animate(AlienState.Idle, "Idle");
        }

        void OnDisable() => ability?.Cancel();

        void Update()
        {
            if (health <= 0 || !game || !agent.isOnNavMesh || Time.timeScale == 0) return;
            if (!game.Fighting) ability?.Cancel();
            if (!game.Fighting || Time.time < recover)
            {
                agent.isStopped = true;
                return;
            }
            Vector3 target = game.player.transform.position;
            Vector3 diff = target - transform.position;
            voice.Sense(diff.magnitude, diff.magnitude <= detection, diff.magnitude <= detection && diff.magnitude > reach);
            if (ability && ability.Tick(target, diff.magnitude)) return;
            if (diff.magnitude > detection)
            {
                agent.isStopped = true;
                Animate(AlienState.Idle, "Idle");
            }
            else if (diff.magnitude > reach || Physics.Linecast(transform.position + Vector3.up,
                target + Vector3.up, 1 << 0, QueryTriggerInteraction.Ignore))
            {
                agent.isStopped = false;
                if (Time.time >= repath)
                {
                    agent.SetDestination(target);
                    repath = Time.time + .18f;
                }
                Animate(AlienState.Chase, "Chase");
            }
            else
            {
                agent.isStopped = true;
                diff.y = 0;
                if (diff.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(diff);
                if (Time.time < nextAttack) { Animate(AlienState.Idle, "Idle"); return; }
                Animate(AlienState.Attack, "Attack");
                voice.Emit(Cue.Attack);
                nextAttack = Time.time + interval;
                recover = Time.time + .56f;
                game.Health.Damage(power);
            }
        }

        public void Damage(int amount)
        {
            if (health <= 0 || !game || !game.Fighting) return;
            health -= ability ? ability.Mitigate(amount) : amount;
            if (health > 0)
            {
                voice.Emit(Cue.Hit);
                if (ability && ability.Busy) return;
                Animate(AlienState.Hit, "Hit");
                recover = Time.time + .1f;
                return;
            }
            ability?.Cancel();
            agent.enabled = false;
            GetComponent<Collider>().enabled = false;
            Animate(AlienState.Death, "Death");
            voice.Emit(Cue.Kill);
            game.Defeated(transform.position, Data.dropAmount);
            Destroy(gameObject, 1.6f);
        }
    }
}
