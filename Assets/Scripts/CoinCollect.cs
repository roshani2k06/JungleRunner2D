using UnityEngine;

public sealed class CoinCollect : MonoBehaviour
{
    [SerializeField, Min(0)] private float magnetRange = 3.2f;
    [SerializeField, Min(0)] private float attractionSpeed = 15f;

    public Vector2 PullToward(Vector2 position, Vector2 runner, float seconds)
    {
        if ((runner - position).sqrMagnitude >= magnetRange * magnetRange) return position;
        return Vector2.MoveTowards(position, runner, attractionSpeed * seconds);
    }

    public void Collect(ScoreManager score) => score.AddCoin();
}
