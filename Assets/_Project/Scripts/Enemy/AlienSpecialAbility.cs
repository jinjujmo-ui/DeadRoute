using UnityEngine;
using UnityEngine.AI;
using static DeadRoute.MonsterType;

namespace DeadRoute
{
    public sealed class AlienSpecialAbility : MonoBehaviour
    {
        AlienAI actor;
        DayManager game;
        NavMeshAgent agent;
        SpecialSettings spec;
        MonsterType type;
        Vector3 target, direction;
        Transform marker, timer, orb;
        float until, ready, nextPath, distanceLeft;
        bool reserved;
        public bool Busy { get; private set; }
        bool Active => Busy && actor.State == AlienState.SpecialActive;
        Vector3 Here => transform.position;
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        internal void Init(AlienAI source, DayManager owner)
        {
            actor = source;
            game = owner;
            agent = actor.agent;
            type = actor.Data.monsterType;
            spec = actor.Data.special;
        }

        public int Mitigate(int damage) => Active && type == Tank && damage > 0
            ? Mathf.Max(1, Mathf.RoundToInt(damage * spec.multiplier)) : damage;

        public float SlowAt(Vector3 p) => Active && type == AreaControl &&
            Flat(p-target).sqrMagnitude <= spec.radius * spec.radius ? spec.multiplier : 1;

        internal bool Tick(Vector3 player, float distance)
        {
            if (!isActiveAndEnabled) return false;
            if (Busy)
            {
                if (actor.State == AlienState.SpecialWindup && Time.time >= until) Activate();
                else if (Active && (Time.time >= until || Finished(player))) Recover();
                else if (actor.State == AlienState.SpecialRecovery && Time.time >= until) Busy = false;
                return Busy;
            }
            if (distance > actor.detection) return false;
            bool clear = !Physics.Linecast(Here+Vector3.up, player+Vector3.up, 1, QueryTriggerInteraction.Ignore);
            if (clear && !orb && Time.time >= ready && distance <= spec.range &&
                distance > (type == Charger ? 3f : type == Tank ? 0 : actor.reach) &&
                game.activeSpecials < game.spawnManager.simultaneous)
            {
                Begin(player);
                return true;
            }
            if (type != Ranged || !clear || distance > spec.range * .85f) return false;
            if (distance < spec.range * .42f)
            {
                var away = Flat(Here-player).normalized;
                if (!NavMesh.SamplePosition(Here + away*3, out var spot, 1, agent.areaMask) ||
                    agent.Raycast(spot.position, out _)) return false;
                Follow(spot.position);
            }
            else
            {
                agent.isStopped = true;
                Face(Flat(player-Here));
                actor.Animate(AlienState.Idle,"Idle");
            }
            return true;
        }

