using UnityEngine;

public enum HitboxType { Body, Head }

public class Hitbox : MonoBehaviour
{
    public HitboxType type = HitboxType.Body;
    public float damageMultiplier = 1f;
}
