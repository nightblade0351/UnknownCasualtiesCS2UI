using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UCCS2
{
    internal sealed class LobbyArt : IDisposable
    {
        readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private Sprite _blockSprite;
        private Sprite _blockOnSprite;
        readonly Dictionary<string, Texture2D> covers = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, int> coverStates = new Dictionary<string, int>();
        readonly string[] CoverExts = { ".png", ".jpg", ".jpeg", ".bmp", ".webp", ".tga", ".gif", ".tif", ".tiff", ".psd" };

        internal Texture2D Get(string key)
        {
            Texture2D tex;
            if (textures.TryGetValue(key, out tex)) return tex;
            using (Stream s = typeof(LobbyArt).Assembly.GetManifestResourceStream("Lobby." + key))
            {
                if (s == null) throw new FileNotFoundException(key);
                var bytes = new BinaryReader(s).ReadBytes((int)s.Length);
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, bytes, true)) { UnityEngine.Object.Destroy(tex); throw new InvalidDataException(key); }
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            // 加载/等待画面与坐姿角色是像素画，保持点采样；磨砂背景是模糊图，保持双线性。
            bool point = key.StartsWith("seat") || key.StartsWith("game") || key.StartsWith("bgwg") || key == "campcard" || key == "loadbg";
            tex.filterMode = point ? FilterMode.Point : FilterMode.Bilinear;
            textures.Add(key, tex);
            return tex;
        }

        /// <summary>游戏原生 uiBlockSmall：黑底白边的像素方块，用作开关/像素按钮底图。</summary>
        internal Sprite BlockSprite()
        {
            if (_blockSprite != null) return _blockSprite;
            Texture2D tex = Get("gameblock");
            _blockSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            return _blockSprite;
        }

        /// <summary>反色的 uiBlockSmall：白底黑边，用作开关“是”的底图，和“否”（黑底白边）一眼可分。</summary>
        internal Sprite BlockOnSprite()
        {
            if (_blockOnSprite != null) return _blockOnSprite;
            Texture2D tex = Get("gameblockon");
            _blockOnSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6f, 6f, 6f, 6f));
            return _blockOnSprite;
        }

        internal Texture2D GameCheck() { return Get("gamecheck"); }

        internal RawImage Image(Transform parent, string key)
        {
            RawImage im = Ui.Node(parent, key).gameObject.AddComponent<RawImage>();
            im.raycastTarget = false; im.texture = Get(key); return im;
        }

        internal static void Cover(RawImage im)
        {
            if (im == null || im.texture == null) return;
            Rect r = im.rectTransform.rect;
            if (r.height <= 0 || r.width <= 0) return;
            float aspect = r.width * im.texture.height / (r.height * im.texture.width);
            float w = Mathf.Min(1, aspect), h = Mathf.Min(1, 1f / aspect);
            im.uvRect = new Rect((1 - w) / 2, (1 - h) / 2, w, h);
        }

        /// <summary>按音乐盒模组约定读取 data/&lt;封面目录&gt;/cover.*。
        /// state: 0 无封面，1 正常，2 封面异常（多张 cover 或解码失败）。</summary>
        internal Texture2D Cover(string folder, out int state)
        {
            state = 0;
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return null;
            Texture2D cached;
            if (covers.TryGetValue(folder, out cached)) { state = coverStates[folder]; return cached; }
            Texture2D tex = null;
            try
            {
                string[] files = Directory.GetFiles(folder);
                string pick = null; int count = 0;
                for (int i = 0; i < files.Length; i++)
                {
                    if (!string.Equals(Path.GetFileNameWithoutExtension(files[i]), "cover", StringComparison.OrdinalIgnoreCase)) continue;
                    if (Array.IndexOf(CoverExts, Path.GetExtension(files[i]).ToLowerInvariant()) < 0) continue;
                    count++; pick = files[i];
                }
                if (count == 1)
                {
                    byte[] bytes = File.ReadAllBytes(pick);
                    Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (t.LoadImage(bytes, false)) { t.wrapMode = TextureWrapMode.Clamp; tex = t; state = 1; }
                    else { UnityEngine.Object.Destroy(t); state = 2; }
                }
                else if (count > 1) state = 2;
            }
            catch (Exception e) { Log.Warn("读取音乐盒封面失败（" + folder + "）：" + e.Message); state = 2; }
            covers[folder] = tex;
            coverStates[folder] = state;
            return tex;
        }

        public void Dispose()
        {
            if (_blockSprite != null) { UnityEngine.Object.Destroy(_blockSprite); _blockSprite = null; }
            if (_blockOnSprite != null) { UnityEngine.Object.Destroy(_blockOnSprite); _blockOnSprite = null; }
            foreach (var tex in textures.Values) UnityEngine.Object.Destroy(tex);
            foreach (var tex in covers.Values) if (tex != null) UnityEngine.Object.Destroy(tex);
            textures.Clear(); covers.Clear(); coverStates.Clear();
        }
    }
}
