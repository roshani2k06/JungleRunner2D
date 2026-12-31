using UnityEngine;

public sealed class ObstacleMovement : MonoBehaviour
{
    public enum Kind { Coin, Log, Spike, Branch, Mud, Gem, Spring, Spinner, Key, Chest, Rock, Magnet, Shield, Boost }
    public Kind Type { get; private set; }
    public CoinCollect Coin { get; set; }
    public float TrackX { get; private set; }
    public Vector2 Position { get; private set; }
    public Rect Hitbox => new Rect(Position - hitSize / 2f, hitSize);
    public bool Telegraphing { get; private set; }
    private float startY;
    private Vector2 hitSize;
    private SpriteRenderer artwork;
    private SpriteRenderer warning;
    private float artWidth;

    public void Configure(Kind kind, float trackX, float y, Vector2 size, Vector2 collisionSize)
    {
        Type = kind;
        TrackX = trackX;
        startY = y;
        hitSize = collisionSize;
        artwork = JungleArt.Place(transform, kind.ToString().ToLowerInvariant(), size, 3);
        artWidth = artwork.transform.localScale.x;
        if (kind == Kind.Rock)
            warning = JungleArt.Place(transform, "warning", new Vector2(.5f, .5f), 4);
    }

    public void Move(float distance, float time, float dt, bool magnet, Vector2 target)
    {
        float x = TrackX - distance;
        float y = startY;
        switch (Type)
        {
            case Kind.Log:
                x += Mathf.Sin(time * 2.5f + TrackX) * .72f;
                artwork.transform.localRotation = Quaternion.Euler(0, 0, (distance - x) * 60f);
                break;
            case Kind.Spinner:
                y += Mathf.Sin(time * 3f + TrackX) * .28f;
                artwork.transform.localRotation = Quaternion.Euler(0, 0, -time * 225f);
                break;
            case Kind.Rock:
                Telegraphing = x > 1.1f;
                y += 3.9f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-1.8f, 1.1f, x));
                warning.enabled = x > -1.6f;
                warning.transform.localPosition = new Vector3(0, GameManager.Floor + .29f - y, 0);
                warning.color = new Color(1, 1, 1, .65f + .3f * Mathf.Sin(time * 15));
                artwork.color = Telegraphing ? new Color(1, .65f, .4f, .65f + .3f * Mathf.Sin(time * 15)) : Color.white;
                break;
            case Kind.Coin:
                Vector3 spin = artwork.transform.localScale;
                spin.x = artWidth * (.37f + .63f * Mathf.Abs(Mathf.Cos(time * 6 + TrackX)));
                artwork.transform.localScale = spin;
                if (magnet && Coin != null)
                {
                    Vector2 pulled = Coin.PullToward(new Vector2(x, y), target, dt);
                    TrackX = pulled.x + distance;
                    startY = pulled.y;
                    x = pulled.x;
                    y = pulled.y;
                }
                break;
        }
        Position = new Vector2(x, y);
        transform.position = Position;
    }
}
