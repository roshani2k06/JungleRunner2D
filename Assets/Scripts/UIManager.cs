using UnityEngine;

public sealed class UIManager : MonoBehaviour
{
    private GameManager game;
    private GUIStyle heading, caption, stat, button, secondary, small;
    private Texture2D white;
    private readonly Color ink = new Color(.035f, .13f, .12f, .95f);
    private readonly Color lime = new Color(.8f, .96f, .49f);
    private readonly Color paper = new Color(.94f, .97f, .85f);
    public void Bind(GameManager manager) => game = manager;

    private void OnGUI()
    {
        if (game == null) return;
        if (heading == null) SetupStyles();

        Rect safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / 960, safe.height / 540);
        if (scale <= 0) return;
        float width = safe.width / scale;
        float height = safe.height / scale;
        Matrix4x4 original = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0),
            Quaternion.identity, Vector3.one * scale);
        try
        {
            if (game.State == GameManager.RunState.Running)
                DrawRun(width, height);
            else
                DrawPanel(width, height);
        }
        finally { GUI.matrix = original; }
    }

    private void DrawRun(float width, float height)
    {
        Fill(new Rect(20, 18, 375, 62), ink);
        Label(35, 20, 345, 24, game.Practice ? "PRACTICE ROUTE" : "JUNGLE RUN 2D   /   " + game.Phase.ToUpperInvariant(), small);
        Label(35, 43, 345, 29, $"{Mathf.FloorToInt(game.Distance)} m     {game.Score.Coins} coins     {game.Score.Total(game.Distance)} pts", stat);
        if (GUI.Button(new Rect(width - 112, 18, 92, 48), "PAUSE", secondary)) game.TogglePause();

        var fx = game.Effects;
        string effects = "";
        if (fx.Magnet > 0) effects += $"Magnet {Mathf.CeilToInt(fx.Magnet)}s   ";
        if (fx.Shield > 0) effects += $"Shield {Mathf.CeilToInt(fx.Shield)}s   ";
        if (fx.Boost > 0) effects += $"Boost {Mathf.CeilToInt(fx.Boost)}s   ";
        if (fx.Mud > 0) effects += "Slowed   ";
        if (game.Score.HasKey) effects += "Key";
        if (effects.Length > 0)
        {
            Fill(new Rect(20, 87, 375, 30), ink);
            Label(35, 87, 345, 30, effects, small);
        }

        string tip = game.Message;
        if (tip.Length == 0 && game.Practice) tip = game.PracticeHint;
        if (tip.Length == 0 && game.Distance < 11) tip = "Jump twice to clear wider gaps";
        if (tip.Length > 0)
        {
            Fill(new Rect(width / 2 - 230, height - 121, 460, 34), ink);
            Label(width / 2 - 230, height - 121, 460, 34, tip, caption);
        }
        if (GUI.Button(new Rect(20, height - 78, 133, 58), "SLIDE", secondary)) game.Slide();
        if (GUI.Button(new Rect(width - 154, height - 78, 134, 58), "JUMP", button)) game.Jump();
    }

    private void DrawPanel(float width, float height)
    {
        Fill(new Rect(0, 0, width, height), new Color(.02f, .10f, .09f, .49f));
        float x = (width - 488) / 2;
        float y = (height - 366) / 2;
        Fill(new Rect(x, y, 488, 366), ink);
        Fill(new Rect(x, y, 488, 4), lime);

        switch (game.State)
        {
            case GameManager.RunState.Menu:
                Label(x, y + 32, 488, 54, "Jungle Run 2D", heading);
                Label(x, y + 92, 488, 25, "Outrun the jungle. Collect coins. Beat your best.", caption);
                Label(x, y + 124, 488, 23, $"BEST SCORE   {game.Score.Best}", caption);
                if (GUI.Button(new Rect(x + 84, y + 166, 320, 53), "START RUN", button)) game.StartRun(false);
                if (GUI.Button(new Rect(x + 84, y + 230, 320, 47), "PRACTICE ROUTE", secondary)) game.StartRun(true);
                Label(x, y + 288, 488, 27, "SPACE  Jump twice     DOWN  Slide     ESC  Pause", caption);
                break;
            case GameManager.RunState.Paused:
                Label(x, y + 37, 488, 54, "Paused", heading);
                Label(x, y + 103, 488, 26, $"{Mathf.FloorToInt(game.Distance)} m   /   {game.Score.Coins} coins", caption);
                if (GUI.Button(new Rect(x + 84, y + 166, 320, 53), "RESUME", button)) game.TogglePause();
                if (GUI.Button(new Rect(x + 84, y + 230, 320, 47), "MAIN MENU", secondary)) game.ReturnToMenu();
                break;
            case GameManager.RunState.Ended:
                Label(x, y + 29, 488, 54, "Run complete", heading);
                Label(x, y + 88, 488, 28, game.EndReason, caption);
                Label(x, y + 126, 488, 28, $"{Mathf.FloorToInt(game.Distance)} m   /   {game.Score.Coins} coins   /   {game.Score.Total(game.Distance)} pts", caption);
                if (GUI.Button(new Rect(x + 84, y + 166, 320, 53), "RUN AGAIN", button)) game.StartRun(game.Practice);
                if (GUI.Button(new Rect(x + 84, y + 230, 320, 47), "MAIN MENU", secondary)) game.ReturnToMenu();
                Label(x, y + 287, 488, 26, game.Practice ? "PRACTICE RESULT" : $"BEST SCORE   {game.Score.Best}", caption);
                break;
        }

        if (GUI.Button(new Rect(x + 179, y + 320, 130, 32), game.Muted ? "SOUND OFF" : "SOUND ON", secondary))
            game.ToggleSound();
    }

    private void SetupStyles()
    {
        white = Texture2D.whiteTexture;
        heading = Style(44, lime, true, TextAnchor.MiddleCenter);
        caption = Style(16, paper, false, TextAnchor.MiddleCenter);
        stat = Style(20, paper, true, TextAnchor.MiddleLeft);
        small = Style(14, lime, true, TextAnchor.MiddleLeft);
        button = ButtonStyle(lime, ink);
        secondary = ButtonStyle(new Color(.11f, .28f, .23f), paper);
    }

    private GUIStyle ButtonStyle(Color background, Color color)
    {
        GUIStyle style = Style(17, color, true, TextAnchor.MiddleCenter);
        style.normal.background = MakeFill(background);
        style.hover.background = MakeFill(Color.Lerp(background, Color.white, .14f));
        style.active.background = MakeFill(Color.Lerp(background, Color.black, .15f));
        style.hover.textColor = style.active.textColor = color;
        return style;
    }

    private readonly System.Collections.Generic.List<Texture2D> buttonTextures =
        new System.Collections.Generic.List<Texture2D>();

    private Texture2D MakeFill(Color color)
    {
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, color);
        texture.Apply();
        buttonTextures.Add(texture);
        return texture;
    }

    private void OnDestroy()
    {
        foreach (Texture2D texture in buttonTextures) Destroy(texture);
    }

    private static GUIStyle Style(int size, Color color, bool bold, TextAnchor align)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = align
        };
        style.normal.textColor = color;
        return style;
    }

    private void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, white);
        GUI.color = previous;
    }

    private static void Label(float x, float y, float w, float h, string text, GUIStyle style) =>
        GUI.Label(new Rect(x, y, w, h), text, style);
}
