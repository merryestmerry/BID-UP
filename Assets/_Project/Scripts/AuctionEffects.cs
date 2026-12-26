using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Auction
{
    /// <summary>競売画面の演出。抽選用の乱数やゲームの時間倍率は変更しない。</summary>
    internal static class AuctionEffects
    {
        private const float DURATION_SECONDS = 2.8f;

        private static RectTransform CreateRect(Transform parent, string name, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <summary>中心から外周へ滑らかに消える光。親の中央を原点とする。</summary>
        internal static RawImage Glow(Transform parent, Color color, float x, float y, float width, float height)
        {
            var rect = CreateRect(parent, "GlowImage", width, height);
            rect.anchoredPosition = new Vector2(x, y);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.color = color;

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "AuctionGlow", wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int index = 0; index < pixels.Length; index++)
            {
                float dx = 2f * (index % size) / (size - 1) - 1f;
                float dy = 2f * (index / size) / (size - 1) - 1f;
                float falloff = Mathf.Max(0f, 1f - dx * dx - dy * dy);
                pixels[index] = new Color32(255, 255, 255, (byte)(255f * falloff * falloff * falloff));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            image.texture = texture;
            image.destroyCancellationToken.Register(() => Object.Destroy(texture));
            return image;
        }

        /// <summary>左右の祝砲と天井から降る金紙を一つの時間軸で動かす。</summary>
        internal static void Confetti(MonoBehaviour host, Transform parent, bool goldOnly = false)
        {
            var layer = CreateRect(parent, "ConfettiPanel", 1920f, 1080f);
            var group = layer.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            var random = new System.Random(732);
            Color32[] palette =
            {
                new Color32(255, 212, 80, 255), new Color32(255, 242, 167, 255),
                new Color32(235, 160, 39, 255), new Color32(255, 252, 227, 255),
                new Color32(233, 49, 76, 255), new Color32(88, 199, 189, 255)
            };
            var pieces = new Paper[154];
            for (int i = 0; i < pieces.Length; i++)
            {
                bool burst = i < 96;
                int side = i % 2 == 0 ? 1 : -1;
                var rect = CreateRect(layer, "PaperImage", random.Next(6, 13), random.Next(12, 26));
                var paper = rect.gameObject.AddComponent<RawImage>();
                paper.color = palette[random.Next(goldOnly ? 3 : palette.Length)];
                paper.raycastTarget = false;
                pieces[i] = new Paper
                {
                    Rect = rect,
                    Origin = burst ? new Vector2(side * 940, -540) : new Vector2(random.Next(-940, 941), 570),
                    Velocity = burst ? new Vector2(-side * random.Next(380, 1370), random.Next(1320, 2120))
                                     : new Vector2(random.Next(-120, 121), -random.Next(160, 330)),
                    Gravity = burst ? 1850f : 400f,
                    Delay = random.Next(0, burst ? 190 : 1150) * .001f,
                    Spin = side * random.Next(5, 14)
                };
                pieces[i].Draw(0);
            }

            host.StartCoroutine(AnimateConfetti(group, pieces));
        }

        // 元の線形タイマーと同じくポーズ時は止め、親の破棄で終了する。
        private static IEnumerator AnimateConfetti(CanvasGroup group, Paper[] pieces)
        {
            for (float seconds = 0; group && seconds < DURATION_SECONDS; seconds += Time.deltaTime)
            {
                group.alpha = Mathf.Clamp01((DURATION_SECONDS - seconds) / .45f);
                foreach (var piece in pieces) piece.Draw(seconds);
                yield return null;
            }
            if (group) Object.Destroy(group.gameObject);
        }

        private struct Paper
        {
            public RectTransform Rect;
            public Vector2 Origin, Velocity;
            public float Gravity, Delay, Spin;

            public void Draw(float seconds)
            {
                float age = seconds - Delay;
                if (age < 0f)
                {
                    Rect.localScale = Vector3.zero;
                    return;
                }
                float phase = Spin * age;
                float x = Velocity.x * (1f - Mathf.Exp(-age)) + 28f * Mathf.Sin(phase);
                float y = Velocity.y * age - .5f * Gravity * age * age;
                Rect.anchoredPosition = Origin + new Vector2(x, y);
                Rect.localRotation = Quaternion.Euler(0f, 0f, phase * 31f);
                Rect.localScale = new Vector3(Mathf.Abs(Mathf.Cos(phase)), 1f, 1f);
            }
        }
    }
}

