using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace VideoImporter
{
    public sealed class ImportProgress
    {
        public int CompletedFiles { get; set; }
        public int TotalFiles { get; set; }
        public string CurrentFileName { get; set; }
        public long CopiedBytes { get; set; }
        public long TotalBytes { get; set; }
    }

    public static class ImporterService
    {
        private sealed class StateEntry
        {
            public string RelativeTargetDir;
            public string TargetFileName;
            public string FileHash;
        }

        private const string StateFileName = ".video_import_state.tsv";
        private const string LegacyHistoryFileName = ".video_import_history.tsv";

        private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mov", ".avi", ".mkv", ".mts", ".m2ts", ".m4v",
            ".wmv", ".3gp", ".mpg", ".mpeg", ".ts", ".webm", ".flv",
            ".vob", ".braw", ".r3d", ".mxf", ".insv"
        };

        private static readonly HashSet<string> PhotoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".heic", ".heif", ".raw", ".cr2",
            ".cr3", ".nef", ".arw", ".dng", ".raf", ".orf", ".rw2",
            ".pef", ".srw", ".gif", ".bmp", ".tiff", ".tif", ".webp"
        };

        private static readonly HashSet<string> IgnoredDirNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "$RECYCLE.BIN", "System Volume Information", ".Trashes", ".Spotlight-V100", ".fseventsd"
        };

        public static ScanResult Scan(string sourceDir, string destRootDir, CancellationToken token)
        {
            return Scan(sourceDir, destRootDir, new AppSettings(), token);
        }

        public static ScanResult Scan(string sourceDir, string destRootDir, AppSettings settings, CancellationToken token)
        {
            ScanResult result = new ScanResult();
            if (string.IsNullOrWhiteSpace(sourceDir) || !Directory.Exists(sourceDir))
            {
                return result;
            }

            if (settings == null) settings = new AppSettings();
            HashSet<string> activeVideoExts = settings.GetVideoExtensionsSet();
            Dictionary<string, StateEntry> stateByKey;
            Dictionary<string, StateEntry> stateByHash;
            LoadImportState(destRootDir, out stateByKey, out stateByHash);
            List<string> files = new List<string>();
            EnumerateFilesSafe(sourceDir, files, token);

            foreach (string filePath in files)
            {
                token.ThrowIfCancellationRequested();

                string ext = Path.GetExtension(filePath);
                if (PhotoExtensions.Contains(ext))
                {
                    if (settings.SkipPhotos)
                    {
                        result.SkippedPhotosCount++;
                        continue;
                    }
                }

                if (!activeVideoExts.Contains(ext))
                {
                    result.SkippedOtherCount++;
                    continue;
                }

                FileInfo info;
                try
                {
                    info = new FileInfo(filePath);
                    if (!info.Exists) continue;
                }
                catch
                {
                    continue;
                }

                DateTime fileDate = info.LastWriteTime;
                string year = fileDate.ToString("yyyy", CultureInfo.InvariantCulture);
                string yearMonth = fileDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                string yearMonthDay = fileDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string relDir = Path.Combine(year, yearMonth, yearMonthDay);

                string deviceName = "";
                if (settings.EnableCustomFileName && TemplateUsesDevice(settings.FileNameTemplate))
                {
                    deviceName = MetadataHelper.GetDeviceName(filePath);
                }

                string targetFileName = BuildTargetFileName(info.Name, fileDate, deviceName, settings);

                string targetDir = string.IsNullOrWhiteSpace(destRootDir)
                    ? relDir
                    : Path.Combine(destRootDir, relDir);
                string targetPath = Path.Combine(targetDir, targetFileName);

                bool alreadyImported = false;
                string note = "Gotowy do importu";
                string knownHash = "";
                string existingTargetPath = "";

                if (!string.IsNullOrWhiteSpace(destRootDir))
                {
                    if (settings.SkipAlreadyImported)
                    {
                        string key = BuildStateKey(info.Name, info.Length, info.LastWriteTimeUtc.Ticks);
                        StateEntry entry;
                        if (stateByKey.TryGetValue(key, out entry))
                        {
                            alreadyImported = true;
                            knownHash = entry.FileHash ?? "";
                            if (!string.IsNullOrEmpty(entry.TargetFileName))
                            {
                                existingTargetPath = Path.Combine(destRootDir, entry.RelativeTargetDir ?? "", entry.TargetFileName);
                            }
                            note = "Znaleziono w pliku stanu importu";
                        }
                        else if (File.Exists(targetPath))
                        {
                            try
                            {
                                FileInfo existing = new FileInfo(targetPath);
                                if (!settings.VerifyByChecksum && existing.Length == info.Length)
                                {
                                    alreadyImported = true;
                                    existingTargetPath = targetPath;
                                    note = "Plik istnieje w katalogu docelowym";
                                }
                                else
                                {
                                    targetPath = GetUniqueTargetPath(targetDir, targetFileName);
                                    note = "Kolizja nazwy — zostanie zapisany jako " + Path.GetFileName(targetPath);
                                }
                            }
                            catch
                            {
                            }
                        }
                    }
                    else if (File.Exists(targetPath))
                    {
                        targetPath = GetUniqueTargetPath(targetDir, targetFileName);
                        note = "Kolizja nazwy — zostanie zapisany jako " + Path.GetFileName(targetPath);
                    }
                }

                VideoFileItem item = new VideoFileItem
                {
                    SourcePath = filePath,
                    FileName = info.Name,
                    TargetFileName = Path.GetFileName(targetPath),
                    DeviceName = deviceName,
                    ExistingTargetPath = existingTargetPath,
                    FileHash = knownHash,
                    FileSize = info.Length,
                    FileDate = fileDate,
                    LastWriteTicksUtc = info.LastWriteTimeUtc.Ticks,
                    RelativeTargetDir = relDir,
                    TargetPath = targetPath,
                    Status = alreadyImported ? ImportStatus.AlreadyImported : ImportStatus.New,
                    IsSelected = !alreadyImported,
                    StatusNote = note
                };

                result.Videos.Add(item);
                if (alreadyImported)
                {
                    result.AlreadyImportedCount++;
                }
                else
                {
                    result.NewCount++;
                    result.NewBytes += info.Length;
                }
            }

            result.Videos.Sort(delegate(VideoFileItem a, VideoFileItem b)
            {
                int cmp = b.FileDate.CompareTo(a.FileDate);
                if (cmp != 0) return cmp;
                return string.Compare(a.FileName, b.FileName, StringComparison.OrdinalIgnoreCase);
            });

            BuildTree(result, destRootDir);
            return result;
        }

        public static void BuildTree(ScanResult result, string destRootDir)
        {
            result.TreeRoots.Clear();
            string rootName = string.IsNullOrWhiteSpace(destRootDir)
                ? L.T("TreeEmptyDest")
                : destRootDir;

            FolderTreeNode root = new FolderTreeNode
            {
                Name = rootName,
                FullRelativePath = ""
            };

            Dictionary<string, FolderTreeNode> yearMap = new Dictionary<string, FolderTreeNode>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, FolderTreeNode> monthMap = new Dictionary<string, FolderTreeNode>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, FolderTreeNode> dayMap = new Dictionary<string, FolderTreeNode>(StringComparer.OrdinalIgnoreCase);

            foreach (VideoFileItem item in result.Videos)
            {
                bool countAsNew = ((item.Status == ImportStatus.New || item.Status == ImportStatus.AlreadyImported) && item.IsSelected);
                bool countAsExisting = ((item.Status == ImportStatus.AlreadyImported && !item.IsSelected) || item.Status == ImportStatus.Imported);
                if (!countAsNew && !countAsExisting)
                {
                    continue;
                }

                string year = item.FileDate.ToString("yyyy", CultureInfo.InvariantCulture);
                string yearMonth = item.FileDate.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                string yearMonthDay = item.FileDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                FolderTreeNode yearNode;
                if (!yearMap.TryGetValue(year, out yearNode))
                {
                    yearNode = new FolderTreeNode { Name = year, FullRelativePath = year };
                    yearMap[year] = yearNode;
                    root.Children.Add(yearNode);
                }

                string monthKey = year + "/" + yearMonth;
                FolderTreeNode monthNode;
                if (!monthMap.TryGetValue(monthKey, out monthNode))
                {
                    monthNode = new FolderTreeNode { Name = yearMonth, FullRelativePath = Path.Combine(year, yearMonth) };
                    monthMap[monthKey] = monthNode;
                    yearNode.Children.Add(monthNode);
                }

                string dayKey = monthKey + "/" + yearMonthDay;
                FolderTreeNode dayNode;
                if (!dayMap.TryGetValue(dayKey, out dayNode))
                {
                    dayNode = new FolderTreeNode { Name = yearMonthDay, FullRelativePath = item.RelativeTargetDir };
                    dayMap[dayKey] = dayNode;
                    monthNode.Children.Add(dayNode);
                }

                FolderTreeNode[] nodesToUpdate = { root, yearNode, monthNode, dayNode };
                foreach (FolderTreeNode node in nodesToUpdate)
                {
                    if (countAsNew)
                    {
                        node.NewCount++;
                        node.NewBytes += item.FileSize;
                    }
                    else if (countAsExisting)
                    {
                        node.ExistingCount++;
                    }
                }
            }

            SortTreeRecursive(root);
            result.TreeRoots.Add(root);
        }

        private static void SortTreeRecursive(FolderTreeNode node)
        {
            node.Children.Sort(delegate(FolderTreeNode a, FolderTreeNode b)
            {
                return string.Compare(b.Name, a.Name, StringComparison.OrdinalIgnoreCase);
            });
            foreach (FolderTreeNode child in node.Children)
            {
                SortTreeRecursive(child);
            }
        }

        public static void VerifyChecksums(
            IList<VideoFileItem> items,
            string destRootDir,
            AppSettings settings,
            Action<int, int, string> onProgress,
            Action<VideoFileItem> onItemUpdated,
            CancellationToken token)
        {
            if (items == null || items.Count == 0 || string.IsNullOrWhiteSpace(destRootDir)) return;

            Dictionary<string, StateEntry> stateByKey;
            Dictionary<string, StateEntry> stateByHash;
            LoadImportState(destRootDir, out stateByKey, out stateByHash);

            HashSet<string> activeVideoExts = (settings ?? new AppSettings()).GetVideoExtensionsSet();
            Dictionary<long, List<string>> destBySize = BuildDestSizeIndex(destRootDir, activeVideoExts, token);
            Dictionary<string, string> destHashCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            List<VideoFileItem> candidates = new List<VideoFileItem>();
            foreach (VideoFileItem item in items)
            {
                if (item.Status == ImportStatus.New || string.IsNullOrEmpty(item.FileHash))
                {
                    candidates.Add(item);
                }
            }

            int done = 0;
            foreach (VideoFileItem item in candidates)
            {
                token.ThrowIfCancellationRequested();
                if (onProgress != null) onProgress(done, candidates.Count, item.FileName);

                string srcHash = ComputeMd5(item.SourcePath, token);
                item.FileHash = srcHash;

                if (item.Status != ImportStatus.New)
                {
                    if (onItemUpdated != null) onItemUpdated(item);
                    done++;
                    continue;
                }

                bool matched = false;
                string note = item.StatusNote;
                string matchedExistingPath = "";

                StateEntry hashEntry;
                if (!string.IsNullOrEmpty(srcHash) && stateByHash.TryGetValue(srcHash, out hashEntry))
                {
                    matched = true;
                    note = "Identyczna suma kontrolna MD5 (stan importu)";
                    if (!string.IsNullOrEmpty(hashEntry.TargetFileName))
                    {
                        matchedExistingPath = Path.Combine(destRootDir, hashEntry.RelativeTargetDir ?? "", hashEntry.TargetFileName);
                    }
                }
                else if (!string.IsNullOrEmpty(srcHash))
                {
                    List<string> sizeMatches;
                    if (destBySize.TryGetValue(item.FileSize, out sizeMatches))
                    {
                        foreach (string candPath in sizeMatches)
                        {
                            token.ThrowIfCancellationRequested();
                            string candHash;
                            if (!destHashCache.TryGetValue(candPath, out candHash))
                            {
                                candHash = ComputeMd5(candPath, token);
                                destHashCache[candPath] = candHash;
                            }
                            if (!string.IsNullOrEmpty(candHash) &&
                                string.Equals(candHash, srcHash, StringComparison.OrdinalIgnoreCase))
                            {
                                matched = true;
                                matchedExistingPath = candPath;
                                note = "Identyczna suma kontrolna MD5 w katalogu docelowym";
                                break;
                            }
                        }
                    }
                }

                if (matched)
                {
                    item.Status = ImportStatus.AlreadyImported;
                    item.IsSelected = false;
                    item.ExistingTargetPath = matchedExistingPath;
                    item.StatusNote = note;
                    if (onItemUpdated != null) onItemUpdated(item);
                }
                else
                {
                    if (onItemUpdated != null) onItemUpdated(item);
                }

                done++;
            }

            if (onProgress != null) onProgress(candidates.Count, candidates.Count, "");
        }

        public static int ImportFiles(
            IList<VideoFileItem> itemsToImport,
            string destRootDir,
            Action<ImportProgress> onProgress,
            Action<VideoFileItem> onItemUpdated,
            CancellationToken token)
        {
            return ImportFiles(itemsToImport, destRootDir, false, onProgress, onItemUpdated, token);
        }

        public static int ImportFiles(
            IList<VideoFileItem> itemsToImport,
            string destRootDir,
            bool computeChecksum,
            Action<ImportProgress> onProgress,
            Action<VideoFileItem> onItemUpdated,
            CancellationToken token)
        {
            if (string.IsNullOrWhiteSpace(destRootDir))
            {
                throw new InvalidOperationException("Nie wskazano katalogu docelowego.");
            }

            Directory.CreateDirectory(destRootDir);

            long totalBytes = 0;
            foreach (VideoFileItem item in itemsToImport)
            {
                totalBytes += item.FileSize;
            }

            long copiedBytes = 0;
            int completed = 0;
            int importedCount = 0;

            foreach (VideoFileItem item in itemsToImport)
            {
                token.ThrowIfCancellationRequested();

                if (onProgress != null)
                {
                    onProgress(new ImportProgress
                    {
                        CompletedFiles = completed,
                        TotalFiles = itemsToImport.Count,
                        CurrentFileName = item.FileName,
                        CopiedBytes = copiedBytes,
                        TotalBytes = totalBytes
                    });
                }

                try
                {
                    string targetDir = Path.GetDirectoryName(item.TargetPath);
                    if (!string.IsNullOrEmpty(targetDir))
                    {
                        Directory.CreateDirectory(targetDir);
                    }

                    if (computeChecksum && string.IsNullOrEmpty(item.FileHash))
                    {
                        item.FileHash = ComputeMd5(item.SourcePath, token);
                    }

                    bool isReimport = (item.Status == ImportStatus.AlreadyImported);
                    string finalTarget = item.TargetPath;

                    if (!isReimport && File.Exists(finalTarget))
                    {
                        bool isDuplicate = false;
                        if (computeChecksum && !string.IsNullOrEmpty(item.FileHash))
                        {
                            string existingHash = ComputeMd5(finalTarget, token);
                            isDuplicate = string.Equals(existingHash, item.FileHash, StringComparison.OrdinalIgnoreCase);
                        }
                        else
                        {
                            FileInfo existing = new FileInfo(finalTarget);
                            isDuplicate = (existing.Length == item.FileSize);
                        }

                        if (isDuplicate)
                        {
                            item.Status = ImportStatus.AlreadyImported;
                            item.IsSelected = false;
                            item.ExistingTargetPath = finalTarget;
                            item.StatusNote = computeChecksum
                                ? "Pominięto — identyczna suma kontrolna MD5"
                                : "Pominięto — plik już istnieje";
                            AppendStateRecord(destRootDir, item);
                            if (onItemUpdated != null) onItemUpdated(item);
                            completed++;
                            copiedBytes += item.FileSize;
                            continue;
                        }
                        finalTarget = GetUniqueTargetPath(targetDir, Path.GetFileName(finalTarget));
                        item.TargetPath = finalTarget;
                        item.TargetFileName = Path.GetFileName(finalTarget);
                    }

                    string tempPath = finalTarget + ".import_tmp";
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }

                    CopyFileWithCancellation(item.SourcePath, tempPath, token);
                    File.SetLastWriteTime(tempPath, item.FileDate);

                    if (isReimport)
                    {
                        if (!string.IsNullOrEmpty(item.ExistingTargetPath) && File.Exists(item.ExistingTargetPath))
                        {
                            File.Delete(item.ExistingTargetPath);
                        }
                        if (File.Exists(finalTarget))
                        {
                            File.Delete(finalTarget);
                        }
                    }

                    File.Move(tempPath, finalTarget);

                    item.ExistingTargetPath = finalTarget;
                    AppendStateRecord(destRootDir, item);

                    item.Status = ImportStatus.Imported;
                    item.IsSelected = false;
                    item.StatusNote = isReimport ? "Zastąpiono poprzedni plik" : "Zaimportowano pomyślnie";
                    importedCount++;
                }
                catch (OperationCanceledException)
                {
                    string tempPath = item.TargetPath + ".import_tmp";
                    try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                    throw;
                }
                catch (Exception ex)
                {
                    item.Status = ImportStatus.SkippedError;
                    item.StatusNote = "Błąd: " + ex.Message;
                }

                if (onItemUpdated != null) onItemUpdated(item);
                completed++;
                copiedBytes += item.FileSize;
            }

            if (onProgress != null)
            {
                onProgress(new ImportProgress
                {
                    CompletedFiles = completed,
                    TotalFiles = itemsToImport.Count,
                    CurrentFileName = "",
                    CopiedBytes = copiedBytes,
                    TotalBytes = totalBytes
                });
            }

            return importedCount;
        }

        private static void CopyFileWithCancellation(string sourcePath, string destPath, CancellationToken token)
        {
            const int bufferSize = 1024 * 1024; // 1 MB
            byte[] buffer = new byte[bufferSize];

            using (FileStream src = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize))
            using (FileStream dst = new FileStream(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize))
            {
                int bytesRead;
                while ((bytesRead = src.Read(buffer, 0, buffer.Length)) > 0)
                {
                    token.ThrowIfCancellationRequested();
                    dst.Write(buffer, 0, bytesRead);
                }
            }
        }

        private static void EnumerateFilesSafe(string dir, List<string> output, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            try
            {
                foreach (string file in Directory.GetFiles(dir))
                {
                    output.Add(file);
                }
            }
            catch
            {
            }

            try
            {
                foreach (string subDir in Directory.GetDirectories(dir))
                {
                    string name = Path.GetFileName(subDir);
                    if (IgnoredDirNames.Contains(name))
                    {
                        continue;
                    }
                    EnumerateFilesSafe(subDir, output, token);
                }
            }
            catch
            {
            }
        }

        private static string GetUniqueTargetPath(string targetDir, string fileName)
        {
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            int counter = 1;
            string candidate;
            do
            {
                candidate = Path.Combine(targetDir, string.Format("{0}_{1}{2}", baseName, counter, ext));
                counter++;
            } while (File.Exists(candidate));
            return candidate;
        }

        public static string ComputeMd5(string filePath, CancellationToken token)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath)) return "";

            const int bufferSize = 1024 * 1024;
            byte[] buffer = new byte[bufferSize];

            using (MD5 md5 = MD5.Create())
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize))
            {
                int bytesRead;
                while ((bytesRead = fs.Read(buffer, 0, buffer.Length)) > 0)
                {
                    token.ThrowIfCancellationRequested();
                    md5.TransformBlock(buffer, 0, bytesRead, null, 0);
                }
                md5.TransformFinalBlock(new byte[0], 0, 0);
                byte[] hash = md5.Hash;
                StringBuilder sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }
        }

        private static Dictionary<long, List<string>> BuildDestSizeIndex(
            string destRootDir,
            HashSet<string> videoExts,
            CancellationToken token)
        {
            Dictionary<long, List<string>> map = new Dictionary<long, List<string>>();
            if (string.IsNullOrWhiteSpace(destRootDir) || !Directory.Exists(destRootDir))
            {
                return map;
            }

            List<string> destFiles = new List<string>();
            EnumerateFilesSafe(destRootDir, destFiles, token);
            foreach (string path in destFiles)
            {
                token.ThrowIfCancellationRequested();
                string ext = Path.GetExtension(path);
                if (!videoExts.Contains(ext)) continue;
                try
                {
                    FileInfo fi = new FileInfo(path);
                    if (!fi.Exists) continue;
                    List<string> list;
                    if (!map.TryGetValue(fi.Length, out list))
                    {
                        list = new List<string>();
                        map[fi.Length] = list;
                    }
                    list.Add(path);
                }
                catch
                {
                }
            }
            return map;
        }

        private static string BuildStateKey(string fileName, long fileSize, long lastWriteTicksUtc)
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}",
                (fileName ?? "").ToLowerInvariant(), fileSize, lastWriteTicksUtc);
        }

        private static void LoadImportState(
            string destRootDir,
            out Dictionary<string, StateEntry> byKey,
            out Dictionary<string, StateEntry> byHash)
        {
            byKey = new Dictionary<string, StateEntry>(StringComparer.Ordinal);
            byHash = new Dictionary<string, StateEntry>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(destRootDir)) return;

            string[] candidatePaths =
            {
                Path.Combine(destRootDir, LegacyHistoryFileName),
                Path.Combine(destRootDir, StateFileName)
            };

            foreach (string path in candidatePaths)
            {
                if (!File.Exists(path)) continue;
                try
                {
                    string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                    foreach (string line in lines)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        string[] parts = line.Split('\t');
                        // v1.4.0+ state format:
                        // OriginalFileName \t FileSize \t LastWriteTicksUtc \t RelativeTargetDir \t TargetFileName \t FileHash \t ImportedAtUtc
                        if (parts.Length >= 3)
                        {
                            long size;
                            long ticks;
                            if (long.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out size) &&
                                long.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks))
                            {
                                string hash = (parts.Length >= 6 && (parts[5].Length == 32 || parts[5].Length == 64) && IsHexString(parts[5]))
                                    ? parts[5]
                                    : "";
                                StateEntry entry = new StateEntry
                                {
                                    RelativeTargetDir = parts.Length >= 4 ? parts[3] : "",
                                    TargetFileName = parts.Length >= 5 ? parts[4] : parts[0],
                                    FileHash = hash
                                };
                                byKey[BuildStateKey(parts[0], size, ticks)] = entry;
                                if (!string.IsNullOrEmpty(hash))
                                {
                                    byHash[hash] = entry;
                                }
                            }
                        }
                        // Legacy v1.3.0 format: SHA256 \t FileSize \t FileName \t RelativeTargetDir ...
                        if (parts.Length >= 1 && (parts[0].Length == 32 || parts[0].Length == 64) && IsHexString(parts[0]))
                        {
                            StateEntry legacyEntry = new StateEntry
                            {
                                RelativeTargetDir = parts.Length >= 4 ? parts[3] : "",
                                TargetFileName = parts.Length >= 3 ? parts[2] : "",
                                FileHash = parts[0]
                            };
                            byHash[parts[0]] = legacyEntry;
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private static bool IsHexString(string s)
        {
            foreach (char c in s)
            {
                bool isHex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!isHex) return false;
            }
            return true;
        }

        private static void AppendStateRecord(string destRootDir, VideoFileItem item)
        {
            try
            {
                string statePath = Path.Combine(destRootDir, StateFileName);
                bool isNew = !File.Exists(statePath);
                string line = string.Format(CultureInfo.InvariantCulture, "{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\r\n",
                    item.FileName,
                    item.FileSize,
                    item.LastWriteTicksUtc,
                    item.RelativeTargetDir ?? "",
                    item.TargetFileName ?? item.FileName,
                    item.FileHash ?? "",
                    DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));

                byte[] bytes = Encoding.UTF8.GetBytes(line);
                using (FileStream fs = new FileStream(statePath, FileMode.Append, FileAccess.Write, FileShare.Read))
                {
                    fs.Write(bytes, 0, bytes.Length);
                }

                if (isNew)
                {
                    FileAttributes attrs = File.GetAttributes(statePath);
                    File.SetAttributes(statePath, attrs | FileAttributes.Hidden);
                }
            }
            catch
            {
            }
        }

        public static bool TemplateUsesDevice(string template)
        {
            if (string.IsNullOrWhiteSpace(template)) return false;
            return template.IndexOf("{urzadzenie}", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   template.IndexOf("{device}", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string BuildTargetFileName(string originalFileName, DateTime fileDate, string deviceName, AppSettings settings)
        {
            if (settings == null || !settings.EnableCustomFileName)
            {
                return originalFileName;
            }

            string template = string.IsNullOrWhiteSpace(settings.FileNameTemplate)
                ? AppSettings.DefaultFileNameTemplate
                : settings.FileNameTemplate.Trim();

            string ext = Path.GetExtension(originalFileName);
            string baseName = Path.GetFileNameWithoutExtension(originalFileName);
            string safeDevice = MetadataHelper.SanitizeForFileName(deviceName);

            string result = ReplaceIgnoreCase(template, "{rok}", fileDate.ToString("yyyy", CultureInfo.InvariantCulture));
            result = ReplaceIgnoreCase(result, "{YYYY}", fileDate.ToString("yyyy", CultureInfo.InvariantCulture));
            result = ReplaceIgnoreCase(result, "{miesiac}", fileDate.ToString("MM", CultureInfo.InvariantCulture));
            result = ReplaceIgnoreCase(result, "{MM}", fileDate.ToString("MM", CultureInfo.InvariantCulture));
            result = ReplaceIgnoreCase(result, "{dzien}", fileDate.ToString("dd", CultureInfo.InvariantCulture));
            result = ReplaceIgnoreCase(result, "{DD}", fileDate.ToString("dd", CultureInfo.InvariantCulture));
            result = ReplaceIgnoreCase(result, "{urzadzenie}", safeDevice);
            result = ReplaceIgnoreCase(result, "{device}", safeDevice);
            result = ReplaceIgnoreCase(result, "{oryginalna}", baseName);
            result = ReplaceIgnoreCase(result, "{nazwa}", baseName);

            // Clean up empty device separators like "__", "--", "_-", "-_"
            while (result.Contains("__")) result = result.Replace("__", "_");
            while (result.Contains("--")) result = result.Replace("--", "-");
            result = result.Replace("_-_", "_").Replace("-_-", "-").Replace("_-", "_").Replace("-_", "_");
            result = result.Trim(' ', '_', '-');

            // Sanitize invalid characters
            result = MetadataHelper.SanitizeForFileName(result);
            if (string.IsNullOrWhiteSpace(result))
            {
                result = baseName;
            }

            return result + ext;
        }

        private static string ReplaceIgnoreCase(string input, string oldValue, string newValue)
        {
            int idx = input.IndexOf(oldValue, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return input;

            StringBuilder sb = new StringBuilder();
            int prev = 0;
            while (idx >= 0)
            {
                sb.Append(input, prev, idx - prev);
                sb.Append(newValue ?? "");
                prev = idx + oldValue.Length;
                idx = input.IndexOf(oldValue, prev, StringComparison.OrdinalIgnoreCase);
            }
            sb.Append(input, prev, input.Length - prev);
            return sb.ToString();
        }

        public static void SaveSettings(AppSettings settings)
        {
            if (settings == null) return;
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VideoImporter");
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "settings.ini");
                string[] lines = new[]
                {
                    "SourceDir=" + (settings.SourceDir ?? ""),
                    "DestDir=" + (settings.DestDir ?? ""),
                    "DarkMode=" + (settings.DarkMode ? "1" : "0"),
                    "AutoScanOnStartup=" + (settings.AutoScanOnStartup ? "1" : "0"),
                    "SkipAlreadyImported=" + (settings.SkipAlreadyImported ? "1" : "0"),
                    "SkipPhotos=" + (settings.SkipPhotos ? "1" : "0"),
                    "VideoExtensions=" + (settings.VideoExtensions ?? AppSettings.DefaultVideoExtensions),
                    "EnableCustomFileName=" + (settings.EnableCustomFileName ? "1" : "0"),
                    "FileNameTemplate=" + (settings.FileNameTemplate ?? AppSettings.DefaultFileNameTemplate),
                    "VerifyByChecksum=" + (settings.VerifyByChecksum ? "1" : "0"),
                    "CardWidth=" + settings.CardWidth.ToString("0", CultureInfo.InvariantCulture),
                    "Language=" + ((settings.Language == "en") ? "en" : "pl")
                };
                File.WriteAllLines(path, lines, Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static AppSettings LoadSettings()
        {
            AppSettings settings = new AppSettings();
            try
            {
                string appDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "VideoImporter");
                string iniPath = Path.Combine(appDir, "settings.ini");
                if (File.Exists(iniPath))
                {
                    string[] lines = File.ReadAllLines(iniPath, Encoding.UTF8);
                    foreach (string line in lines)
                    {
                        int eq = line.IndexOf('=');
                        if (eq <= 0) continue;
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1);
                        switch (key)
                        {
                            case "SourceDir": settings.SourceDir = val; break;
                            case "DestDir": settings.DestDir = val; break;
                            case "DarkMode": settings.DarkMode = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase)); break;
                            case "AutoScanOnStartup": settings.AutoScanOnStartup = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase)); break;
                            case "SkipAlreadyImported": settings.SkipAlreadyImported = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase)); break;
                            case "SkipPhotos": settings.SkipPhotos = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase)); break;
                            case "VideoExtensions":
                                if (!string.IsNullOrWhiteSpace(val)) settings.VideoExtensions = val;
                                break;
                            case "EnableCustomFileName":
                                settings.EnableCustomFileName = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase));
                                break;
                            case "FileNameTemplate":
                                if (!string.IsNullOrWhiteSpace(val)) settings.FileNameTemplate = val;
                                break;
                            case "VerifyByChecksum":
                                settings.VerifyByChecksum = (val == "1" || val.Equals("true", StringComparison.OrdinalIgnoreCase));
                                break;
                            case "CardWidth":
                                double cw;
                                if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out cw) && cw >= 140.0 && cw <= 360.0)
                                {
                                    settings.CardWidth = cw;
                                }
                                break;
                            case "Language":
                                settings.Language = (val == "en") ? "en" : "pl";
                                break;
                        }
                    }
                    return settings;
                }

                // Fallback migration from v1.0.0 settings.txt
                string oldPath = Path.Combine(appDir, "settings.txt");
                if (File.Exists(oldPath))
                {
                    string[] lines = File.ReadAllLines(oldPath, Encoding.UTF8);
                    if (lines.Length > 0) settings.SourceDir = lines[0];
                    if (lines.Length > 1) settings.DestDir = lines[1];
                }
            }
            catch
            {
            }
            return settings;
        }
    }
}
