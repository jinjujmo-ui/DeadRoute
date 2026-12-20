using UnityEngine;

namespace DeadRoute
{
    public enum MonsterType { Basic, Speed, Charger, Tank, Ranged, AreaControl }

    [System.Serializable]
    public class SpecialSettings
    {
        [Min(0)] public float cooldown = 5, windup = .6f, recovery = .4f;
        [Min(.1f)] public float range = 9, duration = 1, velocity = 5, radius = 2.4f;
        [Range(.15f,1)] public float multiplier = .55f;
        public GameObject effectPrefab;
    }

    [CreateAssetMenu(menuName = "Dead Route/Monster Data")]
    public sealed class MonsterData : ScriptableObject
    {
        public string monsterID, displayName;
        public AlienAI prefab;
        [Min(1)] public int maxHealth = 40;
        [Min(.1f)] public float movementSpeed = 2;
        [Min(1)] public int attackDamage = 7;
        [Min(.1f)] public float detectionRange = 60, attackRange = 1.6f;
        [Min(1)] public int dropAmount = 1;
        [Min(0)] public float spawnWeight = 1;
        [Range(1,7)] public int unlockDay = 1;
        public bool bossOnly;
        public MonsterType monsterType;
        public SpecialSettings special = new SpecialSettings();
    }
}
