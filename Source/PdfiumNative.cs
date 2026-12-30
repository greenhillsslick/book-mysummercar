using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Enlace P/Invoke a PDFium (pdfium.dll x64) para renderizar paginas de PDF
    /// como texturas de Unity dentro del juego, sin abrir ningun visor externo.
    /// </summary>
    internal static class PdfiumNative
    {
        private const string LibName = "pdfium.dll";
        private const int FPDFBitmap_BGRA = 4;
        private const int FPDF_ANNOT = 0x01;
        private const int FPDF_REVERSE_BYTE_ORDER = 0x10;
        private const int MinDimension = 64;
        private const int MaxDimension = 2800;

        private static bool initialized;
        private static bool available;
        private static string loadError = string.Empty;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpLibFileName);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_InitLibrary();

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_DestroyLibrary();

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr FPDF_LoadDocument(byte[] pathUtf8, byte[] password);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int FPDF_GetPageCount(IntPtr document);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr FPDF_LoadPage(IntPtr document, int pageIndex);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern float FPDF_GetPageWidthF(IntPtr page);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern float FPDF_GetPageHeightF(IntPtr page);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr FPDFBitmap_CreateEx(int width, int height, int format, IntPtr firstScan, int stride);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDFBitmap_FillRect(IntPtr bitmap, int left, int top, int width, int height, uint color);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_RenderPageBitmap(IntPtr bitmap, IntPtr page, int startX, int startY, int sizeX, int sizeY, int rotate, int flags);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDFBitmap_Destroy(IntPtr bitmap);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_ClosePage(IntPtr page);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void FPDF_CloseDocument(IntPtr document);

        [DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int FPDF_GetLastError();

        internal static bool Available { get { return available; } }
        internal static string LoadError { get { return loadError; } }

        /// <summary>
        /// Carga pdfium.dll desde la carpeta Assets del mod (resuelve rutas con acentos).
        /// </summary>
        internal static bool Init(string assetsFolder)
        {
            if (initialized) return available;
            initialized = true;

            if (IntPtr.Size != 8)
            {
                loadError = "My Summer Car debe ejecutarse en 64 bits (pdfium.dll incluida es x64).";
                return false;
            }

            string fullPath = Path.Combine(assetsFolder, LibName);
            if (!File.Exists(fullPath))
            {
                loadError = "No se encontro " + fullPath;
                return false;
            }

            IntPtr handle = LoadLibrary(fullPath);
            if (handle == IntPtr.Zero)
            {
                loadError = "No se pudo cargar pdfium.dll (error Win32 " + Marshal.GetLastWin32Error() + ").";
                return false;
            }

            try
            {
                FPDF_InitLibrary();
                available = true;
            }
            catch (Exception e)
            {
                loadError = "Error al inicializar PDFium: " + e.Message;
            }
            return available;
        }

        internal static void Shutdown()
        {
            if (available)
            {
                try { FPDF_DestroyLibrary(); } catch (Exception) { }
            }
            available = false;
            initialized = false;
        }

        internal sealed class Document : IDisposable
        {
            private IntPtr handle = IntPtr.Zero;

            internal int PageCount { get; private set; }

            internal Document(string path)
            {
                byte[] utf8 = Encoding.UTF8.GetBytes(path + "\0");
                handle = FPDF_LoadDocument(utf8, null);
                if (handle == IntPtr.Zero)
                    throw new InvalidOperationException("PDFium no pudo abrir el PDF (codigo " + FPDF_GetLastError() + ").");
                PageCount = FPDF_GetPageCount(handle);
                if (PageCount <= 0)
                {
                    FPDF_CloseDocument(handle);
                    handle = IntPtr.Zero;
                    throw new InvalidOperationException("El PDF no tiene paginas legibles.");
                }
            }

            internal Texture2D RenderPage(int pageIndex, float baseHeightPx, float zoom)
            {
                if (handle == IntPtr.Zero) throw new ObjectDisposedException("PdfiumNative.Document");
                if (pageIndex < 0 || pageIndex >= PageCount) throw new ArgumentOutOfRangeException("pageIndex");

                IntPtr page = FPDF_LoadPage(handle, pageIndex);
                if (page == IntPtr.Zero)
                    throw new InvalidOperationException("No se pudo cargar la pagina " + (pageIndex + 1) + ".");

                IntPtr bitmap = IntPtr.Zero;
                GCHandle pin = default(GCHandle);
                try
                {
                    float wPt = FPDF_GetPageWidthF(page);
                    float hPt = FPDF_GetPageHeightF(page);
                    if (wPt <= 0f || hPt <= 0f) throw new InvalidOperationException("Tamano de pagina invalido.");

                    float scale = (baseHeightPx / hPt) * zoom;
                    int width = Mathf.Clamp(Mathf.RoundToInt(wPt * scale), MinDimension, MaxDimension);
                    int height = Mathf.Clamp(Mathf.RoundToInt(hPt * scale), MinDimension, MaxDimension);
                    int stride = width * 4;
                    byte[] topDown = new byte[stride * height];

                    pin = GCHandle.Alloc(topDown, GCHandleType.Pinned);
                    // FPDFBitmap_BGRA + FPDF_REVERSE_BYTE_ORDER = bytes RGBA (TextureFormat.RGBA32).
                    bitmap = FPDFBitmap_CreateEx(width, height, FPDFBitmap_BGRA, pin.AddrOfPinnedObject(), stride);
                    if (bitmap == IntPtr.Zero)
                        throw new InvalidOperationException("PDFium no pudo crear el bitmap de la pagina.");

                    FPDFBitmap_FillRect(bitmap, 0, 0, width, height, 0xFFFFFFFF);
                    FPDF_RenderPageBitmap(bitmap, page, 0, 0, width, height, 0, FPDF_ANNOT | FPDF_REVERSE_BYTE_ORDER);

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
                    if (bitmap != IntPtr.Zero) FPDFBitmap_Destroy(bitmap);
                    if (pin.IsAllocated) pin.Free();
                    FPDF_ClosePage(page);
                }
            }

            public void Dispose()
            {
                if (handle != IntPtr.Zero)
                {
                    FPDF_CloseDocument(handle);
                    handle = IntPtr.Zero;
                }
                PageCount = 0;
            }
        }
    }
}
