#include <windows.h>
#include <cstdio>
#include <string>
#include <vector>

typedef void (*InitLibraryFn)();
typedef void (*DestroyLibraryFn)();
typedef void* (*LoadDocumentFn)(const char*, const char*);
typedef int (*GetPageCountFn)(void*);
typedef void* (*LoadPageFn)(void*, int);
typedef float (*GetPageWidthFn)(void*);
typedef float (*GetPageHeightFn)(void*);
typedef void* (*BitmapCreateExFn)(int, int, int, void*, int);
typedef int (*BitmapFillRectFn)(void*, int, int, int, int, unsigned int);
typedef void (*RenderPageBitmapFn)(void*, void*, int, int, int, int, int, int);
typedef void (*BitmapDestroyFn)(void*);
typedef void (*ClosePageFn)(void*);
typedef void (*CloseDocumentFn)(void*);

static std::wstring Utf8ToWide(const char* text)
{
    int count = MultiByteToWideChar(CP_UTF8, 0, text, -1, NULL, 0);
    if (count <= 0) return std::wstring();
    std::wstring result(count, L'\0');
    MultiByteToWideChar(CP_UTF8, 0, text, -1, &result[0], count);
    return result;
}

template <typename T>
static T Export(HMODULE library, const char* name)
{
    FARPROC address = GetProcAddress(library, name);
    if (!address) throw std::string("No se encontro ") + name;
    return reinterpret_cast<T>(address);
}

int main(int argc, char** argv)
{
    if (argc != 3)
    {
        std::fprintf(stderr, "Usage: pdfium-wine-test <assets-windows-path> <pdf-windows-path>\n");
        return 2;
    }

    HMODULE library = NULL;
    try
    {
        std::wstring libraryPath = Utf8ToWide(argv[1]) + L"\\pdfium.dll";
        library = LoadLibraryExW(libraryPath.c_str(), NULL, LOAD_WITH_ALTERED_SEARCH_PATH);
        if (!library)
        {
            DWORD firstError = GetLastError();
            library = LoadLibraryW(libraryPath.c_str());
            if (!library)
            {
                std::fprintf(stderr, "LoadLibraryExW=%lu LoadLibraryW=%lu path=%ls\n",
                    (unsigned long)firstError, (unsigned long)GetLastError(), libraryPath.c_str());
                return 3;
            }
        }

        InitLibraryFn init = Export<InitLibraryFn>(library, "FPDF_InitLibrary");
        DestroyLibraryFn destroy = Export<DestroyLibraryFn>(library, "FPDF_DestroyLibrary");
        LoadDocumentFn loadDocument = Export<LoadDocumentFn>(library, "FPDF_LoadDocument");
        GetPageCountFn getPageCount = Export<GetPageCountFn>(library, "FPDF_GetPageCount");
        LoadPageFn loadPage = Export<LoadPageFn>(library, "FPDF_LoadPage");
        GetPageWidthFn getPageWidth = Export<GetPageWidthFn>(library, "FPDF_GetPageWidthF");
        GetPageHeightFn getPageHeight = Export<GetPageHeightFn>(library, "FPDF_GetPageHeightF");
        BitmapCreateExFn createBitmap = Export<BitmapCreateExFn>(library, "FPDFBitmap_CreateEx");
        BitmapFillRectFn fillRect = Export<BitmapFillRectFn>(library, "FPDFBitmap_FillRect");
        RenderPageBitmapFn render = Export<RenderPageBitmapFn>(library, "FPDF_RenderPageBitmap");
        BitmapDestroyFn destroyBitmap = Export<BitmapDestroyFn>(library, "FPDFBitmap_Destroy");
        ClosePageFn closePage = Export<ClosePageFn>(library, "FPDF_ClosePage");
        CloseDocumentFn closeDocument = Export<CloseDocumentFn>(library, "FPDF_CloseDocument");

        init();
        void* document = loadDocument(argv[2], NULL);
        if (!document) throw std::string("FPDF_LoadDocument fallo");
        int pages = getPageCount(document);
        if (pages <= 0) throw std::string("PDF sin paginas");
        void* page = loadPage(document, 0);
        if (!page) throw std::string("FPDF_LoadPage fallo");

        float pageWidth = getPageWidth(page);
        float pageHeight = getPageHeight(page);
        int width = (int)(pageWidth * (256.0f / pageHeight));
        int height = 256;
        if (width < 1) width = 1;
        std::vector<unsigned char> pixels((size_t)width * height * 4, 0);
        void* bitmap = createBitmap(width, height, 4, pixels.data(), width * 4);
        if (!bitmap) throw std::string("FPDFBitmap_CreateEx fallo");
        fillRect(bitmap, 0, 0, width, height, 0xFFFFFFFF);
        render(bitmap, page, 0, 0, width, height, 0, 0x01 | 0x10);
        destroyBitmap(bitmap);
        closePage(page);
        closeDocument(document);
        destroy();
        FreeLibrary(library);
        std::printf("WINE_PDFIUM_OK pages=%d width=%d height=%d\n", pages, width, height);
        return 0;
    }
    catch (const std::string& error)
    {
        std::fprintf(stderr, "WINE_PDFIUM_ERROR=%s\n", error.c_str());
        if (library) FreeLibrary(library);
        return 4;
    }
    catch (...)
    {
        std::fprintf(stderr, "WINE_PDFIUM_ERROR=excepcion desconocida\n");
        if (library) FreeLibrary(library);
        return 5;
    }
}
