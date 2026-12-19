using Hexa.NET.SDL3;
using System.Numerics;

namespace UiLib
{
    public enum FileDialogType
    {
        Open,
        Save,
        DirectoryPick
    }

    public struct FileTypeEntry
    {
        public string Description;
        public string Wildcard;

        public static bool operator ==(FileTypeEntry a, FileTypeEntry b)
        {
            return a.Description == b.Description && a.Wildcard == b.Wildcard;
        }

        public static bool operator !=(FileTypeEntry a, FileTypeEntry b)
        { 
            return !(a == b); 
        }
    }

    public delegate void WindowClosedDelegate(string selectedFile);

    public class FileDialog : UiDialogBase
    {
        public FileDialog(FileDialogType type, string title, string startPath, IEnumerable<FileTypeEntry> fileTypes, WindowClosedDelegate onClosed = null) :
            base(title)
        {
            _type = type;
            _currentPath = startPath;
            _finalPath = "";
            _selectedFilename = "";
            _fileTypes = fileTypes;
            _onClosed = onClosed;

            if (_fileTypes != null)
            {
                _selectedFileType = _fileTypes.First();
            }

            Populate();
        }

        public string SelectedPath => _finalPath;

        protected override void RenderImpl()
        {
            Ui.SeparatorText($"Contents of {_currentPath}");

            if (Ui.BeginChild("filepicker", new Vector2(480, 600)))
            {
                if (Ui.Selectable("..", _selectedFilename == ".."))
                {
                    _selectedFilename = "..";

                    if (Ui.IsMouseDoubleClicked())
                    {
                        _currentPath = Directory.GetParent(_currentPath).FullName;
                        _selectedFilename = "";
                    }
                    Populate();
                }

                foreach (string name in _directories)
                {
                    string dirName = Path.GetFileName(name);
                    if (Ui.Selectable(dirName, dirName == _selectedFilename))
                    {
                        _selectedFilename = dirName;

                        if (Ui.IsMouseDoubleClicked())
                        {
                            Choose();
                        }
                    }
                }

                if (_type != FileDialogType.DirectoryPick)
                {
                    foreach (string name in _files)
                    {
                        string fileName = Path.GetFileName(name);
                        if (Ui.Selectable(fileName, fileName == _selectedFilename))
                        {
                            _selectedFilename = fileName;

                            if (Ui.IsMouseDoubleClicked())
                            {
                                Choose();
                            }
                        }
                    }
                }

                Ui.EndChild();
            }

            Ui.SeparatorText($"Path");

            if (Ui.InputText("Path", ref _selectedFilename, 2048))
            {
                string fullPath = Path.Combine(_currentPath, _selectedFilename);
                if (Directory.Exists(fullPath))
                {
                    _currentPath = fullPath;
                    Populate();
                }
            }

            Ui.SameLine();
            if (_type != FileDialogType.DirectoryPick)
            {
                if (Ui.BeginCombo("Types", _selectedFileType.Wildcard))
                {
                    foreach (FileTypeEntry entry in _fileTypes)
                    {
                        if (Ui.Selectable($"{entry.Description} ({entry.Wildcard})", entry == _selectedFileType))
                        {
                            _selectedFileType = entry;
                            Populate();
                        }
                    }

                    Ui.EndCombo();
                }

                Ui.BeginDisabled(string.IsNullOrWhiteSpace(_selectedFilename));
                if (Ui.Button(_type == FileDialogType.Open ? "Open" : "Save"))
                {
                    Choose();
                }
                Ui.EndDisabled();
            }
            else
            {
                if (Ui.Button("Select"))
                {
                    ChooseDirectory();
                }
            }

            Ui.SameLine();

            if (Ui.Button("Cancel"))
            {
                _finalPath = "";
                Close();
            }
        }

        private void Choose()
        {
            // See if this is a directory, if so, open it
            string fullPath = Path.Combine(_currentPath, _selectedFilename);
            if (Directory.Exists(fullPath))
            {
                _currentPath = fullPath;
                _selectedFilename = "";
                Populate();
            }
            else
            {
                // Otherwise assume it's a file and finish up.
                _finalPath = fullPath;
                Close();
            }
        }

        private void ChooseDirectory()
        {
            // See if this is a directory, if so, choose it and we're done
            string fullPath = Path.Combine(_currentPath, _selectedFilename);
            if (Directory.Exists(fullPath))
            {
                _finalPath = fullPath;
                Close();
            }
        }

        private void Close()
        {
            Ui.CloseCurrentPopup();
            _isOpen = false;

            if (_onClosed != null)
            {
                _onClosed(SelectedPath);
            }
        }

        private void Populate()
        {
            try
            {
                _directories = Directory.GetDirectories(_currentPath);

                if (_type != FileDialogType.DirectoryPick)
                {
                    _files = Directory.GetFiles(_currentPath, _selectedFileType.Wildcard);
                }
            }
            catch (Exception e)
            {
                _directories = new string[] { "Unable to read directory." };
                _files = new string[] { };
            }
        }

        private WindowClosedDelegate _onClosed;

        private IEnumerable<FileTypeEntry> _fileTypes;
        private FileTypeEntry _selectedFileType;

        private string[] _directories;
        private string[] _files;

        

        private string _currentPath;
        private string _finalPath;
        private string _selectedFilename;

        private FileDialogType _type;
        
    }
}
