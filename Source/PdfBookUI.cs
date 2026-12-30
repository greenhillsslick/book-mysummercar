using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Interfaz IMGUI 100 % dentro del juego: selector de PDF para escribir un libro
    /// en blanco y lector de paginas renderizadas con PDFium.
    /// </summary>
    internal static class PdfBookUI
    {
        private enum UiMode { None, FilePicker, Reader }

        private static UiMode mode = UiMode.None;
        private static BookBehaviour activeBook;
        private static bool modalActive;
        private static float savedTimeScale = 1f;
        private static bool savedInMenu;
        private static bool savedCursorLock;
        private static FsmBool playerInMenu;

        // Lector
        private static PdfiumNative.Document currentDoc;
        private static readonly float[] ZoomLevels = new float[] { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f };
        private const float BasePageHeight = 1050f;
        private static int zoomIndex = 2;
        private static int pageIndex;
        private static Vector2 readerScroll = Vector2.zero;
        private static readonly Dictionary<string, Texture2D> pageCache = new Dictionary<string, Texture2D>();

        // Selector de archivos
        private static string currentDir = string.Empty;
        private static string pathInput = string.Empty;
        private static string[] dirEntries = new string[0];
        private static string[] fileEntries = new string[0];
        private static string selectedFile = string.Empty;
        private static string pickerError = string.Empty;
        private static Vector2 pickerScroll = Vector2.zero;

        // Selector nativo de Windows (opcional, en hilo STA)
        private static volatile bool winDialogDone;
        private static volatile string winDialogResult;
        private static volatile string winDialogError;
        private static bool winDialogRunning;

        // Aviso flotante
        private static string toastText = string.Empty;
        private static float toastTimer;

        // Estilos IMGUI
        private static GUIStyle panelStyle;
        private static GUIStyle btnStyle;
        private static GUIStyle labelStyle;
        private static GUIStyle titleStyle;
        private static GUIStyle smallStyle;
        private static GUIStyle fieldStyle;
        private static GUIStyle errorStyle;
        private static GUIStyle overlayStyle;

        internal static bool IsOpen { get { return mode != UiMode.None; } }

        internal static void ShowToast(string message, float seconds)
        {
            toastText = message ?? string.Empty;
            toastTimer = seconds;
        }

        internal static void OpenForBook(BookBehaviour book)
        {
            if (book == null) return;
            activeBook = book;
            if (book.IsWritten) OpenReader(book);
            else OpenPicker();
        }

        internal static void Close()
        {
            ReleaseDocument();
            ExitModal();
            mode = UiMode.None;
            activeBook = null;
            selectedFile = string.Empty;
            pickerError = string.Empty;
        }

        private static void EnterModal()
        {
            if (modalActive) return;
            modalActive = true;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            try
            {
                playerInMenu = PlayMakerGlobals.Instance.Variables.FindFsmBool("PlayerInMenu");
                if (playerInMenu != null)
                {
                    savedInMenu = playerInMenu.Value;
                    playerInMenu.Value = true;
                }
            }
            catch (Exception) { playerInMenu = null; }
            savedCursorLock = Cursor.lockState == CursorLockMode.Locked;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        private static void ExitModal()
        {
            if (!modalActive) return;
            modalActive = false;
            Time.timeScale = savedTimeScale;
            try
            {
                if (playerInMenu != null) playerInMenu.Value = savedInMenu;
            }
            catch (Exception) { }
            if (savedCursorLock) Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // --------------------------- Lector de PDF ---------------------------

        private static void OpenReader(BookBehaviour book)
        {
            if (!PdfiumNative.Available)
            {
                ShowToast("No se puede leer el PDF: " + PdfiumNative.LoadError, 7f);
                return;
            }
            try
            {
                ReleaseDocument();
                currentDoc = new PdfiumNative.Document(book.GetPdfFullPath());
                pageIndex = 0;
                zoomIndex = 2;
                readerScroll = Vector2.zero;
                ClearPageCache();
                EnterModal();
                mode = UiMode.Reader;
            }
            catch (Exception e)
            {
                ReleaseDocument();
                ModConsole.Error("[Books] " + e.Message);
                ShowToast("No se pudo abrir el PDF: " + e.Message, 7f);
            }
        }

        private static void ReleaseDocument()
        {
            if (currentDoc != null)
            {
                currentDoc.Dispose();
                currentDoc = null;
            }
            ClearPageCache();
        }

        private static void ClearPageCache()
        {
            List<string> keys = new List<string>(pageCache.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                Texture2D tex = pageCache[keys[i]];
                if (tex != null) UnityEngine.Object.Destroy(tex);
            }
            pageCache.Clear();
        }

        private static Texture2D GetPageTexture(int index)
        {
            string key = index.ToString() + "@" + zoomIndex.ToString();
            Texture2D cached;
            if (pageCache.TryGetValue(key, out cached)) return cached;
            if (pageCache.Count >= 4) ClearPageCache();
            Texture2D tex = currentDoc.RenderPage(index, BasePageHeight, ZoomLevels[zoomIndex]);
            pageCache[key] = tex;
            return tex;
        }

        private static void PreviousPage()
        {
            if (pageIndex > 0)
            {
                pageIndex--;
                readerScroll = Vector2.zero;
            }
        }

        private static void NextPage()
        {
            if (currentDoc != null && pageIndex < currentDoc.PageCount - 1)
            {
                pageIndex++;
                readerScroll = Vector2.zero;
            }
        }

        private static void ZoomIn()
        {
            if (zoomIndex < ZoomLevels.Length - 1)
            {
                zoomIndex++;
                readerScroll = Vector2.zero;
            }
        }

        private static void ZoomOut()
        {
            if (zoomIndex > 0)
            {
                zoomIndex--;
                readerScroll = Vector2.zero;
            }
        }

        // ------------------------ Selector de PDF ----------------------------

        private static void OpenPicker()
        {
            if (string.IsNullOrEmpty(currentDir) || !Directory.Exists(currentDir))
            {
                currentDir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                if (string.IsNullOrEmpty(currentDir)) currentDir = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                if (string.IsNullOrEmpty(currentDir)) currentDir = Path.GetPathRoot(Environment.CurrentDirectory);
            }
            pathInput = currentDir;
            selectedFile = string.Empty;
            pickerError = string.Empty;
            pickerScroll = Vector2.zero;
            RefreshEntries();
            EnterModal();
            mode = UiMode.FilePicker;
        }

        private static void RefreshEntries()
        {
            try
            {
                if (!Directory.Exists(currentDir))
                {
                    dirEntries = new string[0];
                    fileEntries = new string[0];
                    pickerError = "La carpeta no existe.";
                    return;
                }
                List<string> dirs = new List<string>(Directory.GetDirectories(currentDir));
                dirs.Sort(StringComparer.OrdinalIgnoreCase);
                List<string> files = new List<string>(Directory.GetFiles(currentDir, "*.pdf"));
                files.Sort(StringComparer.OrdinalIgnoreCase);
                dirEntries = dirs.ToArray();
                fileEntries = files.ToArray();
                pickerError = string.Empty;
            }
            catch (Exception e)
            {
                dirEntries = new string[0];
                fileEntries = new string[0];
                pickerError = e.Message;
            }
        }

        private static void GoToPath(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return;
                path = path.Trim().Trim('"');
                if (File.Exists(path) && path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    selectedFile = Path.GetFullPath(path);
                    pickerError = string.Empty;
                    return;
                }
                if (Directory.Exists(path))
                {
                    currentDir = Path.GetFullPath(path);
                    pathInput = currentDir;
                    selectedFile = string.Empty;
                    pickerScroll = Vector2.zero;
                    RefreshEntries();
                    return;
                }
                pickerError = "Ruta no encontrada: " + path;
            }
            catch (Exception e)
            {
                pickerError = e.Message;
            }
        }

        private static void GoParent()
        {
            try
            {
                DirectoryInfo parent = Directory.GetParent(currentDir);
                if (parent != null) GoToPath(parent.FullName);
            }
            catch (Exception e) { pickerError = e.Message; }
        }

        private static void GoSpecial(string path)
        {
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) GoToPath(path);
        }

        private static void WriteBook(BookBehaviour book, string sourcePdf)
        {
            try
            {
                if (book == null) return;
                if (book.IsWritten)
                {
                    pickerError = "Este libro ya tiene un PDF asignado y no puede cambiarse.";
                    return;
                }
                if (!File.Exists(sourcePdf)) throw new FileNotFoundException("El archivo PDF ya no existe.");
                if (!sourcePdf.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Solo se pueden elegir archivos .pdf.");
                FileInfo info = new FileInfo(sourcePdf);
                if (info.Length > 100L * 1024L * 1024L)
                    throw new InvalidOperationException("El PDF supera el limite de 100 MB.");

                string destDir = BooksMod.GetBooksDataFolder();
                Directory.CreateDirectory(destDir);
                string destName = book.BookId + ".pdf";
                string dest = Path.Combine(destDir, destName);
                File.Copy(sourcePdf, dest, true);

                book.PdfFile = destName;
                book.Title = Path.GetFileNameWithoutExtension(sourcePdf);
                book.RefreshCover();
                BooksMod.SaveNow();

                ShowToast("Libro escrito: " + book.Title + ". Este libro ya solo podra leer este PDF.", 7f);
                OpenReader(book);
            }
            catch (Exception e)
            {
                pickerError = "No se pudo escribir el libro: " + e.Message;
                ModConsole.Error("[Books] " + e.Message);
            }
        }

        /// <summary>
        /// Abre el cuadro de dialogo nativo de Windows en un hilo STA mediante reflexion,
        /// para no exigir referencia en tiempo de compilacion a System.Windows.Forms.
        /// </summary>
        private static void StartWindowsPicker()
        {
            Type dlgType = Type.GetType("System.Windows.Forms.OpenFileDialog, System.Windows.Forms");
            Type resultType = Type.GetType("System.Windows.Forms.DialogResult, System.Windows.Forms");
            if (dlgType == null || resultType == null)
            {
                pickerError = "Selector nativo no disponible; usa la lista de archivos de arriba.";
                return;
            }
            if (winDialogRunning) return;
            winDialogRunning = true;
            winDialogDone = false;
            winDialogResult = null;
            winDialogError = null;
            string initialDir = currentDir;

            Thread thread = new Thread(delegate()
            {
                object dlg = null;
                try
                {
                    dlg = Activator.CreateInstance(dlgType);
                    dlgType.GetProperty("Title").SetValue(dlg, "Elegir PDF para escribir el libro", null);
                    dlgType.GetProperty("Filter").SetValue(dlg, "Documentos PDF (*.pdf)|*.pdf", null);
                    dlgType.GetProperty("CheckFileExists").SetValue(dlg, true, null);
                    if (Directory.Exists(initialDir))
                        dlgType.GetProperty("InitialDirectory").SetValue(dlg, initialDir, null);

                    object ok = Enum.Parse(resultType, "OK");
                    object res = dlgType.GetMethod("ShowDialog", Type.EmptyTypes).Invoke(dlg, null);
                    if (Equals(res, ok))
                        winDialogResult = (string)dlgType.GetProperty("FileName").GetValue(dlg, null);
                    else
                        winDialogResult = string.Empty;
                }
                catch (Exception e)
                {
                    winDialogError = e.Message;
                    winDialogResult = string.Empty;
                }
                finally
                {
                    IDisposable disp = dlg as IDisposable;
                    if (disp != null) disp.Dispose();
                    winDialogDone = true;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
        }

        private static void PollWindowsPicker()
        {
            if (!winDialogDone) return;
            string result = winDialogResult;
            string err = winDialogError;
            winDialogDone = false;
            winDialogRunning = false;
            if (!string.IsNullOrEmpty(err))
            {
                pickerError = "Selector de Windows no disponible: " + err;
                return;
            }
            if (!string.IsNullOrEmpty(result))
            {
                try
                {
                    currentDir = Path.GetDirectoryName(result);
                    pathInput = currentDir;
                    RefreshEntries();
                }
                catch (Exception) { }
                WriteBook(activeBook, result);
            }
        }

        // ------------------------------ OnGUI -------------------------------

        internal static void OnGUI()
        {
            EnsureStyles();
            DrawToast();
            if (mode == UiMode.Reader) DrawReader();
            else if (mode == UiMode.FilePicker) DrawFilePicker();
        }

        private static void DrawToast()
        {
            if (toastTimer <= 0f || string.IsNullOrEmpty(toastText)) return;
            toastTimer -= Time.unscaledDeltaTime;
            float w = Mathf.Min(720f, Screen.width - 40f);
            GUILayout.BeginArea(new Rect((Screen.width - w) * 0.5f, 16f, w, 52f), panelStyle);
            GUILayout.Label(toastText, labelStyle);
            GUILayout.EndArea();
        }

        private static void DrawReader()
        {
            if (currentDoc == null || activeBook == null)
            {
                Close();
                return;
            }

            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), string.Empty, overlayStyle);
            HandleReaderKeys();

            GUILayout.BeginArea(new Rect(20f, 14f, Screen.width - 40f, 44f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("LIBRO: " + activeBook.Title, titleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("Pagina " + (pageIndex + 1) + " / " + currentDoc.PageCount, labelStyle, GUILayout.Width(140f));
            if (GUILayout.Button("Cerrar (Esc)", btnStyle, GUILayout.Width(130f))) Close();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            Rect viewArea = new Rect(24f, 66f, Screen.width - 48f, Mathf.Max(120f, Screen.height - 134f));
            Texture2D pageTex = GetPageTexture(pageIndex);
            float drawW = Mathf.Max(120f, viewArea.width - 24f);
            float drawH = Mathf.Max(120f, viewArea.height - 16f);
            float aspect = (float)pageTex.width / (float)pageTex.height;
            if (drawW / drawH > aspect) drawW = drawH * aspect;
            else drawH = drawW / aspect;
            float ox = Mathf.Max(0f, (viewArea.width - drawW) * 0.5f);
            Rect content = new Rect(0f, 0f, viewArea.width, Mathf.Max(viewArea.height, drawH + 16f));
            readerScroll = GUI.BeginScrollView(viewArea, readerScroll, content);
            GUI.DrawTexture(new Rect(ox, 8f, drawW, drawH), pageTex);
            GUI.EndScrollView();

            GUILayout.BeginArea(new Rect(24f, Screen.height - 58f, Screen.width - 48f, 48f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("<< Anterior", btnStyle, GUILayout.Width(130f))) PreviousPage();
            if (GUILayout.Button("Siguiente >>", btnStyle, GUILayout.Width(130f))) NextPage();
            GUILayout.Space(10f);
            if (GUILayout.Button("-", btnStyle, GUILayout.Width(38f))) ZoomOut();
            GUILayout.Label(Mathf.RoundToInt(ZoomLevels[zoomIndex] * 100f) + "%", labelStyle, GUILayout.Width(62f));
            if (GUILayout.Button("+", btnStyle, GUILayout.Width(38f))) ZoomIn();
            if (GUILayout.Button("Ajustar", btnStyle, GUILayout.Width(90f))) { zoomIndex = 2; readerScroll = Vector2.zero; }
            GUILayout.FlexibleSpace();
            GUILayout.Label("Flechas: pagina | Ctrl+Rueda: zoom | Esc: cerrar", smallStyle);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static void HandleReaderKeys()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Escape) { Close(); e.Use(); return; }
                if (e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.A) { PreviousPage(); e.Use(); return; }
                if (e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.D) { NextPage(); e.Use(); return; }
                if (e.keyCode == KeyCode.Home) { pageIndex = 0; readerScroll = Vector2.zero; e.Use(); return; }
                if (e.keyCode == KeyCode.End) { pageIndex = currentDoc.PageCount - 1; readerScroll = Vector2.zero; e.Use(); return; }
                if (e.keyCode == KeyCode.Equals || e.keyCode == KeyCode.KeypadPlus) { ZoomIn(); e.Use(); return; }
                if (e.keyCode == KeyCode.Minus || e.keyCode == KeyCode.KeypadMinus) { ZoomOut(); e.Use(); return; }
            }
            if (e.type == EventType.ScrollWheel && e.control)
            {
                if (e.delta.y < 0f) ZoomIn(); else ZoomOut();
                e.Use();
            }
        }

        private static void DrawFilePicker()
        {
            PollWindowsPicker();
            HandlePickerKeys();

            float w = Mathf.Min(780f, Screen.width - 40f);
            float h = Mathf.Min(640f, Screen.height - 40f);
            Rect r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            GUI.Box(new Rect(0f, 0f, Screen.width, Screen.height), string.Empty, overlayStyle);

            GUILayout.BeginArea(r, panelStyle);
            GUILayout.Label("ESCRIBIR LIBRO - Selecciona un PDF", titleStyle);
            GUILayout.Label("Una vez elegido, este libro quedara fijado a ese PDF de forma permanente.", smallStyle);
            GUILayout.Space(8f);

            GUILayout.BeginHorizontal();
            pathInput = GUILayout.TextField(pathInput, fieldStyle);
            if (GUILayout.Button("Ir", btnStyle, GUILayout.Width(60f))) GoToPath(pathInput);
            GUILayout.EndHorizontal();
            GUILayout.Space(5f);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("..", btnStyle, GUILayout.Width(44f))) GoParent();
            if (GUILayout.Button("Documentos", btnStyle, GUILayout.Width(110f)))
                GoSpecial(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
            if (GUILayout.Button("Escritorio", btnStyle, GUILayout.Width(100f)))
                GoSpecial(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
            string downloads = Path.Combine(Environment.GetEnvironmentVariable("USERPROFILE") ?? string.Empty, "Downloads");
            if (GUILayout.Button("Descargas", btnStyle, GUILayout.Width(100f))) GoSpecial(downloads);
            GUILayout.FlexibleSpace();
            foreach (string drive in Environment.GetLogicalDrives())
            {
                if (GUILayout.Button(drive.TrimEnd('\\', '/'), btnStyle, GUILayout.Width(48f)))
                    GoSpecial(drive);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            float listHeight = Mathf.Max(120f, h - 252f);
            pickerScroll = GUILayout.BeginScrollView(pickerScroll, false, false, GUILayout.Height(listHeight));
            for (int i = 0; i < dirEntries.Length; i++)
            {
                if (GUILayout.Button("[CARPETA]  " + Path.GetFileName(dirEntries[i]), btnStyle, GUILayout.Height(24f)))
                    GoToPath(dirEntries[i]);
            }
            for (int i = 0; i < fileEntries.Length; i++)
            {
                if (GUILayout.Button("[PDF]  " + Path.GetFileName(fileEntries[i]), btnStyle, GUILayout.Height(24f)))
                {
                    selectedFile = fileEntries[i];
                    pickerError = string.Empty;
                }
            }
            if (dirEntries.Length == 0 && fileEntries.Length == 0)
                GUILayout.Label("No hay carpetas ni PDF en esta ubicacion.", smallStyle);
            GUILayout.EndScrollView();
            GUILayout.Space(6f);

            if (!string.IsNullOrEmpty(selectedFile))
            {
                GUILayout.BeginHorizontal(panelStyle);
                GUILayout.Label("Elegido: " + Path.GetFileName(selectedFile), labelStyle);
                if (GUILayout.Button("Escribir libro", btnStyle, GUILayout.Width(140f)))
                    WriteBook(activeBook, selectedFile);
                if (GUILayout.Button("Deseleccionar", btnStyle, GUILayout.Width(125f)))
                    selectedFile = string.Empty;
                GUILayout.EndHorizontal();
            }

            if (!string.IsNullOrEmpty(pickerError))
                GUILayout.Label(pickerError, errorStyle);

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Selector de Windows", btnStyle, GUILayout.Width(180f)))
                StartWindowsPicker();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Cancelar (Esc)", btnStyle, GUILayout.Width(140f)))
                Close();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static void HandlePickerKeys()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (!string.IsNullOrEmpty(selectedFile)) selectedFile = string.Empty;
                else Close();
                e.Use();
            }
        }

        // ------------------------------ Estilos -----------------------------

        private static Texture2D MakeSolidTexture(Color color)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply(false, false);
            return tex;
        }

        private static GUIStyle StyleFrom(GUIStyle baseStyle, Color bg, Color fg, int fontSize)
        {
            GUIStyle s = new GUIStyle(baseStyle);
            s.normal.background = MakeSolidTexture(bg);
            s.normal.textColor = fg;
            s.hover.background = MakeSolidTexture(new Color(bg.r + 0.08f, bg.g + 0.08f, bg.b + 0.08f, bg.a));
            s.hover.textColor = Color.white;
            s.active.background = MakeSolidTexture(new Color(bg.r * 0.8f, bg.g * 0.8f, bg.b * 0.8f, bg.a));
            s.active.textColor = Color.white;
            s.fontSize = fontSize;
            s.alignment = TextAnchor.MiddleLeft;
            s.padding = new RectOffset(8, 8, 5, 5);
            return s;
        }

        private static void EnsureStyles()
        {
            if (panelStyle != null) return;
            Color dark = new Color(0.10f, 0.08f, 0.07f, 0.96f);
            Color btn = new Color(0.24f, 0.17f, 0.12f, 0.96f);
            Color white = new Color(0.97f, 0.94f, 0.88f);
            Color gold = new Color(0.88f, 0.74f, 0.48f);

            panelStyle = StyleFrom(GUI.skin.box, dark, white, 14);
            panelStyle.alignment = TextAnchor.UpperLeft;
            panelStyle.padding = new RectOffset(14, 14, 12, 12);

            btnStyle = StyleFrom(GUI.skin.button, btn, white, 13);
            btnStyle.alignment = TextAnchor.MiddleCenter;
            btnStyle.wordWrap = false;

            labelStyle = new GUIStyle(GUI.skin.label);
            labelStyle.normal.textColor = white;
            labelStyle.fontSize = 14;
            labelStyle.wordWrap = true;

            titleStyle = new GUIStyle(labelStyle);
            titleStyle.fontSize = 19;
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.normal.textColor = gold;

            smallStyle = new GUIStyle(labelStyle);
            smallStyle.fontSize = 12;
            smallStyle.normal.textColor = new Color(0.80f, 0.76f, 0.68f);

            errorStyle = new GUIStyle(labelStyle);
            errorStyle.fontSize = 13;
            errorStyle.normal.textColor = new Color(1f, 0.45f, 0.40f);

            fieldStyle = StyleFrom(GUI.skin.textField, new Color(0.05f, 0.05f, 0.05f, 0.98f), white, 13);
            fieldStyle.alignment = TextAnchor.MiddleLeft;

            overlayStyle = new GUIStyle(GUI.skin.box);
            overlayStyle.normal.background = MakeSolidTexture(new Color(0f, 0f, 0f, 0.84f));
        }
    }
}
