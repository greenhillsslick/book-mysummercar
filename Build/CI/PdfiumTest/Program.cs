using System;
using System.IO;
using Books;
using UnityEngine;

internal static class Program
{
    private const string SamplePdfBase64 =
        "JVBERi0xLjQKMSAwIG9iago8PCAvVHlwZSAvQ2F0YWxvZyAvUGFnZXMgMiAwIFIgPj4KZW5kb2JqCjIgMCBvYmoKPDwgL1R5cGUgL1BhZ2VzIC9LaWRzIFszIDAgUl0gL0NvdW50IDEgPj4KZW5kb2JqCjMgMCBvYmoKPDwgL1R5cGUgL1BhZ2UgL1BhcmVudCAyIDAgUiAvTWVkaWFCb3ggWzAgMCA2MTIgNzkyXSAvUmVzb3VyY2VzIDw8ID4+ID4+CmVuZG9iagp4cmVmCjAgNAowMDAwMDAwMDAwIDY1NTM1IGYgCjAwMDAwMDAwMDkgMDAwMDAgbiAKMDAwMDAwMDA1OCAwMDAwMCBuIAowMDAwMDAwMTE1IDAwMDAwIG4gCnRyYWlsZXIKPDwgL1NpemUgNCAvUm9vdCAxIDAgUiA+PgpzdGFydHhyZWYKMjAzCiUlRU9GCg==";

    private static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2)
        {
            Console.Error.WriteLine("Usage: PdfiumTest <assets-folder> [pdf]");
            return 2;
        }

        bool deletePdf = args.Length == 1;
        string pdf = deletePdf
            ? Path.Combine(Path.GetTempPath(), "books-pdfium-test.pdf")
            : args[1];
        if (deletePdf) File.WriteAllBytes(pdf, Convert.FromBase64String(SamplePdfBase64));
        try
        {
            if (!PdfiumNative.Init(args[0]))
            {
                Console.Error.WriteLine(PdfiumNative.LoadError);
                return 1;
            }
            Console.WriteLine("PDFIUM_INIT_OK=" + PdfiumNative.LoadedPath);
            using (PdfiumNative.Document document = new PdfiumNative.Document(pdf))
            {
                Console.WriteLine("PDFIUM_PAGES=" + document.PageCount);
                Texture2D texture = document.RenderPage(0, 256f, 1f);
                if (texture == null) throw new Exception("RenderPage devolvio null");
                Console.WriteLine("PDFIUM_RENDER_OK");
            }
            PdfiumNative.Shutdown();
            return 0;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 3;
        }
        finally
        {
            if (deletePdf) { try { File.Delete(pdf); } catch { } }
        }
    }
}
