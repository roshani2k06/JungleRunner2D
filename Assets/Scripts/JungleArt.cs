using System.Collections.Generic;
using UnityEngine;

public static class JungleArt
{
    private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public static Sprite Sprite(string name)
    {
        if (sprites.TryGetValue(name, out Sprite sprite) && sprite != null) return sprite;
        string path = "Jungle/" + name;
        sprite = Resources.Load<Sprite>(path);
        if (sprite != null)
        {
            sprites[name] = sprite;
            return sprite;
        }

        Texture2D texture = Resources.Load<Texture2D>(path);
        if (texture == null) return null;
        bool runner = name.StartsWith("run") || name == "slide" || name == "jump" || name == "fall";
        sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(.5f, runner ? .10f : .5f), runner ? 94f : 100f);
        sprites[name] = sprite;
        return sprite;
    }

    public static SpriteRenderer Place(Transform parent, string name, Vector2 size, int order)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite(name);
        renderer.sortingOrder = order;
        Vector2 original = renderer.sprite.bounds.size;
        obj.transform.localScale = new Vector3(size.x / original.x, size.y / original.y, 1);
        return renderer;
    }
}
