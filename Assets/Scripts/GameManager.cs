using System.Collections.Generic;
using UnityEngine;
using Kind = ObstacleMovement.Kind;

public sealed class GameManager : MonoBehaviour
{
    public const float Floor = -2.05f;
    public enum RunState { Menu, Running, Paused, Ended }
    [Header("Difficulty")]
    [SerializeField, Min(1)] private float startSpeed = 5.7f;
    [SerializeField, Min(1)] private float maxSpeed = 10.4f;
    [SerializeField, Min(0)] private float acceleration = .025f;
    [Header("Scene References")]
    [SerializeField] private Transform track;
    [SerializeField] private Transform hazards;
    [SerializeField] private Transform coins;
    [SerializeField] private Transform powerUps;
    [SerializeField] private Transform interactables;
    [SerializeField] private PlayerController runner;
    [SerializeField] private ScoreManager score;
    [SerializeField] private PowerUpManager effects;
    [SerializeField] private UIManager ui;
    [SerializeField] private GameObject scenePreview;
    [SerializeField] private JungleEnvironment environment;
    [SerializeField] private Camera view;

    private readonly List<Platform> platforms = new List<Platform>();
    private readonly List<ObstacleMovement> items = new List<ObstacleMovement>();
    private AudioSource sound;
    private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private float nextStart, elapsed, messageTime;
    private int section;
    private string message;
    private System.Random random;
    private sealed class Platform
    {
        public float Start, End, CollapseAt = float.PositiveInfinity;
        public SpriteRenderer Art;
        public bool Crumbles;
    }

    public float Distance { get; private set; }
    public float Speed { get; private set; }
    public RunState State { get; private set; }
    public ScoreManager Score => score;
    public PowerUpManager Effects => effects;
    public string Phase => environment.Phase;
    public string Message => messageTime > 0 ? message : "";
    public string EndReason { get; private set; }
    public bool Muted { get; private set; }
    public bool Practice { get; private set; }
    public string PracticeHint
    {
        get
        {
            if (Distance < 22) return "Try a second jump in the air";
            if (Distance < 29) return "Jump over the rolling log";
            if (Distance < 51) return "Collect the magnet and shield";
            if (Distance < 61) return "Slide under the low branch";
            if (Distance < 71) return "Cross the mud and grab the speed boost";
            if (Distance < 82) return "Jump before the bridge crumbles";
            if (Distance < 94) return "Use the spring to cross the gap";
            if (Distance < 101) return "Time your jump over the spinning hazard";
            if (Distance < 112) return "Pick up the key to open the chest";
            if (Distance < 122) return "Watch for the falling rock warning";
            return "Keep going to see the full day and night cycle";
        }
    }

    private void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.AutoRotation;

