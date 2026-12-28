using UnityEngine;

namespace UCCS2
{
    /// <summary>菜单页面基类。</summary>
    public abstract class PageBase
    {
        protected MenuRoot M;
        protected RectTransform Root;
        public CanvasGroup Group;
        public abstract string Id { get; }
        public RectTransform Rect { get { return Root; } }

        public void Init(RectTransform host, MenuRoot menu)
        {
            M = menu;
            Root = Ui.Fill(Ui.Node(host, "Page_" + Id));
            Group = Ui.Group(Root.gameObject);
            Build();
            Root.gameObject.SetActive(false);
        }

        protected abstract void Build();
        public virtual void OnShow() { }
        public virtual void OnHide() { }
        public virtual void Tick() { }
        public virtual void OnLanguageChanged() { }
    }
}