using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace VideoImporter
{
    public static class MetadataHelper
    {
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;

            public PROPERTYKEY(Guid fmtid, uint pid)
            {
                this.fmtid = fmtid;
                this.pid = pid;
            }
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93")]
        private interface IShellItem2
        {
            void BindToHandler(IntPtr pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid bhid, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
            void GetParent(out IntPtr ppsi);
            void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IntPtr psi, uint hint, out int piOrder);
            void GetPropertyStore(int flags, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
            void GetPropertyStoreWithCreateObject(int flags, [MarshalAs(UnmanagedType.IUnknown)] object punkCreateObject, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
            void GetPropertyStoreForKeys(IntPtr rgKeys, uint cKeys, int flags, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
            void GetPropertyDescriptionList([In] ref PROPERTYKEY keyType, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IntPtr ppv);
            void Update(IntPtr pbc);
            void GetProperty([In] ref PROPERTYKEY key, out object ppropvar);
            void GetCLSID([In] ref PROPERTYKEY key, out Guid pclsid);
            void GetFileTime([In] ref PROPERTYKEY key, out System.Runtime.InteropServices.ComTypes.FILETIME pft);
            void GetInt32([In] ref PROPERTYKEY key, out int pi);
            [PreserveSig]
            int GetString([In] ref PROPERTYKEY key, [MarshalAs(UnmanagedType.LPWStr)] out string ppsz);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string pszPath,
            IntPtr pbc,
            [MarshalAs(UnmanagedType.LPStruct)] Guid riid,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem2 ppv);

        private static readonly Guid ShellItem2Guid = new Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93");

        // System.Photo.CameraModel / CameraManufacturer
        private static readonly PROPERTYKEY PKEY_CameraManufacturer = new PROPERTYKEY(new Guid("14B81DA1-0135-4D31-96D9-6CBFC9671A99"), 271);
        private static readonly PROPERTYKEY PKEY_CameraModel = new PROPERTYKEY(new Guid("14B81DA1-0135-4D31-96D9-6CBFC9671A99"), 272);
        private static readonly PROPERTYKEY PKEY_DeviceModelName = new PROPERTYKEY(new Guid("78C34FC8-104A-4ACA-9EA4-524D52996E57"), 256);

        public static string GetDeviceName(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return "";
            }

            string model = TryGetShellDeviceName(filePath);
            if (!string.IsNullOrWhiteSpace(model))
            {
                return SanitizeForFileName(model);
            }

            string ext = Path.GetExtension(filePath);
            if (ext.Equals(".mp4", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".mov", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".m4v", StringComparison.OrdinalIgnoreCase) ||
                ext.Equals(".3gp", StringComparison.OrdinalIgnoreCase))
            {
                string atomModel = TryReadMp4DeviceModel(filePath);
                if (!string.IsNullOrWhiteSpace(atomModel))
                {
                    return SanitizeForFileName(atomModel);
                }
            }

            return "";
        }

        private static string TryGetShellDeviceName(string filePath)
        {
            IShellItem2 item = null;
            try
            {
                int hr = SHCreateItemFromParsingName(filePath, IntPtr.Zero, ShellItem2Guid, out item);
                if (hr != 0 || item == null) return "";

                string model = ReadShellString(item, PKEY_CameraModel);
                string make = ReadShellString(item, PKEY_CameraManufacturer);

                if (string.IsNullOrWhiteSpace(model))
                {
                    model = ReadShellString(item, PKEY_DeviceModelName);
                }

                if (!string.IsNullOrWhiteSpace(model) && !string.IsNullOrWhiteSpace(make))
                {
                    if (model.IndexOf(make, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return model.Trim();
                    }
                    return (make.Trim() + "_" + model.Trim());
                }

                return (model ?? make ?? "").Trim();
            }
            catch
            {
                return "";
            }
            finally
            {
                if (item != null)
                {
                    Marshal.ReleaseComObject(item);
                }
            }
        }

        private static string ReadShellString(IShellItem2 item, PROPERTYKEY key)
        {
            string val;
            int hr = item.GetString(ref key, out val);
            if (hr == 0 && !string.IsNullOrWhiteSpace(val))
            {
                return val.Trim();
            }
            return "";
        }

        private static string TryReadMp4DeviceModel(string filePath)
        {
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long len = fs.Length;
                    long pos = 0;
                    byte[] hdr = new byte[8];

                    while (pos + 8 <= len)
                    {
                        fs.Position = pos;
                        if (fs.Read(hdr, 0, 8) < 8) break;

                        long boxSize = ((long)hdr[0] << 24) | ((long)hdr[1] << 16) | ((long)hdr[2] << 8) | hdr[3];
                        string boxType = Encoding.ASCII.GetString(hdr, 4, 4);

                        if (boxSize == 1)
                        {
                            byte[] extSize = new byte[8];
                            if (fs.Read(extSize, 0, 8) < 8) break;
                            boxSize = ((long)extSize[0] << 56) | ((long)extSize[1] << 48) | ((long)extSize[2] << 40) | ((long)extSize[3] << 32) |
                                      ((long)extSize[4] << 24) | ((long)extSize[5] << 16) | ((long)extSize[6] << 8) | extSize[7];
                        }
                        else if (boxSize == 0)
                        {
                            boxSize = len - pos;
                        }

                        if (boxSize < 8) break;

                        if (boxType == "moov" && boxSize <= 16 * 1024 * 1024)
                        {
                            byte[] moovData = new byte[(int)boxSize];
                            fs.Position = pos;
                            int read = fs.Read(moovData, 0, moovData.Length);
                            return ExtractModelFromMoovBytes(moovData, read);
                        }

                        pos += boxSize;
                    }
                }
            }
            catch
            {
            }
            return "";
        }

        private static string ExtractModelFromMoovBytes(byte[] data, int length)
        {
            // Look for QuickTime / MP4 metadata keys in moov
            string[] markers = { "com.apple.quicktime.model", "\xA9mod", "FIRM" };
            foreach (string marker in markers)
            {
                byte[] pat = Encoding.GetEncoding(28591).GetBytes(marker);
                int idx = IndexOfBytes(data, length, pat);
                if (idx >= 0)
                {
                    if (marker == "\xA9mod" || marker == "FIRM")
                    {
                        string parsed = TryReadTextAtomPayload(data, length, idx + pat.Length);
                        if (!string.IsNullOrWhiteSpace(parsed)) return parsed;
                    }
                    else
                    {
                        // In QuickTime meta/keys+ilst, look nearby for "data" atom
                        int dataIdx = IndexOfBytes(data, Math.Min(length, idx + 128), Encoding.ASCII.GetBytes("data"), idx);
                        if (dataIdx >= 4)
                        {
                            string parsed = TryReadIlstDataValue(data, length, dataIdx - 4);
                            if (!string.IsNullOrWhiteSpace(parsed)) return parsed;
                        }
                    }
                }
            }
            return "";
        }

        private static string TryReadTextAtomPayload(byte[] data, int length, int start)
        {
            if (start + 4 > length) return "";
            int strLen = (data[start] << 8) | data[start + 1];
            if (strLen > 0 && strLen <= 80 && start + 4 + strLen <= length)
            {
                string s = Encoding.UTF8.GetString(data, start + 4, strLen).Trim('\0', ' ');
                if (IsPrintableAsciiOrUtf8(s)) return s;
            }
            return "";
        }

        private static string TryReadIlstDataValue(byte[] data, int length, int atomStart)
        {
            if (atomStart < 0 || atomStart + 16 > length) return "";
            int atomSize = (data[atomStart] << 24) | (data[atomStart + 1] << 16) | (data[atomStart + 2] << 8) | data[atomStart + 3];
            if (atomSize <= 16 || atomSize > 128 || atomStart + atomSize > length) return "";
            string s = Encoding.UTF8.GetString(data, atomStart + 16, atomSize - 16).Trim('\0', ' ');
            return IsPrintableAsciiOrUtf8(s) ? s : "";
        }

        private static bool IsPrintableAsciiOrUtf8(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return false;
            foreach (char c in s)
            {
                if (char.IsControl(c)) return false;
            }
            return true;
        }

        private static int IndexOfBytes(byte[] haystack, int haystackLen, byte[] needle, int start = 0)
        {
            int limit = haystackLen - needle.Length;
            for (int i = start; i <= limit; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return i;
            }
            return -1;
        }

        public static string SanitizeForFileName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(raw.Length);
            foreach (char c in raw.Trim())
            {
                if (Array.IndexOf(invalid, c) >= 0 || c == '/' || c == '\\')
                {
                    sb.Append('_');
                }
                else if (char.IsWhiteSpace(c))
                {
                    sb.Append('_');
                }
                else
                {
                    sb.Append(c);
                }
            }
            string res = sb.ToString();
            while (res.Contains("__")) res = res.Replace("__", "_");
            return res.Trim('_');
        }
    }
}
