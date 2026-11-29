using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Hashing
{
    /// <summary>
    /// Displays the native Windows folder picker using IFileOpenDialog with
    /// FOS_PICKFOLDERS. Unlike the legacy SHBrowseForFolder dialog, this uses
    /// the modern Explorer-style dialog with the normal navigation pane,
    /// address bar, search and filesystem locations.
    /// </summary>
    internal static class NativeFolderPicker
    {
        private const int HResultCancelled = unchecked((int)0x800704C7);
        private const int EAbort = unchecked((int)0x80004004);
        private const uint SigDnFileSystemPath = 0x80058000;

        internal static string Show(IWin32Window owner, string title, string initialPath, string selectButtonText)
        {
            IFileOpenDialog dialog = null;
            IShellItem initialFolder = null;
            IShellItem selectedFolder = null;
            IntPtr selectedPath = IntPtr.Zero;

            try
            {
                dialog = (IFileOpenDialog)new FileOpenDialogClass();

                FileOpenOptions options;
                dialog.GetOptions(out options);
                options |= FileOpenOptions.PickFolders |
                           FileOpenOptions.ForceFileSystem |
                           FileOpenOptions.PathMustExist |
                           FileOpenOptions.DontAddToRecent;
                dialog.SetOptions(options);

                if (!string.IsNullOrWhiteSpace(title))
                    dialog.SetTitle(title);

                if (!string.IsNullOrWhiteSpace(selectButtonText))
                    dialog.SetOkButtonLabel(selectButtonText);

                if (!string.IsNullOrWhiteSpace(initialPath) && Directory.Exists(initialPath))
                {
                    Guid shellItemId = typeof(IShellItem).GUID;
                    int createResult = SHCreateItemFromParsingName(
                        initialPath, IntPtr.Zero, ref shellItemId, out initialFolder);

                    if (createResult >= 0 && initialFolder != null)
                        dialog.SetFolder(initialFolder);
                }

                IntPtr ownerHandle = owner == null ? IntPtr.Zero : owner.Handle;
                int result = dialog.Show(ownerHandle);
                if (result == HResultCancelled || result == EAbort)
                    return null;

                Marshal.ThrowExceptionForHR(result);
                dialog.GetResult(out selectedFolder);
                selectedFolder.GetDisplayName(SigDnFileSystemPath, out selectedPath);
                return Marshal.PtrToStringUni(selectedPath);
            }
            finally
            {
                if (selectedPath != IntPtr.Zero)
                    Marshal.FreeCoTaskMem(selectedPath);

                ReleaseComObject(selectedFolder);
                ReleaseComObject(initialFolder);
                ReleaseComObject(dialog);
            }
        }

        private static void ReleaseComObject(object instance)
        {
            if (instance != null && Marshal.IsComObject(instance))
                Marshal.ReleaseComObject(instance);
        }

        [Flags]
        private enum FileOpenOptions : uint
        {
            OverwritePrompt = 0x00000002,
            StrictFileTypes = 0x00000004,
            NoChangeDirectory = 0x00000008,
            PickFolders = 0x00000020,
            ForceFileSystem = 0x00000040,
            AllNonStorageItems = 0x00000080,
            NoValidate = 0x00000100,
            AllowMultiSelect = 0x00000200,
            PathMustExist = 0x00000800,
            FileMustExist = 0x00001000,
            CreatePrompt = 0x00002000,
            ShareAware = 0x00004000,
            NoReadOnlyReturn = 0x00008000,
            NoTestFileCreate = 0x00010000,
            HideMruPlaces = 0x00020000,
            HidePinnedPlaces = 0x00040000,
            NoDereferenceLinks = 0x00100000,
            DontAddToRecent = 0x02000000
        }

        [ComImport]
        [Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
        [ClassInterface(ClassInterfaceType.None)]
        private class FileOpenDialogClass
        {
        }

        [ComImport]
        [Guid("D57C7288-D4AD-4768-BE02-9D969532D960")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog
        {
            [PreserveSig]
            int Show(IntPtr parent);

            void SetFileTypes(uint count, IntPtr filters);
            void SetFileTypeIndex(uint index);
            void GetFileTypeIndex(out uint index);
            void Advise(IntPtr events, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(FileOpenOptions options);
            void GetOptions(out FileOpenOptions options);
            void SetDefaultFolder(IShellItem folder);
            void SetFolder(IShellItem folder);
            void GetFolder(out IShellItem folder);
            void GetCurrentSelection(out IShellItem item);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName(out IntPtr name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string label);
            void GetResult(out IShellItem item);
            void AddPlace(IShellItem folder, int location);
            void SetDefaultExtension([MarshalAs(UnmanagedType.LPWStr)] string extension);
            void Close(int result);
            void SetClientGuid(ref Guid guid);
            void ClearClientData();
            void SetFilter(IntPtr filter);
            void GetResults(out IntPtr results);
            void GetSelectedItems(out IntPtr items);
        }

        [ComImport]
        [Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr bindContext, ref Guid handlerId, ref Guid interfaceId, out IntPtr result);
            void GetParent(out IShellItem parent);
            void GetDisplayName(uint displayNameType, out IntPtr name);
            void GetAttributes(uint attributeMask, out uint attributes);
            void Compare(IShellItem item, uint hint, out int order);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName(
            [MarshalAs(UnmanagedType.LPWStr)] string path,
            IntPtr bindContext,
            ref Guid interfaceId,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem item);
    }
}
