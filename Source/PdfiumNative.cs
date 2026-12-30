using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Carga PDFium x64 desde los assets del mod y renderiza paginas como
    /// texturas de Unity, sin abrir un visor externo. En Proton/Wine se usa
    /// el pdfium.dll de Windows; no se sustituye por una biblioteca Linux.
    /// </summary>
    internal static class PdfiumNative
    {
        private const string LibName = "pdfium.dll";
        private const uint LoadWithAlteredSearchPath = 0x00000008;
        private const int FPDFBitmap_BGRA = 4;
        private const int FPDF_ANNOT = 0x01;
        private const int FPDF_REVERSE_BYTE_ORDER = 0x10;
        private const int MinDimension = 64;
        private const int MaxDimension = 2800;

        private static bool initialized;
        private static bool available;
        private static string loadError = string.Empty;
        private static string loadedPath = string.Empty;
        private static IntPtr nativeHandle;

        // PDFium se enlaza desde el handle cargado por ruta completa. Esto evita
        // que un DllImport posterior vuelva a buscar pdfium.dll por nombre en
        // Proton y cargue una copia distinta o falle con DllNotFoundException.
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void InitLibraryDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void DestroyLibraryDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr LoadDocumentDelegate(IntPtr pathUtf8, IntPtr password);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetPageCountDelegate(IntPtr document);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr LoadPageDelegate(IntPtr document, int pageIndex);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float GetPageWidthDelegate(IntPtr page);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate float GetPageHeightDelegate(IntPtr page);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr BitmapCreateExDelegate(int width, int height, int format, IntPtr firstScan, int stride);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int BitmapFillRectDelegate(IntPtr bitmap, int left, int top, int width, int height, uint color);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void RenderPageBitmapDelegate(IntPtr bitmap, IntPtr page, int startX, int startY, int sizeX, int sizeY, int rotate, int flags);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void BitmapDestroyDelegate(IntPtr bitmap);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ClosePageDelegate(IntPtr page);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void CloseDocumentDelegate(IntPtr document);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetLastErrorDelegate();

        private static InitLibraryDelegate initLibrary;
        private static DestroyLibraryDelegate destroyLibrary;
        private static LoadDocumentDelegate loadDocument;
        private static GetPageCountDelegate getPageCount;
        private static LoadPageDelegate loadPage;
        private static GetPageWidthDelegate getPageWidth;
        private static GetPageHeightDelegate getPageHeight;
        private static BitmapCreateExDelegate bitmapCreateEx;
        private static BitmapFillRectDelegate bitmapFillRect;
        private static RenderPageBitmapDelegate renderPageBitmap;
        private static BitmapDestroyDelegate bitmapDestroy;
        private static ClosePageDelegate closePage;
        private static CloseDocumentDelegate closeDocument;
        private static GetLastErrorDelegate getLastError;

        [DllImport("kernel32.dll", EntryPoint = "LoadLibraryExW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibraryEx(string fileName, IntPtr file, uint flags);
        [DllImport("kernel32.dll", EntryPoint = "LoadLibraryW", ExactSpelling = true, CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string fileName);
        [DllImport("kernel32.dll", EntryPoint = "FreeLibrary", ExactSpelling = true)]
        private static extern bool FreeLibrary(IntPtr module);

        internal static bool Available { get { return available; } }
        internal static string LoadError { get { return loadError; } }
        internal static string LoadedPath { get { return loadedPath; } }

        private static T Bind<T>(IntPtr handle, string name) where T : class
        {
            IntPtr address = GetProcAddress(handle, name);
            if (address == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(address, typeof(T));
        }

        [DllImport("kernel32.dll", EntryPoint = "GetProcAddress", ExactSpelling = true, CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);

        private static void BindAll(IntPtr handle)
        {
            initLibrary = Bind<InitLibraryDelegate>(handle, "FPDF_InitLibrary");
            destroyLibrary = Bind<DestroyLibraryDelegate>(handle, "FPDF_DestroyLibrary");
            loadDocument = Bind<LoadDocumentDelegate>(handle, "FPDF_LoadDocument");
            getPageCount = Bind<GetPageCountDelegate>(handle, "FPDF_GetPageCount");
            loadPage = Bind<LoadPageDelegate>(handle, "FPDF_LoadPage");
            getPageWidth = Bind<GetPageWidthDelegate>(handle, "FPDF_GetPageWidthF");
            getPageHeight = Bind<GetPageHeightDelegate>(handle, "FPDF_GetPageHeightF");
            bitmapCreateEx = Bind<BitmapCreateExDelegate>(handle, "FPDFBitmap_CreateEx");
            bitmapFillRect = Bind<BitmapFillRectDelegate>(handle, "FPDFBitmap_FillRect");
            renderPageBitmap = Bind<RenderPageBitmapDelegate>(handle, "FPDF_RenderPageBitmap");
            bitmapDestroy = Bind<BitmapDestroyDelegate>(handle, "FPDFBitmap_Destroy");
            closePage = Bind<ClosePageDelegate>(handle, "FPDF_ClosePage");
            closeDocument = Bind<CloseDocumentDelegate>(handle, "FPDF_CloseDocument");
            getLastError = Bind<GetLastErrorDelegate>(handle, "FPDF_GetLastError");
        }

        private static void ClearDelegates()
        {
            initLibrary = null;
            destroyLibrary = null;
            loadDocument = null;
            getPageCount = null;
            loadPage = null;
            getPageWidth = null;
            getPageHeight = null;
            bitmapCreateEx = null;
            bitmapFillRect = null;
            renderPageBitmap = null;
            bitmapDestroy = null;
            closePage = null;
            closeDocument = null;
            getLastError = null;
        }

        private static void AddCandidate(List<string> paths, string path)
        {
            try
            {
                path = Path.GetFullPath(path);
                for (int i = 0; i < paths.Count; i++)
                    if (string.Equals(paths[i], path, StringComparison.OrdinalIgnoreCase)) return;
                paths.Add(path);
            }
            catch (Exception) { }
        }

        /// <summary>
        /// La ruta canonica es Mods/Assets/Books/pdfium.dll. Las alternativas
        /// cubren gestores que despliegan los DLL sueltos directamente en Mods.
        /// </summary>
        private static List<string> GetCandidatePaths(string assetsFolder)
        {
            List<string> paths = new List<string>();
            if (string.IsNullOrEmpty(assetsFolder)) return paths;
            AddCandidate(paths, Path.Combine(assetsFolder, LibName));
            try
            {
                DirectoryInfo assetsDirectory = new DirectoryInfo(assetsFolder);
                DirectoryInfo assetsParent = assetsDirectory.Parent;
                if (assetsParent != null)
                {
                    AddCandidate(paths, Path.Combine(assetsParent.FullName, LibName));
                    DirectoryInfo modsDirectory = assetsParent.Parent;
                    if (modsDirectory != null)
                    {
                        AddCandidate(paths, Path.Combine(modsDirectory.FullName, LibName));
                        AddCandidate(paths, Path.Combine(Path.Combine(modsDirectory.FullName, "Books"), LibName));
                        AddCandidate(paths, Path.Combine(Path.Combine(modsDirectory.FullName, "Assets"),
                            Path.Combine("Books", LibName)));
                    }
                }
            }
            catch (Exception) { }
            return paths;
        }

        private static IntPtr LoadNativeLibrary(string path, out int win32Error)
        {
            // ALTERED_SEARCH_PATH permite resolver dependencias junto al DLL
            // sin modificar globalmente la ruta de busqueda de Windows.
            IntPtr handle = LoadLibraryEx(path, IntPtr.Zero, LoadWithAlteredSearchPath);
            win32Error = Marshal.GetLastWin32Error();
            if (handle != IntPtr.Zero) return handle;

            // Compatibilidad con Wine/Proton builds que no aceptan la bandera.
            handle = LoadLibrary(path);
            win32Error = Marshal.GetLastWin32Error();
            return handle;
        }

        /// <summary>
        /// Carga pdfium.dll desde Assets y, si el gestor lo coloco en otra
        /// carpeta, prueba las rutas equivalentes antes de informar del error.
        /// </summary>
        internal static bool Init(string assetsFolder)
        {
            if (initialized) return available;
            loadError = string.Empty;
            loadedPath = string.Empty;
            available = false;

            if (IntPtr.Size != 8)
            {
                loadError = "My Summer Car debe ejecutarse en 64 bits (pdfium.dll incluida es x64).";
                initialized = true;
                return false;
            }

            List<string> candidates = GetCandidatePaths(assetsFolder);
            if (candidates.Count == 0)
            {
                loadError = "No se encontro la carpeta Assets del mod (ruta: " + assetsFolder + ").";
                initialized = true;
                return false;
            }

            List<string> attempts = new List<string>();
            for (int i = 0; i < candidates.Count; i++)
            {
                string path = candidates[i];
                if (!File.Exists(path))
                {
                    attempts.Add(path + " [no encontrado]");
                    continue;
                }

                IntPtr handle = IntPtr.Zero;
                bool initCalled = false;
                try
                {
                    if (handle == IntPtr.Zero)
                    {
                        int win32Error;
                        handle = LoadNativeLibrary(path, out win32Error);
                        if (handle == IntPtr.Zero)
                        {
                            attempts.Add(path + " [error Win32 " + win32Error + "]");
                            continue;
                        }
                    }

                    BindAll(handle);
                    initCalled = true;
                    initLibrary();
                    nativeHandle = handle;
                    loadedPath = path;
                    available = true;
                    initialized = true;
                    return true;
                }
                catch (Exception e)
                {
                    attempts.Add(path + " [" + e.GetType().Name + ": " + e.Message + "]");
                    if (initCalled && destroyLibrary != null)
                    {
                        try { destroyLibrary(); } catch (Exception) { }
                    }
                    if (handle != IntPtr.Zero)
                    {
                        try { FreeLibrary(handle); } catch (Exception) { }
                    }
                    nativeHandle = IntPtr.Zero;
                    ClearDelegates();
                }
            }

            string details = string.Join(" | ", attempts.ToArray());
            loadError = "No se pudo cargar PDFium x64. Rutas/errores: " + details +
                ". En Proton/Amethyst revisa la ruta y las dependencias de pdfium.dll.";
            initialized = true;
            return false;
        }

        internal static void Shutdown()
        {
            if (available && destroyLibrary != null)
            {
                try { destroyLibrary(); } catch (Exception) { }
            }
            available = false;
            initialized = false;
            loadedPath = string.Empty;
            ClearDelegates();
            if (nativeHandle != IntPtr.Zero)
            {
                try { FreeLibrary(nativeHandle); } catch (Exception) { }
                nativeHandle = IntPtr.Zero;
            }
        }

        private static IntPtr AllocUtf8(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes((text ?? string.Empty) + "\0");
            IntPtr pointer = Marshal.AllocHGlobal(bytes.Length);
            Marshal.Copy(bytes, 0, pointer, bytes.Length);
            return pointer;
        }

        private static int LastError()
        {
            return getLastError == null ? 0 : getLastError();
        }

        internal sealed class Document : IDisposable
        {
            private IntPtr handle = IntPtr.Zero;

            internal int PageCount { get; private set; }

            internal Document(string path)
            {
                if (!available || loadDocument == null)
                    throw new InvalidOperationException("PDFium no esta inicializado.");

                IntPtr pathUtf8 = AllocUtf8(path);
                try
                {
                    handle = loadDocument(pathUtf8, IntPtr.Zero);
                    if (handle == IntPtr.Zero)
                        throw new InvalidOperationException("PDFium no pudo abrir el PDF (codigo " + LastError() + ").");
                    PageCount = getPageCount(handle);
                    if (PageCount <= 0)
                        throw new InvalidOperationException("El PDF no tiene paginas legibles.");
                }
                catch
                {
                    if (handle != IntPtr.Zero && closeDocument != null) closeDocument(handle);
                    handle = IntPtr.Zero;
                    PageCount = 0;
                    throw;
                }
                finally
                {
                    Marshal.FreeHGlobal(pathUtf8);
                }
            }

            internal Texture2D RenderPage(int pageIndex, float baseHeightPx, float zoom)
            {
                if (handle == IntPtr.Zero) throw new ObjectDisposedException("PdfiumNative.Document");
                if (pageIndex < 0 || pageIndex >= PageCount) throw new ArgumentOutOfRangeException("pageIndex");

                IntPtr page = loadPage(handle, pageIndex);
                if (page == IntPtr.Zero)
                    throw new InvalidOperationException("No se pudo cargar la pagina " + (pageIndex + 1) + ".");

                IntPtr bitmap = IntPtr.Zero;
                GCHandle pin = default(GCHandle);
                try
                {
                    float wPt = getPageWidth(page);
                    float hPt = getPageHeight(page);
                    if (wPt <= 0f || hPt <= 0f) throw new InvalidOperationException("Tamano de pagina invalido.");

                    float scale = (baseHeightPx / hPt) * zoom;
                    int width = Mathf.Clamp(Mathf.RoundToInt(wPt * scale), MinDimension, MaxDimension);
                    int height = Mathf.Clamp(Mathf.RoundToInt(hPt * scale), MinDimension, MaxDimension);
                    int stride = width * 4;
                    byte[] topDown = new byte[stride * height];

                    pin = GCHandle.Alloc(topDown, GCHandleType.Pinned);
                    // FPDFBitmap_BGRA + FPDF_REVERSE_BYTE_ORDER = bytes RGBA (TextureFormat.RGBA32).
                    bitmap = bitmapCreateEx(width, height, FPDFBitmap_BGRA, pin.AddrOfPinnedObject(), stride);
                    if (bitmap == IntPtr.Zero)
                        throw new InvalidOperationException("PDFium no pudo crear el bitmap de la pagina.");

                    bitmapFillRect(bitmap, 0, 0, width, height, 0xFFFFFFFF);
                    renderPageBitmap(bitmap, page, 0, 0, width, height, 0, FPDF_ANNOT | FPDF_REVERSE_BYTE_ORDER);

                    // PDFium devuelve las filas de arriba abajo; Unity espera de abajo arriba.
                    byte[] bottomUp = new byte[topDown.Length];
                    for (int y = 0; y < height; y++)
                        Array.Copy(topDown, y * stride, bottomUp, (height - 1 - y) * stride, stride);

                    Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    tex.LoadRawTextureData(bottomUp);
                    tex.Apply(false, false);
                    return tex;
                }
                finally
                {
                    if (bitmap != IntPtr.Zero && bitmapDestroy != null) bitmapDestroy(bitmap);
                    if (pin.IsAllocated) pin.Free();
                    if (page != IntPtr.Zero && closePage != null) closePage(page);
                }
            }

            public void Dispose()
            {
                if (handle != IntPtr.Zero && closeDocument != null) closeDocument(handle);
                handle = IntPtr.Zero;
                PageCount = 0;
            }
        }
    }
}
