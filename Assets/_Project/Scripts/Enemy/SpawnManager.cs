using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

namespace DeadRoute
{
    [CreateAssetMenu(menuName = "Dead Route/Spawn Manager")]
    public sealed class SpawnManager : ScriptableObject
    {
        [System.Serializable]
        public class Wave
        {
            [Min(1)] public int count = 3;
            [Range(0,1)] public float specialChance = .6f;
            [Min(0)] public int maxSpecial = 4;
            [Min(.1f)] public float health = 1, speed = 1, damage = 1;
        }

        [Min(.1f)] public float healthScale = 1, speedScale = 1, cooldownScale = 1, windupScale = 1;
        [Min(1)] public int maxActive = 6, simultaneous = 2;
        public MonsterData[] monsters;
        public MonsterData boss;
        [Tooltip("Day 1 through Day 6. Day 7 always uses only the boss.")]
        public Wave[] waves;

        public bool Eligible(MonsterData m, int day)
        {
            return day >= 1 && day <= 6 && m && m.prefab && !m.bossOnly && m != boss &&
                (!boss || m.prefab != boss.prefab) && m.unlockDay <= day && m.spawnWeight > 0;
        }

        public MonsterData Pick(int day) => Pick(day, 0);

        MonsterData Pick(int day, int specials)
        {
            if (day == 7) return boss && boss.prefab && boss.bossOnly ? boss : null;
            if (day < 1 || day > 6 || monsters == null || waves == null || waves.Length < day) return null;
            var wave = waves[day-1];
            bool special = specials < wave.maxSpecial && Random.value < wave.specialChance &&
                System.Array.Exists(monsters, m => Eligible(m,day) && m.monsterType != MonsterType.Basic);
            bool Match(MonsterData m) => Eligible(m,day) && (m.monsterType != MonsterType.Basic) == special;
            float total = 0;
            foreach (var m in monsters) if (Match(m)) total += m.spawnWeight;
            float roll = Random.value * total;
            MonsterData last = null;
            foreach (var m in monsters)
            {
                if (!Match(m)) continue;
                last = m;
                roll -= m.spawnWeight;
                if (roll < 0) return m;
            }
            return last;
        }

        public bool TrySpawn(DayManager game, out int count, out AlienAI leader)
        {
            count = 0;
            leader = null;
            int day = game.Day;
            if (day < 1 || day > 7 || (day < 7 && (waves == null || waves.Length < day))) return false;
            Wave wave = day == 7 ? new Wave { count = 1 } : waves[day - 1];
            if (wave == null || wave.count < 1 || (day < 7 && monsters == null)) return false;

            var points = new List<Vector3>();
            var path = new NavMeshPath();
            if (!NavMesh.SamplePosition(game.player.transform.position, out var goal, 3, NavMesh.AllAreas)) return false;
            foreach (var point in game.spawns)
            {
                if (!point || !NavMesh.SamplePosition(point.position, out var hit, 3, NavMesh.AllAreas)) continue;
                if (NavMesh.CalculatePath(hit.position, goal.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete) points.Add(hit.position);
            }
            if (points.Count == 0) return false;

            // Roll the complete wave before creating anything so a missing entry cannot strand a wave.
            int specials = 0;
            var picks = new MonsterData[wave.count];
            for (int i = 0; i < picks.Length; i++)
            {
                picks[i] = Pick(day, specials);
                if (picks[i] && picks[i].monsterType != MonsterType.Basic) specials++;
                if (!picks[i] || !picks[i].prefab.agent || !picks[i].prefab.model) return false;
            }
            count = picks.Length;
            if (day == 7)
            {
                leader = Instantiate(boss.prefab, points[0], Quaternion.identity);
                leader.Init(game, boss, wave);
            }
            else game.StartCoroutine(Deploy(game, day, picks, points, wave));
            return true;
        }

        System.Collections.IEnumerator Deploy(DayManager game, int day, MonsterData[] picks,
            List<Vector3> points, Wave wave)
        {
            var live = new List<AlienAI>();
            for (int i = 0; i < picks.Length; i++)
            {
                while (live.Count >= Mathf.Max(1,maxActive))
                {
                    yield return null;
                    if (!game.Fighting || game.Day != day) yield break;
                    live.RemoveAll(a => !a || a.health <= 0);
                }
                var enemy = Instantiate(picks[i].prefab, points[i % points.Count], Quaternion.identity);
                enemy.Init(game, picks[i], wave);
                live.Add(enemy);
            }
        }
    }
}
