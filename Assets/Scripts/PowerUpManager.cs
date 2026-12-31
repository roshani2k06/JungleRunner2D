using UnityEngine;

public sealed class PowerUpManager : MonoBehaviour
{
    [SerializeField] private float magnetDuration = 8f;
    [SerializeField] private float boostDuration = 5f;
    [SerializeField] private float shieldDuration = 14f;
    [SerializeField] private float mudDuration = 1.7f;
    public float Magnet { get; private set; }
    public float Boost { get; private set; }
    public float Shield { get; private set; }
    public float Mud { get; private set; }
    public float SpeedMultiplier => (Boost > 0 ? 1.22f : 1f) * (Mud > 0 ? .65f : 1f);
    public void ResetEffects() => Magnet = Boost = Shield = Mud = 0;
    public void Tick(float dt)
    {
        Magnet = Mathf.Max(0, Magnet - dt);
        Boost = Mathf.Max(0, Boost - dt);
        Shield = Mathf.Max(0, Shield - dt);
        Mud = Mathf.Max(0, Mud - dt);
    }

    public void MagnetPickup() => Magnet = magnetDuration;
    public void BoostPickup() => Boost = boostDuration;
    public void ShieldPickup() => Shield = shieldDuration;
    public void EnterMud() => Mud = mudDuration;

    public bool BlockHit()
    {
        if (Shield <= 0) return false;
        Shield = 0;
        return true;
    }
}
