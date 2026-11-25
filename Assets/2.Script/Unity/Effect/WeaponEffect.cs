using SpaceCleaner.Core.Events;
using UnityEngine;

public abstract class WeaponEffect : MonoBehaviour
{
    private static Sprite whiteSprite;

    public abstract void Play(WeaponEffectInfo info);

    protected Sprite WhiteSprite
    {
        get
        {
            if (whiteSprite == null)
            {
                var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();

                whiteSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    1f);
                whiteSprite.hideFlags = HideFlags.HideAndDontSave;
            }

            return whiteSprite;
        }
    }
}
