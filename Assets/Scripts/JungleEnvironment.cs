using UnityEngine;

public sealed class JungleEnvironment : MonoBehaviour
{
    [SerializeField] private float sunsetDistance = 65;
    [SerializeField] private float nightDistance = 130;
    [SerializeField] private float cycleDistance = 230;
    private readonly SpriteRenderer[,] tiles = new SpriteRenderer[3, 3];
    private readonly float[] pace = { .07f, .18f, .31f };
    private Camera view;
    private SpriteRenderer sun, moon;
    public string Phase { get; private set; }
    public void Initialize(Camera cameraView)
    {
        view = cameraView;
        sun = JungleArt.Place(transform, "sun", new Vector2(1.7f, 1.7f), -19);
        moon = JungleArt.Place(transform, "moon", new Vector2(1.45f, 1.45f), -18);
        for (int layer = 0; layer < 3; layer++)
            for (int copy = 0; copy < 3; copy++)
                tiles[layer, copy] = JungleArt.Place(transform, "canopy" + layer, new Vector2(20, 8.4f), -15 + layer);
    }

    public void Paint(float distance)
    {
        float d = Mathf.Repeat(distance, Mathf.Max(nightDistance + 50f, cycleDistance));
        float sunset = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(sunsetDistance - 25, sunsetDistance, d));
        float night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(sunsetDistance, nightDistance, d));
        float dawn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Max(nightDistance + 50f, cycleDistance) - 32, Mathf.Max(nightDistance + 50f, cycleDistance), d));
        Phase = dawn > .5f ? "Dawn" : night > .65f ? "Night" : sunset > .5f ? "Sunset" : "Day";
        Color sky = Color.Lerp(new Color(.54f, .77f, .66f), new Color(.98f, .58f, .37f), sunset);
        sky = Color.Lerp(sky, new Color(.08f, .13f, .26f), night);
        view.backgroundColor = Color.Lerp(sky, new Color(.54f, .77f, .66f), dawn);
        sun.transform.position = new Vector3(4.5f, 3.2f - sunset * 2.2f, 0);
        sun.color = new Color(1, 1, 1, Mathf.Lerp(1 - night, 1, dawn));
        moon.transform.position = new Vector3(-4.5f, 2.3f + night, 0);
        moon.color = new Color(1, 1, 1, night * (1 - dawn));
        Color tint = Color.Lerp(Color.white, new Color(.88f, .65f, .54f), sunset);
        tint = Color.Lerp(tint, new Color(.36f, .53f, .76f), night);
        tint = Color.Lerp(tint, Color.white, dawn);
        for (int layer = 0; layer < 3; layer++)
            for (int copy = 0; copy < 3; copy++)
            {
                var tile = tiles[layer, copy];
                tile.transform.localPosition = new Vector3((copy - .5f) * 20 - Mathf.Repeat(distance * pace[layer], 20), -.42f, 0);
                tile.color = tint;
            }
    }
}
