using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;

namespace VideoImporter
{
    public enum ImportStatus
    {
        New,
        AlreadyImported,
        Imported,
        SkippedError
    }

    public sealed class VideoFileItem : INotifyPropertyChanged
    {
        private BitmapSource _thumbnail;
        private ImportStatus _status;
        private bool _isSelected;
        private string _statusNote;
        private string _fileHash;

        public string SourcePath { get; set; }
        public string FileName { get; set; }
        public string TargetFileName { get; set; }
        public string DeviceName { get; set; }
        public string ExistingTargetPath { get; set; }
        public long FileSize { get; set; }
        public DateTime FileDate { get; set; }
        public long LastWriteTicksUtc { get; set; }
        public string RelativeTargetDir { get; set; }
        public string TargetPath { get; set; }

        public string FileHash
        {
            get { return _fileHash; }
            set
            {
                if (_fileHash != value)
                {
                    _fileHash = value;
                    OnPropertyChanged("FileHash");
                    OnPropertyChanged("HasHash");
                    OnPropertyChanged("HashBadgeText");
                    OnPropertyChanged("HashToolTip");
                }
            }
        }

        public bool HasHash
        {
            get { return !string.IsNullOrEmpty(_fileHash); }
        }

        public string HashBadgeText
        {
            get
            {
                return string.IsNullOrEmpty(_fileHash) ? L.T("HashMissing") : "MD5 ✓";
            }
        }

