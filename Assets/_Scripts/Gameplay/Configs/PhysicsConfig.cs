using UnityEngine;

namespace _Scripts.Gameplay.Configs
{
    [CreateAssetMenu(fileName = "PhysicsConfig", menuName = "ColorCutting/Physics")]
    public sealed class PhysicsConfig : ScriptableObject
    {
        public int FloorLayer = 8;

        [Header("Rope Collision")]
        public LayerMask RopeCollisionMask;
        [Range(0.01f, 0.5f)] public float BeadRadius = 0.12f;
        [Range(0f, 1f)] public float CollisionRestitution = 0.2f;
    }
}