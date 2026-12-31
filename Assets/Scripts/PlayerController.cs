using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private float jumpSpeed = 8.7f;
    [SerializeField] private float secondJumpSpeed = 8.2f;
    [SerializeField] private float gravity = 20f;
    public float Feet { get; private set; }
    public bool Grounded { get; private set; }
    public bool Sliding => Grounded && slideTime > 0;
    public Rect Hitbox => new Rect(-3.25f, Feet + .06f, .50f, Sliding ? .40f : 1.06f);
    private float velocity, slideTime, jumpBuffer, coyoteTime;
    private int jumps;
    private SpriteRenderer sprite;
    private SpriteRenderer aura;
    private float animationTime;

    public void Initialize()
    {
        sprite = GetComponent<SpriteRenderer>();
        sprite.sortingOrder = 6;
        aura = JungleArt.Place(transform, "aura", new Vector2(1.45f, 1.45f), 7);
        aura.transform.localPosition = new Vector3(0, .60f, 0);
        ResetRunner();
    }

    public void ResetRunner()
    {
        Feet = GameManager.Floor;
        velocity = slideTime = jumpBuffer = coyoteTime = animationTime = 0;
        jumps = 0;
        Grounded = true;
        Render(0, false);
    }

    public void QueueJump() => jumpBuffer = .13f;
    public void Slide() => slideTime = .85f;
    public void Bounce()
    {
        velocity = jumpSpeed * 1.45f;
        jumps = 1;
        Grounded = false;
        coyoteTime = 0;
    }

    public bool Step(float dt, bool hasGround)
    {
        slideTime = Mathf.Max(0, slideTime - dt);
        coyoteTime = Grounded ? .09f : Mathf.Max(0, coyoteTime - dt);
        if (jumpBuffer > 0 && jumps < 2)
        {
            if (jumps == 0 && !Grounded && coyoteTime <= 0) jumps = 1;
            velocity = jumps++ == 0 ? jumpSpeed : secondJumpSpeed;
            Grounded = false;
            slideTime = jumpBuffer = coyoteTime = 0;
            Advance(dt, hasGround);
            return true;
        }
        jumpBuffer = Mathf.Max(0, jumpBuffer - dt);
        Advance(dt, hasGround);
        return false;
    }

    private void Advance(float dt, bool hasGround)
    {
        float before = Feet;
        velocity -= gravity * dt;
        Feet += velocity * dt;
        Grounded = hasGround && velocity <= 0 && before >= GameManager.Floor - .001f && Feet <= GameManager.Floor;
        if (!Grounded) return;
        Feet = GameManager.Floor;
        velocity = 0;
        jumps = 0;
    }

    public void Render(float dt, bool shield)
    {
        animationTime += dt;
        string frame = Sliding ? "slide" : !Grounded ? (velocity > 0 ? "jump" : "fall") :
            "run" + (Mathf.FloorToInt(animationTime * 13f) % 6);
        sprite.sprite = JungleArt.Sprite(frame);
        transform.localScale = new Vector3(1, Sliding ? .65f : 1, 1);
        aura.enabled = shield;
        transform.position = new Vector3(-3, Feet, 0);
    }
}