        public string HashToolTip
        {
            get
            {
                return string.IsNullOrEmpty(_fileHash)
                    ? L.T("HashMissingTip")
                    : "MD5: " + _fileHash;
            }
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged("IsSelected");
                }
            }
        }

        public ImportStatus Status
        {
            get { return _status; }
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged("Status");
                    OnPropertyChanged("StatusLabel");
                    OnPropertyChanged("IsNew");
                    OnPropertyChanged("CanSelect");
                }
            }
        }

        public string StatusNote
        {
            get { return _statusNote; }
            set
            {
                if (_statusNote != value)
                {
                    _statusNote = value;
                    OnPropertyChanged("StatusNote");
                }
            }
        }

        public BitmapSource Thumbnail
        {
            get { return _thumbnail; }
            set
            {
                if (_thumbnail != value)
                {
                    _thumbnail = value;
                    OnPropertyChanged("Thumbnail");
                }
            }
        }

        public bool IsNew
        {
            get { return _status == ImportStatus.New; }
        }

        public bool CanSelect
        {
            get { return _status == ImportStatus.New || _status == ImportStatus.AlreadyImported; }
        }

        public string StatusLabel
        {
            get
            {
                switch (_status)
                {
                    case ImportStatus.New: return L.T("StatusNew");
                    case ImportStatus.AlreadyImported: return L.T("StatusAlreadyImported");
                    case ImportStatus.Imported: return L.T("StatusImported");
                    case ImportStatus.SkippedError: return L.T("StatusErr");
                    default: return "";
                }
            }
        }

        public string DateDisplay
        {
            get { return FileDate.ToString("yyyy-MM-dd HH:mm"); }
        }

        public string SizeDisplay
        {
            get { return FormatBytes(FileSize); }
        }

        public static string FormatBytes(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unit = 0;
            while (size >= 1024.0 && unit < units.Length - 1)
            {
                size /= 1024.0;
                unit++;
            }
            return unit == 0
                ? string.Format("{0} {1}", bytes, units[unit])
                : string.Format("{0:0.##} {1}", size, units[unit]);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string propertyName)
        {
            PropertyChangedEventHandler handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }

    public sealed class FolderTreeNode
    {
        public string Name { get; set; }
        public string FullRelativePath { get; set; }
        public int NewCount { get; set; }
        public int ExistingCount { get; set; }
        public long NewBytes { get; set; }
        public List<FolderTreeNode> Children { get; private set; }

        public FolderTreeNode()
        {
            Children = new List<FolderTreeNode>();
        }

        public string DisplayText
        {
            get
            {
                if (ExistingCount > 0 && NewCount > 0)
                {
                    return L.F("TreeCopyAndSkip",
                        Name, NewCount, VideoFileItem.FormatBytes(NewBytes), ExistingCount);
                }
                if (NewCount > 0)
                {
                    return L.F("TreeCopyOnly",
                        Name, NewCount, VideoFileItem.FormatBytes(NewBytes));
                }
                if (ExistingCount > 0)
                {
                    return L.F("TreeExistingOnly",
                        Name, ExistingCount);
                }
                return Name;
            }
        }
    }

    public sealed class ScanResult
    {
        public List<VideoFileItem> Videos { get; private set; }
        public int SkippedPhotosCount { get; set; }
        public int SkippedOtherCount { get; set; }
        public int NewCount { get; set; }
        public int AlreadyImportedCount { get; set; }
        public long NewBytes { get; set; }
        public List<FolderTreeNode> TreeRoots { get; private set; }

        public ScanResult()
        {
            Videos = new List<VideoFileItem>();
            TreeRoots = new List<FolderTreeNode>();
        }
    }

    public sealed class AppSettings
    {
        public const string DefaultVideoExtensions =
            ".mp4, .mov, .avi, .mkv, .mts, .m2ts, .m4v, .wmv, .3gp, .mpg, .mpeg, .ts, .webm, .flv, .vob, .braw, .r3d, .mxf, .insv";

        public const string DefaultFileNameTemplate = "{rok}-{miesiac}-{dzien}_{urzadzenie}_{oryginalna}";

        public string SourceDir { get; set; }
        public string DestDir { get; set; }
        public bool DarkMode { get; set; }
        public bool AutoScanOnStartup { get; set; }
        public bool SkipAlreadyImported { get; set; }
        public bool SkipPhotos { get; set; }
        public string VideoExtensions { get; set; }
        public bool EnableCustomFileName { get; set; }
        public string FileNameTemplate { get; set; }
        public bool VerifyByChecksum { get; set; }
        public double CardWidth { get; set; }
        public string Language { get; set; }

        public AppSettings()
        {
            SourceDir = "";
            DestDir = "";
            DarkMode = false;
            AutoScanOnStartup = false;
            SkipAlreadyImported = true;
            SkipPhotos = true;
            VideoExtensions = DefaultVideoExtensions;
            EnableCustomFileName = false;
            FileNameTemplate = DefaultFileNameTemplate;
            VerifyByChecksum = false;
            CardWidth = 206.0;
            Language = "pl";
        }

        public AppSettings Clone()
        {
            return new AppSettings
            {
                SourceDir = SourceDir ?? "",
                DestDir = DestDir ?? "",
                DarkMode = DarkMode,
                AutoScanOnStartup = AutoScanOnStartup,
                SkipAlreadyImported = SkipAlreadyImported,
                SkipPhotos = SkipPhotos,
                VideoExtensions = string.IsNullOrWhiteSpace(VideoExtensions) ? DefaultVideoExtensions : VideoExtensions,
                EnableCustomFileName = EnableCustomFileName,
                FileNameTemplate = string.IsNullOrWhiteSpace(FileNameTemplate) ? DefaultFileNameTemplate : FileNameTemplate,
                VerifyByChecksum = VerifyByChecksum,
                CardWidth = CardWidth >= 140.0 && CardWidth <= 360.0 ? CardWidth : 206.0,
                Language = (Language == "en") ? "en" : "pl"
            };
        }

        public HashSet<string> GetVideoExtensionsSet()
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string raw = string.IsNullOrWhiteSpace(VideoExtensions) ? DefaultVideoExtensions : VideoExtensions;
            string[] parts = raw.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in parts)
            {
                string ext = p.Trim();
                if (!ext.StartsWith(".")) ext = "." + ext;
                if (ext.Length > 1) set.Add(ext);
            }
            return set;
        }
    }
}
