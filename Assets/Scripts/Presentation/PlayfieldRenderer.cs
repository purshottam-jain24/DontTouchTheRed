using DTTR.Game;
using DTTR.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DTTR.Presentation
{
    /// <summary>
    /// Draws the engine's circles and tap effects. Owns pools of views so nothing is
    /// created or destroyed during play. All coordinates are dp in the play area.
    /// </summary>
    public sealed class PlayfieldRenderer : MonoBehaviour
    {
        const int ViewPool = 24;     // more than the engine's 16 slots, so fading-out views never block a spawn
        const int EffectPool = 10;

        const float SpawnSeconds = 0.12f;
        const float DespawnSeconds = 0.10f;
        const float RippleSeconds = 0.32f;
        const float FloatSeconds = 0.65f;
        const float FloatRiseDp = 52f;
        const float TextHalfHeightDp = 18f;
        const float RingGapDp = 9f;      // ring sits this far outside the circle
        const float GlowExtraDp = 56f;   // glow reaches ~28 dp past the edge
        const float HaloExtraDp = 16f;   // red halo ring, 8 dp each side

        enum ViewState { Free, Spawning, Alive, Despawning }

        sealed class CircleView
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Glow, Halo, Track, Countdown, Body, Cross;
            public TextMeshProUGUI Mark;
            public ViewState State;
            public float Time;
            public float EndScale;
            public int Slot = -1;
        }

        sealed class Effect
        {
            public RectTransform Root;
            public Image Ripple;
            public TextMeshProUGUI Text;
            public CanvasGroup TextGroup;
            public bool Active;
            public float Time;
            public float Diameter;
            public Vector2 Origin;
            public float MaxTextY; // keeps the floating "+1" inside the play area
        }

        RectTransform _layer;
        RectTransform _circles;   // circle views
        RectTransform _fx;        // tap effects, always drawn above circles
        readonly CircleView[] _views = new CircleView[ViewPool];
        readonly CircleView[] _bySlot = new CircleView[GameEngine.PoolSize];
        readonly Effect[] _effects = new Effect[EffectPool];
        int _nextEffect;

        public RectTransform Layer => _layer;

        public void Build(RectTransform layer)
        {
            _layer = layer;
            _circles = Container("CircleViews");
            _fx = Container("Effects");
            for (int i = 0; i < ViewPool; i++) _views[i] = CreateView(i);
            for (int i = 0; i < EffectPool; i++) _effects[i] = CreateEffect(i);
        }

        RectTransform Container(string name)
        {
            var rt = UIFactory.Fill(UIFactory.Rect(name, _layer));
            rt.pivot = Vector2.zero;
            return rt;
        }

        CircleView CreateView(int index)
        {
            var root = UIFactory.Rect("Circle" + index, _circles);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(0.5f, 0.5f);
            var v = new CircleView
            {
                Root = root,
                Group = root.gameObject.AddComponent<CanvasGroup>(),
                Glow = Centered(UIFactory.Image("Glow", root, SpriteFactory.Glow, Color.white)),
                Halo = Centered(UIFactory.Image("Halo", root, SpriteFactory.Disc, Color.white)),
                Track = Centered(UIFactory.Image("Track", root, SpriteFactory.Ring, Theme.Border)),
                Countdown = Centered(UIFactory.Image("Countdown", root, SpriteFactory.Ring, Color.white)),
                Body = Centered(UIFactory.Image("Body", root, SpriteFactory.Disc, Color.white)),
                Cross = Centered(UIFactory.Image("Cross", root, SpriteFactory.Cross, Theme.OnColor)),
            };
            v.Group.interactable = false;
            v.Group.blocksRaycasts = false;
            v.Countdown.type = Image.Type.Filled;
            v.Countdown.fillMethod = Image.FillMethod.Radial360;
            v.Countdown.fillOrigin = (int)Image.Origin360.Top;
            v.Countdown.fillClockwise = false;
            v.Mark = UIFactory.Text("Mark", root, "+1", Fonts.Heading, 28f, Theme.OnColor);
            Centered(v.Mark.rectTransform);
            root.gameObject.SetActive(false);
            return v;
        }

        Effect CreateEffect(int index)
        {
            var root = UIFactory.Rect("Effect" + index, _fx);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = Vector2.zero;
            var e = new Effect
            {
                Root = root,
                Ripple = Centered(UIFactory.Image("Ripple", root, SpriteFactory.Ring, Color.white)),
                Text = UIFactory.Text("Float", root, "+1", Fonts.Heading, 30f, Color.white),
            };
            e.TextGroup = e.Text.gameObject.AddComponent<CanvasGroup>();
            e.TextGroup.blocksRaycasts = false;
            e.Text.rectTransform.sizeDelta = new Vector2(80f, 40f);
            root.gameObject.SetActive(false);
            return e;
        }

        static T Centered<T>(T graphic) where T : Graphic
        {
            Centered(graphic.rectTransform);
            return graphic;
        }

        static void Centered(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        // ── Called by the controller ───────────────────────────

        public void Show(Circle c)
        {
            CircleView v = TakeFreeView();
            if (v == null) return;
            _bySlot[c.Slot] = v;
            v.Slot = c.Slot;

            float d = c.Radius * 2f;
            Color color = Theme.ForKind(c.Kind);
            bool safe = c.IsSafe;

            v.Root.anchoredPosition = new Vector2(c.X, c.Y);
            v.Root.sizeDelta = new Vector2(d, d);

            v.Glow.rectTransform.sizeDelta = Vector2.one * (d + GlowExtraDp);
            v.Glow.color = Theme.WithAlpha(color, 0.30f);

            v.Halo.gameObject.SetActive(!safe);
            v.Halo.rectTransform.sizeDelta = Vector2.one * (d + HaloExtraDp);
            v.Halo.color = Theme.WithAlpha(color, 0.16f);

            float ring = d + RingGapDp * 2f;
            v.Track.gameObject.SetActive(safe);
            v.Track.rectTransform.sizeDelta = Vector2.one * ring;
            v.Countdown.gameObject.SetActive(safe);
            v.Countdown.rectTransform.sizeDelta = Vector2.one * ring;
            v.Countdown.color = color;
            v.Countdown.fillAmount = 1f;

            v.Body.rectTransform.sizeDelta = Vector2.one * d;
            v.Body.color = color;

            v.Cross.gameObject.SetActive(!safe);
            v.Cross.rectTransform.sizeDelta = Vector2.one * (d * 0.34f);

            v.Mark.gameObject.SetActive(safe);
            if (safe)
            {
                v.Mark.text = c.Kind == CircleKind.Blue ? "+3" : "+1";
                v.Mark.fontSize = Mathf.Round(d * 0.30f);
                v.Mark.rectTransform.sizeDelta = new Vector2(d, d);
            }

            v.State = ViewState.Spawning;
            v.Time = 0f;
            v.Root.localScale = Vector3.one * 0.6f;
            v.Group.alpha = 0f;
            v.Root.SetAsLastSibling();
            v.Root.gameObject.SetActive(true);
        }

        /// <summary>Starts the fade-out. Tapped circles swell slightly; expired ones shrink.</summary>
        public void Hide(int slot, bool tapped)
        {
            CircleView v = _bySlot[slot];
            if (v == null) return;
            _bySlot[slot] = null;
            v.Slot = -1;
            v.State = ViewState.Despawning;
            v.Time = 0f;
            v.EndScale = tapped ? 1.15f : 0.75f;
        }

        public void TapEffect(Circle c, int points)
        {
            Effect e = _effects[_nextEffect];
            _nextEffect = (_nextEffect + 1) % EffectPool;

            Color color = Theme.ForKind(c.Kind);
            e.Active = true;
            e.Time = 0f;
            e.Diameter = c.Radius * 2f;
            e.Origin = new Vector2(c.X, c.Y);
            e.MaxTextY = _layer.rect.height - c.Y - TextHalfHeightDp;
            e.Root.anchoredPosition = e.Origin;
            e.Ripple.color = color;
            e.Text.color = color;
            e.Text.text = points == 3 ? "+3" : points == 1 ? "+1" : "";
            e.Root.SetAsLastSibling();
            e.Root.gameObject.SetActive(true);
            Tick(e, 0f);
        }

        /// <summary>The red the player touched: keep it on top and fully visible.</summary>
        public void HighlightHit(int slot)
        {
            CircleView v = _bySlot[slot];
            if (v == null) return;
            v.State = ViewState.Alive;
            v.Root.localScale = Vector3.one * 1.08f;
            v.Group.alpha = 1f;
            v.Root.SetAsLastSibling();
        }

        public void ClearAll()
        {
            for (int i = 0; i < ViewPool; i++)
            {
                _views[i].State = ViewState.Free;
                _views[i].Slot = -1;
                _views[i].Root.gameObject.SetActive(false);
            }
            for (int i = 0; i < _bySlot.Length; i++) _bySlot[i] = null;
            for (int i = 0; i < EffectPool; i++)
            {
                _effects[i].Active = false;
                _effects[i].Root.gameObject.SetActive(false);
            }
        }

        /// <summary>Advance animations. <paramref name="engine"/> drives the countdown rings while playing.</summary>
        public void Tick(GameEngine engine, float dt, bool animate)
        {
            for (int i = 0; i < GameEngine.PoolSize; i++)
            {
                CircleView v = _bySlot[i];
                if (v == null) continue;
                Circle c = engine.GetCircle(i);
                if (c.Active && c.IsSafe) v.Countdown.fillAmount = c.Remaining01;
            }

            if (!animate) return;

            for (int i = 0; i < ViewPool; i++)
            {
                CircleView v = _views[i];
                switch (v.State)
                {
                    case ViewState.Spawning:
                    {
                        v.Time += dt;
                        float t = Mathf.Clamp01(v.Time / SpawnSeconds);
                        float e = 1f - (1f - t) * (1f - t); // ease out
                        v.Root.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, e);
                        v.Group.alpha = t;
                        if (t >= 1f) v.State = ViewState.Alive;
                        break;
                    }
                    case ViewState.Despawning:
                    {
                        v.Time += dt;
                        float t = Mathf.Clamp01(v.Time / DespawnSeconds);
                        v.Root.localScale = Vector3.one * Mathf.Lerp(1f, v.EndScale, t);
                        v.Group.alpha = 1f - t;
                        if (t >= 1f)
                        {
                            v.State = ViewState.Free;
                            v.Root.gameObject.SetActive(false);
                        }
                        break;
                    }
                }
            }

            for (int i = 0; i < EffectPool; i++)
            {
                Effect e = _effects[i];
                if (e.Active) Tick(e, dt);
            }
        }

        void Tick(Effect e, float dt)
        {
            e.Time += dt;

            float r = Mathf.Clamp01(e.Time / RippleSeconds);
            float re = 1f - (1f - r) * (1f - r);
            e.Ripple.rectTransform.sizeDelta = Vector2.one * (e.Diameter * Mathf.Lerp(1.0f, 1.7f, re));
            e.Ripple.color = Theme.WithAlpha(e.Ripple.color, 0.85f * (1f - r));

            float f = Mathf.Clamp01(e.Time / FloatSeconds);
            float fe = 1f - (1f - f) * (1f - f);
            float y = Mathf.Min(e.Diameter * 0.5f + 8f + FloatRiseDp * fe, e.MaxTextY);
            e.Text.rectTransform.anchoredPosition = new Vector2(0f, y);
            e.TextGroup.alpha = f < 0.5f ? 1f : 1f - (f - 0.5f) * 2f;

            if (e.Time >= Mathf.Max(RippleSeconds, FloatSeconds))
            {
                e.Active = false;
                e.Root.gameObject.SetActive(false);
            }
        }

        CircleView TakeFreeView()
        {
            for (int i = 0; i < ViewPool; i++)
                if (_views[i].State == ViewState.Free) return _views[i];

            // All busy (shouldn't happen): recycle a fading-out one.
            for (int i = 0; i < ViewPool; i++)
                if (_views[i].State == ViewState.Despawning) { _views[i].State = ViewState.Free; return _views[i]; }
            return null;
        }
    }
}
