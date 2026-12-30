using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HutongGames.PlayMaker;
using MSCLoader;
using ModsShop;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Mod para My Summer Car: 2 libros en la casa de los padres, 1 en la carcel
    /// y libros comprables en Mods Shop (USS), junto al edificio de inspeccion.
    /// Cada libro empieza en blanco y al asignarle un PDF queda vinculado a el
    /// para siempre; los PDF se leen unicamente en el visor integrado del juego.
    /// </summary>
    public class BooksMod : Mod
    {
        public override string ID { get { return "Books"; } }
        public override string Name { get { return "Books (Libros legibles)"; } }
        public override string Version { get { return "1.0.4"; } }
        public override string Author { get { return "Arena.ai (generado con asistencia de IA)"; } }
        public override string Description
        {
            get
            {
                return "2 libros en la casa de los padres, 1 en la carcel y libros en Mods Shop. " +
                    "Asigna un PDF a cada libro y leelo dentro del juego. " +
                    "[Codigo generado con asistencia de IA / AI-generated code]";
            }
        }

        private const float DefaultShopPrice = 35f;

        // Ajustes
        private SettingsCheckBox optionEnableShop;
        private SettingsSliderInt optionShopPrice;
        private SettingsTextBox optionHomePos1;
        private SettingsTextBox optionHomePos2;
        private SettingsTextBox optionJailPos;

        // Libros y estado
        private readonly List<BookBehaviour> books = new List<BookBehaviour>();
        private FsmBool guiUse;
        private FsmString guiInteraction;
        private bool playerInGame;
        private bool hooksInstalled;
        private bool interactionActive;
        private float uiLockUntil;

        public static string GetModAssetsFolder()
        {
            return ModLoader.GetModAssetsFolder(Instance);
        }

        // Carpeta "Mods" configurada en MSCLoader. Se obtiene desde Assets\<mod.ID>
        // para no depender de la version del loader en la ubicacion de Config.
        public static string GetModsFolder()
        {
            string assets = ModLoader.GetModAssetsFolder(Instance);
            DirectoryInfo assetsParent = Directory.GetParent(assets);
            if (assetsParent == null) return assets;
            DirectoryInfo mods = Directory.GetParent(assetsParent.FullName);
            return mods != null ? mods.FullName : assetsParent.FullName;
        }

        public static string GetBooksConfigFolder()
        {
            return Path.Combine(GetModsFolder(), Path.Combine("Config", "Books"));
        }

        public static string GetBooksDataFolder()
        {
            return Path.Combine(GetBooksConfigFolder(), "BooksData");
        }

        internal static BooksMod Instance;
        internal static void SaveNow()
        {
            if (Instance != null) Instance.SaveState();
        }

        public override void ModSetup()
        {
            Instance = this;
            SetupFunction(Setup.OnMenuLoad, MenuInit);
            SetupFunction(Setup.OnLoad, LoadGame);
            SetupFunction(Setup.OnSave, SaveState);
            SetupFunction(Setup.Update, Update);
            SetupFunction(Setup.OnGUI, DrawGUI);
            SetupFunction(Setup.ModSettings, SetupSettings);
        }

        private void SetupSettings()
        {
            optionEnableShop = Settings.AddCheckBox("books_enable_shop", "Vender libros en Mods Shop (USS)", true);
            optionShopPrice = Settings.AddSlider("books_shop_price", "Precio de cada libro en Mods Shop", 1, 500, (int)DefaultShopPrice);
            Settings.AddHeader("Posiciones (solo si algun libro aparece mal colocado)");
            Settings.AddText("Formato: x,y,z. Pulsa F5 en el juego para ver la posicion actual del jugador.");
            optionHomePos1 = Settings.AddTextBox("books_home_pos1", "Casa de los padres - libro 1", "", "x,y,z");
            optionHomePos2 = Settings.AddTextBox("books_home_pos2", "Casa de los padres - libro 2", "", "x,y,z");
            optionJailPos = Settings.AddTextBox("books_jail_pos", "Carcel - libro", "", "x,y,z");
            Settings.AddSaveResetButton(this);
        }

        private void MenuInit()
        {
            try
            {
                string assets = GetModAssetsFolder();
                if (!PdfiumNative.Init(assets))
                {
                    ModConsole.Error("[Books] " + PdfiumNative.LoadError);
                    ModUI.ShowMessage("Books: " + PdfiumNative.LoadError +
                        "\nLos libros podran asignarse pero no se podran leer hasta solucionarlo.", "Books");
                }
                else
                {
                    ModConsole.Print("[Books] PDFium cargado desde: " + PdfiumNative.LoadedPath);
                }
            }
            catch (Exception e)
            {
                ModConsole.Error("[Books] Error al cargar PDFium: " + e.Message);
            }
        }

        // ----------------------------- Carga / guardado -----------------------------

        private void LoadGame()
        {
            BookSaveData data = SaveLoad.DeserializeSaveFile<BookSaveData>(this, "BooksSave.json");
            if (data == null) data = new BookSaveData();

            playerInGame = true;
            InstallHooks();

            Directory.CreateDirectory(GetBooksDataFolder());
            books.Clear();
            List<UnityEngine.Object> placed = new List<UnityEngine.Object>();

            // Casa de los padres: exactamente 2 libros en blanco al empezar.
            Vector3 home1 = ParseOverride(optionHomePos1 != null ? optionHomePos1.GetValue() : "",
                new Vector3(-10f, 0.78f, 6f));
            Vector3 home2 = ParseOverride(optionHomePos2 != null ? optionHomePos2.GetValue() : "",
                new Vector3(-9.2f, 0.78f, 6.6f));

            PlaceHomeBook("home_1", home1, data, placed);
            PlaceHomeBook("home_2", home2, data, placed);

            // Carcel: exactamente 1 libro, dentro de la celda, hijo de JAIL.
            Vector3 jailPos = ParseOverride(optionJailPos != null ? optionJailPos.GetValue() : "",
                Vector3.zero);
            PlaceJailBook("jail_1", jailPos, data);

            // Libros comprados en Mods Shop (USS).
            string[] boughtIds;
            string[] boughtPdfs;
            string[] boughtTitles;
            Vector3[] boughtPositions;
            if (data != null && data.PurchasedIds != null)
            {
                boughtIds = data.PurchasedIds.ToArray();
                boughtPdfs = data.PurchasedPdfs != null ? data.PurchasedPdfs.ToArray() : new string[0];
                boughtTitles = data.PurchasedTitles != null ? data.PurchasedTitles.ToArray() : new string[0];
                boughtPositions = data.PurchasedPositions != null
                    ? data.PurchasedPositions.Select(s => Parsed.ToVector3(Parsed.FromString(s))).ToArray()
                    : new Vector3[0];
            }
            else
            {
                boughtIds = new string[0];
                boughtPdfs = new string[0];
                boughtTitles = new string[0];
                boughtPositions = new Vector3[0];
            }

            for (int i = 0; i < boughtIds.Length; i++)
            {
                string pdf = i < boughtPdfs.Length ? boughtPdfs[i] : "";
                string title = i < boughtTitles.Length ? boughtTitles[i] : "";
                Vector3 pos = i < boughtPositions.Length ? boughtPositions[i] : Vector3.zero;
                BookBehaviour b = BookBehaviour.Create("shop_" + boughtIds[i], title, pdf, true, false,
                    pos, Quaternion.identity);
                ConfigureBook(b);
            }

            RegisterShop();
            ModConsole.Print("[Books] Libros cargados: " + books.Count +
                " (2 casa de los padres, 1 carcel, " + boughtIds.Length + " comprados)." +
                (PdfiumNative.Available ? "" : " PDFium no disponible."));
        }

        private void PlaceHomeBook(string id, Vector3 approx, BookSaveData data, List<UnityEngine.Object> placed)
        {
            string pdf = "";
            string title = "";
            Vector3 savedPos = approx;
            if (data != null && data.Books != null && data.Books.ContainsKey(id))
            {
                BookState state = data.Books[id];
                pdf = state.PdfFile ?? "";
                title = state.Title ?? "";
                if (state.Position != null) savedPos = Parsed.ToVector3(Parsed.FromString(state.Position));
            }

            PlacementHelper.Surface surface = PlacementHelper.FindSurface(
                "YARD/Building", approx, approx.y - 0.4f, approx.y + 0.5f, 6.0f,
                new string[] { "table", "kitchen", "counter", "shelf" }, placed);

            Vector3 pos = surface.Found ? surface.Point : savedPos;
            if (surface.Found) placed.Add(surface.Source);

            BookBehaviour b = BookBehaviour.Create(id, title, pdf, true, false, pos, Quaternion.identity);
            ConfigureBook(b);
        }

        private void PlaceJailBook(string id, Vector3 approx, BookSaveData data)
        {
            string pdf = "";
            string title = "";
            Vector3 savedPos = approx;
            if (data != null && data.Books != null && data.Books.ContainsKey(id))
            {
                BookState state = data.Books[id];
                pdf = state.PdfFile ?? "";
                title = state.Title ?? "";
                if (state.Position != null) savedPos = Parsed.ToVector3(Parsed.FromString(state.Position));
            }

            GameObject jail = GameObject.Find("JAIL");
            Vector3 pos;
            if (savedPos != Vector3.zero)
            {
                pos = savedPos;
            }
            else
            {
                Vector3 center = jail != null ? jail.transform.position : approx;
                float floorY = jail != null ? PlacementHelper.EstimateFloorY(jail, center.y) : 0f;
                if (jail != null)
                {
                    Vector3 sum = Vector3.zero;
                    float lowest = float.MaxValue;
                    int count = 0;
                    Collider[] cols = jail.GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < cols.Length; i++)
                    {
                        Collider c = cols[i];
                        if (c == null || c.isTrigger) continue;
                        Bounds bounds = c.bounds;
                        if (bounds.size.x > 25f || bounds.size.z > 25f) continue;
                        sum += bounds.center;
                        count++;
                        if (bounds.size.x > 2f && bounds.size.z > 2f && bounds.min.y < lowest) lowest = bounds.min.y;
                    }
                    if (count > 0) center = sum / count;
                    if (lowest != float.MaxValue) floorY = lowest;
                }

                PlacementHelper.Surface surface = PlacementHelper.FindSurface(
                    "JAIL", new Vector3(center.x, floorY + 0.7f, center.z),
                    floorY + 0.10f, floorY + 1.5f, 25f,
                    new string[] { "table", "bed", "shelf", "chair", "desk", "bench" }, null);
                pos = surface.Found ? surface.Point : new Vector3(center.x, floorY + 0.55f, center.z);
            }

            BookBehaviour b = BookBehaviour.Create(id, title, pdf, true, true, pos, Quaternion.identity);
            if (jail != null) b.transform.SetParent(jail.transform, true);
            ConfigureBook(b);
        }

        private void ConfigureBook(BookBehaviour book)
        {
            if (book == null) return;
            books.Add(book);
        }

        private static Vector3 ParseOverride(string text, Vector3 fallback)
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            Parsed p = Parsed.FromString(text);
            if (p == null) return fallback;
            return p.ToVector3();
        }

        private void SaveState()
        {
            if (books.Count == 0) return;
            try
            {
                BookSaveData data = new BookSaveData();
                data.Books = new Dictionary<string, BookState>();
                data.PurchasedIds = new List<string>();
                data.PurchasedPdfs = new List<string>();
                data.PurchasedTitles = new List<string>();
                data.PurchasedPositions = new List<string>();

                for (int i = 0; i < books.Count; i++)
                {
                    BookBehaviour b = books[i];
                    if (b == null) continue;
                    BookState state = new BookState();
                    state.PdfFile = b.PdfFile ?? "";
                    state.Title = b.Title ?? "";
                    state.Position = Parsed.ToString(b.transform.position);
                    data.Books[b.BookId] = state;

                    if (b.BookId.StartsWith("shop_") && b.Purchased)
                    {
                        data.PurchasedIds.Add(b.BookId.Substring(5));
                        data.PurchasedPdfs.Add(state.PdfFile);
                        data.PurchasedTitles.Add(state.Title);
                        data.PurchasedPositions.Add(state.Position);
                    }
                }
                SaveLoad.SerializeSaveFile(this, data, "BooksSave.json");
            }
            catch (Exception e)
            {
                ModConsole.Error("[Books] Error al guardar: " + e.Message);
            }
        }

        // ------------------------------- Mods Shop -------------------------------

        private void RegisterShop()
        {
            if (optionEnableShop == null || !optionEnableShop.GetValue()) return;
            ModsShop.Shop shop = ModsShop.ModsShop.GetShopReference();
            if (shop == null)
            {
                ModConsole.Warning("[Books] Mods Shop no disponible; no se registraron libros a la venta.");
                return;
            }
            if (shop.items != null)
            {
                for (int i = 0; i < shop.items.Count; i++)
                {
                    ItemDetails existing = shop.items[i];
                    if (existing != null && existing.ModID == ID && existing.ItemID == "Books") return;
                }
            }

            GameObject prefab = BookBehaviour.CreateBookPrefab();
            prefab.name = "BooksShopPrefab";
            prefab.SetActive(false);

            float price = optionShopPrice != null ? optionShopPrice.GetValue() : DefaultShopPrice;
            shop.CreateShopItem(this, "Books", "Libro en blanco", price, true,
                delegate(Checkout checkout)
                {
                    string id = checkout.itemID + "_" + DateTime.Now.Ticks.ToString();
                    Vector3 spawn = checkout.spawnLocation;
                    if (spawn == Vector3.zero) spawn = GetShopFallbackSpawn();
                    BookBehaviour bought = BookBehaviour.Create(id, "", "", true, false, spawn, Quaternion.identity);
                    ConfigureBook(bought);
                    SaveState();
                },
                prefab, SpawnMethod.Custom, false);

            ModConsole.Print("[Books] Libro registrado en Mods Shop (USS), " + price + " MK.");
        }

        private static Vector3 GetShopFallbackSpawn()
        {
            GameObject inspection = GameObject.Find("INSPECTION");
            if (inspection != null)
                return inspection.transform.position + new Vector3(-3f, 0.8f, 2f);
            return new Vector3(-13f, 0.8f, 0f);
        }

        // --------------------------- Interaccion / bucle ---------------------------

        private void InstallHooks()
        {
            if (hooksInstalled) return;
            try
            {
                guiUse = PlayMakerGlobals.Instance.Variables.FindFsmBool("GUIuse");
                guiInteraction = PlayMakerGlobals.Instance.Variables.FindFsmString("GUIinteraction");
                hooksInstalled = guiUse != null && guiInteraction != null;
            }
            catch (Exception e)
            {
                ModConsole.Error("[Books] PlayMaker no disponible: " + e.Message);
            }
        }

        private void Update()
        {
            if (PdfBookUI.IsOpen) return;
            if (Time.realtimeSinceStartup < uiLockUntil) return;
            if (!playerInGame) return;
            if (!hooksInstalled) InstallHooks();

            if (Input.GetKeyDown(KeyCode.F5))
            {
                GameObject playerObj = GameObject.Find("PLAYER");
                if (playerObj != null)
                    ModConsole.Print("[Books] Posicion actual del jugador: " +
                        Parsed.ToString(playerObj.transform.position));
                return;
            }

            if (guiUse == null || guiInteraction == null) return;

            BookBehaviour target = FindTargetBook();
            if (target == null)
            {
                if (interactionActive)
                {
                    guiUse.Value = false;
                    guiInteraction.Value = string.Empty;
                    interactionActive = false;
                }
                return;
            }

            guiUse.Value = true;
            guiInteraction.Value = target.IsWritten
                ? "Leer " + target.Title
                : "Escribir libro (elegir PDF)";
            interactionActive = true;

            if (cInput.GetButtonDown("Use"))
            {
                uiLockUntil = Time.realtimeSinceStartup + 0.4f;
                PdfBookUI.OpenForBook(target);
            }
        }

        private BookBehaviour FindTargetBook()
        {
            for (int i = 0; i < books.Count; i++)
            {
                BookBehaviour b = books[i];
                if (b != null && b.InteractionCollider != null &&
                    UnifiedRaycast.GetHit(b.InteractionCollider))
                    return b;
            }
            return null;
        }

        private void DrawGUI()
        {
            PdfBookUI.OnGUI();
        }

        // ------------------------------ Tipos ------------------------------

        [Serializable]
        public class BookSaveData
        {
            public Dictionary<string, BookState> Books;
            public List<string> PurchasedIds;
            public List<string> PurchasedPdfs;
            public List<string> PurchasedTitles;
            public List<string> PurchasedPositions;
        }

        [Serializable]
        public class BookState
        {
            public string PdfFile;
            public string Title;
            public string Position;
        }

        [Serializable]
        public class Parsed
        {
            public float X;
            public float Y;
            public float Z;

            public static Parsed FromString(string s)
            {
                if (string.IsNullOrEmpty(s)) return null;
                string[] parts = s.Split(new char[] { ',', ';' });
                if (parts.Length < 3) return null;
                float x, y, z;
                if (!float.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out x)) return null;
                if (!float.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out y)) return null;
                if (!float.TryParse(parts[2].Trim(), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out z)) return null;
                return new Parsed { X = x, Y = y, Z = z };
            }

            public UnityEngine.Vector3 ToVector3() { return new UnityEngine.Vector3(X, Y, Z); }
            public static UnityEngine.Vector3 ToVector3(Parsed p)
            {
                return p == null ? UnityEngine.Vector3.zero : p.ToVector3();
            }
            public static string ToString(UnityEngine.Vector3 v)
            {
                return v.x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "," +
                       v.y.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "," +
                       v.z.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            }
        }
    }
}