        void Face(Vector3 dir)
        {
            if (dir.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(dir);
        }

        void Follow(Vector3 goal)
        {
            agent.isStopped = false;
            if (Time.time >= nextPath)
            {
                agent.SetDestination(goal);
                nextPath = Time.time + .15f;
            }
            actor.Animate(AlienState.Chase,"Chase");
        }

        void Begin(Vector3 player)
        {
            Busy = reserved = true;
            game.activeSpecials++;
            target = player;
            direction = Flat(player-Here).normalized;
            distanceLeft = Flat(player-Here).magnitude;
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
            Face(direction);
            actor.Animate(AlienState.SpecialWindup,"Idle");
            until = Time.time + spec.windup * game.spawnManager.windupScale;
            AudioManager.Play(type == Speed ? Cue.Rush : Cue.Charge, Here);
            if (type == Charger)
            {
                marker = AbilityVisual.Shape(game, PrimitiveType.Cube, Here + direction*distanceLeft*.5f + Vector3.up*.08f,
                    new Vector3(agent.radius*2,.045f,distanceLeft), Color.red);
                marker.forward = direction;
            }
            else if (type == AreaControl) Field(Color.yellow);
            else if (type != Speed)
                marker = AbilityVisual.Shape(game, PrimitiveType.Sphere, Here+Vector3.up*1.9f,
                    Vector3.one*.53f, type == Tank ? Color.cyan : Color.magenta);
            if (until <= Time.time) Activate();
        }

        void Field(Color color)
        {
            marker = AbilityVisual.Shape(game,PrimitiveType.Cylinder,target+Vector3.up*.055f,
                new Vector3(spec.radius*2,.022f,spec.radius*2),color, Active ? spec.effectPrefab : null);
        }

        void Activate()
        {
            Clear(ref marker);
            until = Time.time + spec.duration;
            actor.Animate(AlienState.SpecialActive, type == Tank ? "Idle" :
                type == Speed || type == Charger ? "Chase" : "Attack");
            if (type == Charger || type == Ranged || type == AreaControl)
                GetComponent<MonsterAudio>()?.Emit(Cue.Attack);
            else if (type == Tank) AudioManager.Play(Cue.Signal,Here);
            switch (type)
            {
                case Speed:
                    agent.speed = actor.speed * spec.velocity;
                    agent.isStopped = false;
                    agent.SetDestination(target);
                    marker = AbilityVisual.Shape(game,PrimitiveType.Cube,Here,
                        new Vector3(.28f,.12f,1.4f),Color.yellow,spec.effectPrefab);
                    marker.SetParent(transform,true);
                    marker.localPosition = new Vector3(0,.45f,-.9f);
                    marker.localRotation = Quaternion.identity;
                    break;
                case Charger:
                    agent.updateRotation = false;
                    break;
                case Tank:
                    marker = AbilityVisual.Shape(game,PrimitiveType.Cylinder,Here+Vector3.up*.35f,
                        new Vector3(2,.15f,2),Color.cyan,spec.effectPrefab);
                    break;
                case Ranged:
                    orb = AbilityVisual.Shape(game,PrimitiveType.Sphere,Here+Vector3.up,
                        Vector3.one*.46f,Color.magenta,spec.effectPrefab);
                    orb.gameObject.AddComponent<EnergyOrb>().Launch(game,direction,spec.velocity,spec.duration,actor.power);
                    until = Time.time + .25f;
                    break;
                case AreaControl:
                    Field(new Color(.45f,.16f,.85f));
                    timer = AbilityVisual.Shape(game,PrimitiveType.Cube,target+Vector3.up*.11f,
                        new Vector3(2*spec.radius,.04f,.14f),Color.white);
                    game.player.fields.Add(this);
                    break;
            }
        }

        bool Finished(Vector3 player)
        {
            switch (type)
            {
                case Speed:
                    if (Flat(player-Here).magnitude <= actor.reach) return true;
                    if (Time.time >= nextPath) { agent.SetDestination(player); nextPath = Time.time+.15f; }
                    break;
                case Charger:
                    float step = Mathf.Min(distanceLeft, spec.velocity * Time.deltaTime);
                    if (step <= .001f || agent.Raycast(Here + direction*step, out _)) return true;
                    float radius = agent.radius;
                    if (Physics.CapsuleCast(Here+Vector3.up*(radius+.08f), Here+Vector3.up*Mathf.Max(radius+.08f,agent.height-radius),
                        radius,direction,out var hit,step+.03f,1 | (1 << game.player.gameObject.layer),QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider.GetComponentInParent<PlayerController>() == game.player)
                            game.Health.Damage(actor.power);
                        return true;
                    }
                    agent.Move(direction*step);
                    distanceLeft -= step;
                    break;
                case AreaControl:
                    timer.localScale = new Vector3(2*spec.radius*Mathf.Clamp01((until-Time.time)/spec.duration),.04f,.14f);
                    break;
            }
            return false;
        }

        void Recover()
        {
            Release();
            actor.Animate(AlienState.SpecialRecovery,"Idle");
            until = Time.time + spec.recovery;
            ready = until + spec.cooldown * game.spawnManager.cooldownScale;
        }

        static void Clear(ref Transform effect)
        {
            if (effect) { effect.gameObject.SetActive(false); Destroy(effect.gameObject); }
            effect = null;
        }

        void Release()
        {
            if (!reserved) return;
            reserved = false;
            if (game)
            {
                game.activeSpecials--;
                if (game.player) game.player.fields.Remove(this);
            }
            Clear(ref marker);
            Clear(ref timer);
            if (agent && agent.isOnNavMesh)
            {
                agent.speed = actor.speed;
                agent.updateRotation = true;
                agent.isStopped = true;
            }
        }

        internal void Cancel()
        {
            Release();
            Clear(ref orb);
            Busy = false;
        }

        void OnDisable() => Cancel();
    }
}
