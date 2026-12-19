using System;
using System.Collections.Generic;
using System.Text;

namespace UiLib
{    
    public interface IUiDialog
    {
        void Open();

        void Close();

        bool IsOpen { get; }

        void Render();
    }

    /// <summary>
    /// UiDialogBase wraps basic ImGui modal popup functionality and allows
    /// for nesting of modal popups.  This is useful because modal popups require
    /// proper use of the ID stack; nesting these classes handles that subtlety.
    /// Subclasses implement RenderImpl() to draw their contents, and can call
    /// AddSubWindow() to pop up a child dialog.
    /// </summary>
    public abstract class UiDialogBase : IUiDialog
    {
        public UiDialogBase(string title)
        {
            _title = title;
        }

        public void Open()
        {
            _isOpen = true;
        }

        public void Close()
        {
            _isOpen = false;
        }

        public bool IsOpen => _isOpen;

        public void Render()
        {
            if (!_isOpen)
            {
                return;
            }

            Ui.OpenPopup(_title);

            bool widget = true;

            if (Ui.BeginPopupModal(_title, ref widget))
            {
                RenderImpl();
                RenderSubWindows();
                Ui.EndPopup();
            }
            else
            {
                _isOpen = false;
            }
        }

        protected abstract void RenderImpl();

        protected void AddSubWindow(IUiDialog window)
        {
            _newSubWindows.Add(window);
        }

        private void RenderSubWindows()
        {
            foreach (var window in _newSubWindows)
            {
                _activeSubWindows.Add(window);
            }

            _newSubWindows.Clear();

            // Render whatever subwindow is currently open and drop references
            // to windows that have been closed this frame.
            if (_activeSubWindows.Any())
            {
                List<IUiDialog> toClose = new List<IUiDialog>();

                foreach (IUiDialog window in _activeSubWindows)
                {
                    window.Render();

                    if (!window.IsOpen)
                    {
                        toClose.Add(window);
                    }
                }

                if (toClose.Any())
                {
                    _activeSubWindows.RemoveAll(window => toClose.Contains(window));
                }
            }
        }

        private List<IUiDialog> _newSubWindows = new List<IUiDialog>();
        private List<IUiDialog> _activeSubWindows = new List<IUiDialog>();

        protected bool _isOpen;
        protected string _title;
    }

}
