using System.Collections.Generic;
using UnityEngine;

namespace LokumJam.Game
{
    /// <summary>
    /// Pudra şekeri patlaması: kısa ömürlü, yerçekimli küçük parçacıklar. ParticleSystem yerine elle yazıldı:
    /// birkaç düzine parçacık için yeterli, ayarı kodda okunur ve testlerde öngörülebilir.
    /// </summary>
    public sealed class SugarBurst : MonoBehaviour
    {
        struct Particle
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector3 Velocity;
            public float Spin;
            public float Size;
            public float Life;
            public float Age;
        }

        readonly List<Particle> _particles = new List<Particle>();
        float _gravity;

        /// <summary>
        /// <paramref name="direction"/> yönünde, <paramref name="spread"/> açısıyla (derece) saçılan parçacıklar.
        /// </summary>
        public static SugarBurst Spawn(Transform parent, Vector3 localPosition, Vector3 direction, Color tint, int count,
            float speed = 3.2f, float spread = 70f, float gravity = 6f, float lifetime = 0.55f, int sortingOrder = 40)
        {
            var go = new GameObject("Sugar Burst");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var burst = go.AddComponent<SugarBurst>();
            burst._gravity = gravity;

            var circle = LokumArt.Circle();
            var sparkle = LokumArt.Sparkle();
            float baseAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                bool isSparkle = i % 4 == 0;
                var renderer = new GameObject("p").AddComponent<SpriteRenderer>();
                renderer.transform.SetParent(go.transform, false);
                renderer.transform.localPosition = (Vector3)Random.insideUnitCircle * 0.25f;
                renderer.sprite = isSparkle ? sparkle : circle;
                renderer.sortingOrder = sortingOrder;
                // Çoğu beyaz şeker tozu, bir kısmı lokumun renginde kırıntı.
                renderer.color = i % 3 == 0 ? Color.Lerp(tint, Color.white, 0.35f) : new Color(1f, 0.98f, 0.95f, 1f);

                float angle = (baseAngle + Random.Range(-spread, spread)) * Mathf.Deg2Rad;
                burst._particles.Add(new Particle
                {
                    Transform = renderer.transform,
                    Renderer = renderer,
                    Velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * Random.Range(0.45f, 1.1f),
                    Spin = Random.Range(-360f, 360f),
                    Size = isSparkle ? Random.Range(0.22f, 0.34f) : Random.Range(0.06f, 0.14f),
                    Life = lifetime * Random.Range(0.7f, 1.2f),
                });
            }
            burst.Step(0f);
            return burst;
        }

        void Update() => Step(Time.deltaTime);

        void Step(float dt)
        {
            bool alive = false;
            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];
                p.Age += dt;
                p.Velocity += Vector3.down * _gravity * dt;
                p.Velocity *= 1f - 2.2f * dt; // hava direnci
                p.Transform.localPosition += p.Velocity * dt;
                p.Transform.localRotation = Quaternion.Euler(0f, 0f, p.Spin * p.Age);

                float k = Mathf.Clamp01(p.Age / p.Life);
                p.Transform.localScale = Vector3.one * p.Size * (1f - k * k);
                var c = p.Renderer.color;
                c.a = 1f - k * k;
                p.Renderer.color = c;
                if (k < 1f) alive = true;
                _particles[i] = p;
            }
            if (!alive && dt > 0f) Destroy(gameObject);
        }
    }
}
