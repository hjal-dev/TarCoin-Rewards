using System.IO;
using System.Reflection;
using UnityEngine;

namespace TarCoinRewards
{
    public static class CoinIcon
    {
        private const string RESOURCE = "TarCoinRewards.TarCoin.png";

        private static Sprite _sprite;
        private static bool _tried;

        public static Sprite Get()
        {
            if (!_tried)
            {
                _tried = true;
                _sprite = Load();
            }
            return _sprite;
        }

        private static Sprite Load()
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(RESOURCE))
            using (MemoryStream memory = new MemoryStream())
            {
                if (stream == null)
                {
                    return null;
                }

                stream.CopyTo(memory);
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(memory.ToArray()))
                {
                    return null;
                }

                texture.wrapMode = TextureWrapMode.Clamp;
                texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
                return sprite;
            }
        }
    }
}
