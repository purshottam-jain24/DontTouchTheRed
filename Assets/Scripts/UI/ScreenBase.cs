using UnityEngine;

namespace DTTR.UI
{
    /// <summary>A full screen (Home, Game, Settings). Shown and hidden by the router.</summary>
    public abstract class ScreenBase
    {
        public RectTransform Root { get; }
        public CanvasGroup Group { get; }

        protected ScreenBase(string name, RectTransform parent)
        {
            Root = UIFactory.Fill(UIFactory.Rect(name, parent));
            Group = Root.gameObject.AddComponent<CanvasGroup>();
            Root.gameObject.SetActive(false);
        }

        /// <summary>Called each time the screen becomes visible.</summary>
        public virtual void OnShow() { }

        public virtual void OnHide() { }

        /// <summary>Android back. Return false to let the router handle it.</summary>
        public virtual bool OnBack() => false;

        public virtual void Tick(float dt) { }
    }
}
