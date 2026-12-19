using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace UiLib
{    
    public interface IUiWindow
    {
        void Open();

        void Close();

        bool IsOpen { get; }

        void Render();
    }

    /// <summary>
    /// UiDialogBase wraps basic ImGui window functionality.
    /// Subclasses implement RenderImpl() to draw their contents, and can call
    /// AddSubWindow() to pop up a child dialog.
    /// </summary>
    public abstract class UiWindowBase : IUiWindow
    {
        public UiWindowBase(string title, bool titleBar, Vector2 position, Vector2 size)
        {
            _title = title;
            _position = position;
            _size = size;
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

            Ui.SetNextWindowSize(_size);

            if (Ui.BeginBorderless(_title, _position, true))
            {
                RenderImpl();
                RenderSubWindows();
            }
            else
            {
                _isOpen = false;
            }
            Ui.End();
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
        protected Vector2 _position;
        protected Vector2 _size;
    }

}