        if (scenePreview != null) scenePreview.SetActive(false);
        sound = gameObject.AddComponent<AudioSource>();
        sound.spatialBlend = 0;
        Muted = PlayerPrefs.GetInt("JungleRun2D.Muted", 0) == 1;
        view.orthographic = true;
        view.clearFlags = CameraClearFlags.SolidColor;
        environment.Initialize(view);
        runner.Initialize();
        ui.Bind(this);
        ResetWorld(false);
        State = RunState.Menu;
    }

    private void Update()
    {
        view.orthographicSize = Mathf.Max(4.15f, 8f / view.aspect);
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        if (State == RunState.Running)
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Jump();
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) Slide();
            runner.Render(Time.deltaTime, Effects.Shield > 0);
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
        {
            if (State == RunState.Menu || State == RunState.Ended) StartRun(Practice);
        }
    }

    private void FixedUpdate()
    {
        if (State != RunState.Running) return;
        float dt = Time.fixedDeltaTime;
        elapsed += dt;
        messageTime -= dt;
        Effects.Tick(dt);
        Speed = Mathf.Min(maxSpeed, startSpeed + Distance * acceleration) * Effects.SpeedMultiplier;
        Distance += Speed * dt;

        Platform support = null;
        for (int i = platforms.Count - 1; i >= 0; i--)
        {
            Platform p = platforms[i];
            if (p.End < Distance - 54)
            {
                Destroy(p.Art.gameObject);
                platforms.RemoveAt(i);
                continue;
            }
            PaintPlatform(p);
            float footX = Distance - 3;
            if (footX >= p.Start && footX <= p.End && elapsed < p.CollapseAt) support = p;
        }
        if (runner.Step(dt, support != null)) Play("jump", 420, .13f);
        if (support != null && support.Crumbles && runner.Grounded && float.IsPositiveInfinity(support.CollapseAt))
        {
            support.CollapseAt = elapsed + .55f;
            Say("Bridge crumbling. Jump!");
        }

        for (int i = items.Count - 1; i >= 0; i--)
        {
            ObstacleMovement item = items[i];
            item.Move(Distance, elapsed, dt, Effects.Magnet > 0, runner.Hitbox.center);
            bool collected = false;
            if (!item.Telegraphing && item.Hitbox.Overlaps(runner.Hitbox)) collected = Interact(item);
            if (collected || item.Position.x < -32)
            {
                Destroy(item.gameObject);
                items.RemoveAt(i);
            }
            if (State == RunState.Ended) return;
        }

        if (runner.Feet < -7f)
        {
            End("You fell into a gap");
            return;
        }

        environment.Paint(Distance);
        GenerateAhead();
    }

    public void StartRun(bool practice)
    {
        ResetWorld(practice);
        State = RunState.Running;
    }

    public void ReturnToMenu()
    {
        ResetWorld(false);
        State = RunState.Menu;
    }
    public void Jump() { if (State == RunState.Running) runner.QueueJump(); }
    public void Slide() { if (State == RunState.Running) runner.Slide(); }
    public void TogglePause()
    {
        if (State == RunState.Running) State = RunState.Paused;
        else if (State == RunState.Paused) State = RunState.Running;
    }
    private void OnApplicationPause(bool paused)
    {
        if (paused && State == RunState.Running) State = RunState.Paused;
    }
    public void ToggleSound()
    {
        Muted = !Muted;
        if (Muted) sound.Stop();
        PlayerPrefs.SetInt("JungleRun2D.Muted", Muted ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ResetWorld(bool practice)
    {
        foreach (Platform platform in platforms) Destroy(platform.Art.gameObject);
        foreach (ObstacleMovement item in items) Destroy(item.gameObject);
        platforms.Clear();
        items.Clear();
        Practice = practice;
        random = practice ? new System.Random(41) : new System.Random();
        Distance = elapsed = messageTime = 0;
        Speed = startSpeed;
        section = 0;
        nextStart = 8;
        Score.ResetScore();
        Effects.ResetEffects();
        runner.ResetRunner();
        environment.Paint(0);
        AddPlatform(-40, 8);
        for (int i = 0; i < 5; i++) Add(Kind.Coin, -1 + i * 1.5f, .48f);
        GenerateAhead();
    }

    private void GenerateAhead()
    {
        while (nextStart < Distance + 54)
        {
            float x = nextStart;
            int pattern = section < 12 ? section : random.Next(0, 12);
            // Practice is a fixed route. Normal runs shuffle the challenge order after the opening.
            if (!Practice && section >= 2)
                pattern = section % 4 == 3 ? section % 12 : random.Next(0, 12);

            float length = 10;
            if (pattern == 6) length = 6;
            AddPlatform(x, x + length, pattern == 6);
            switch (pattern)
            {
                case 0:
                    for (int i = 0; i < 5; i++) Add(Kind.Coin, x + 1.8f + 1.5f * i, .55f + Mathf.Sin(i * Mathf.PI / 4) * 2);
                    break;
                case 1: Add(Kind.Log, x + 5f, .38f); break;
                case 2:
                    Add(Kind.Magnet, x + 3.4f, .55f);
                    for (int i = 0; i < 3; i++) Add(Kind.Coin, x + 5f + i * 1.25f, 1.3f);
                    break;
                case 3: Add(Kind.Shield, x + 4f, .55f); Add(Kind.Spike, x + 7.5f, .25f); break;
                case 4: Add(Kind.Branch, x + 6f, .93f); break;
                case 5: Add(Kind.Mud, x + 3f, .13f); Add(Kind.Boost, x + 7.2f, .55f); break;
                case 6: Add(Kind.Gem, x + 3.4f, 1.65f); break;
                case 7: Add(Kind.Spring, x + 8f, .20f); break;
                case 8: Add(Kind.Spinner, x + 6f, .57f); break;
                case 9: Add(Kind.Key, x + 3f, .65f); Add(Kind.Chest, x + 7f, .44f); break;
                case 10: Add(Kind.Rock, x + 6f, .39f); break;
                case 11: Add(Kind.Spike, x + 5f, .25f); Add(Kind.Gem, x + 5f, 2f); break;
            }
            float gap = pattern == 7 ? 2.3f : pattern == 0 || pattern == 6 ? 1.45f : 0;
            nextStart += length + gap;
            section++;
        }
    }

    private void AddPlatform(float start, float end, bool crumble = false)
    {
        var art = JungleArt.Place(track, crumble ? "bridge" : "soil", new Vector2(end - start, 3.4f), 0);
        art.name = crumble ? "Disappearing Bridge" : "Ground Platform";
        var platform = new Platform { Start = start, End = end, Art = art, Crumbles = crumble };
        platforms.Add(platform);
        PaintPlatform(platform);
    }

    private void PaintPlatform(Platform p)
    {
        float drop = Mathf.Clamp01((elapsed - p.CollapseAt) * 2.4f);
        float wobble = p.CollapseAt - elapsed < .55f && drop == 0 ? Mathf.Sin(elapsed * 44f) * .045f : 0;
        p.Art.transform.position = new Vector3((p.Start + p.End) * .5f - Distance,
            Floor - 1.7f - drop * 2.4f + wobble, 0);
        p.Art.color = new Color(1, 1, 1, 1 - drop);
    }

    private void Add(Kind kind, float x, float relativeY)
    {
        Vector2 size;
        switch (kind)
        {
            case Kind.Branch: size = new Vector2(1.85f, .58f); break;
            case Kind.Mud: size = new Vector2(1.65f, .25f); break;
            case Kind.Spike: size = new Vector2(1.07f, .5f); break;
            case Kind.Spring: size = new Vector2(.8f, .42f); break;
            case Kind.Coin: size = new Vector2(.42f, .46f); break;
            case Kind.Rock: case Kind.Log: case Kind.Spinner: case Kind.Chest: size = new Vector2(.84f, .84f); break;
            default: size = new Vector2(.58f, .58f); break;
        }
        GameObject obj = new GameObject(kind.ToString());
        obj.transform.SetParent(EncounterParent(kind), false);
        var item = obj.AddComponent<ObstacleMovement>();
        item.Configure(kind, x, Floor + relativeY, size, size * .88f);
        if (kind == Kind.Coin) item.Coin = obj.AddComponent<CoinCollect>();
        item.Move(Distance, elapsed, 0, false, Vector2.zero);
        items.Add(item);
    }

    private Transform EncounterParent(Kind kind)
    {
        switch (kind)
        {
            case Kind.Coin: return coins;
            case Kind.Magnet:
            case Kind.Shield:
            case Kind.Boost: return powerUps;
            case Kind.Mud:
            case Kind.Gem:
            case Kind.Spring:
            case Kind.Key:
            case Kind.Chest: return interactables;
            default: return hazards;
        }
    }

    private bool Interact(ObstacleMovement item)
    {
        Kind kind = item.Type;
        switch (kind)
        {
            case Kind.Coin:
                item.Coin.Collect(Score);
                Play("coin", 900, .09f);
                return true;
            case Kind.Gem: Score.AddBonus(50); Say("Gem  +50"); return true;
            case Kind.Key: Score.AddKey(); Say("Treasure key collected"); return true;
            case Kind.Chest:
                if (!Score.OpenChest()) return false;
                Say("Treasure opened  +150"); return true;
            case Kind.Magnet: Effects.MagnetPickup(); Say("Coin magnet"); return true;
            case Kind.Shield: Effects.ShieldPickup(); Say("Shield equipped"); return true;
            case Kind.Boost: Effects.BoostPickup(); Say("Speed boost"); return true;
            case Kind.Spring: runner.Bounce(); Play("spring", 640, .18f); return true;
            case Kind.Mud: Effects.EnterMud(); Say("Mud slowed you down"); return true;
            default:
                if (Effects.BlockHit()) { Say("Shield blocked a hit"); return true; }
                End(kind == Kind.Branch ? "You hit a low branch" : "You hit a " + kind.ToString().ToLowerInvariant());
                return false;
        }
    }

    private void Say(string text)
    {
        message = text;
        messageTime = 2.15f;
        Play("pickup", 720, .15f);
    }

    private void End(string reason)
    {
        State = RunState.Ended;
        EndReason = reason;
        if (!Practice) Score.SaveBest(Distance);
        Play("end", 165, .27f);
    }

    private void Play(string name, float pitch, float duration)
    {
        if (Muted) return;
        if (!clips.TryGetValue(name, out AudioClip clip))
        {
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(duration * rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float fade = Mathf.Min(1, t * 250) * Mathf.Pow(1 - t / duration, 2);
                float phase = 2 * Mathf.PI * pitch * t * (1 + .35f * t / duration);
                samples[i] = fade * (.38f * Mathf.Sin(phase) + .11f * Mathf.Sin(2 * phase));
            }
            clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            clips.Add(name, clip);
        }
        sound.PlayOneShot(clip, .38f);
    }

    private void OnDestroy()
    {
        foreach (AudioClip clip in clips.Values) Destroy(clip);
    }
}
