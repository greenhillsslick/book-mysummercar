using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Libro 3D interactivo: portada generada en tiempo de ejecucion, colisionador
    /// para UnifiedRaycast, rigidbody fisico y estado del PDF asignado.
    /// </summary>
    public class BookBehaviour : MonoBehaviour
    {
        private static Mesh cachedCubeMesh;
        private static Material sharedPagesMaterial;
        private static Material sharedSpineMaterial;
        private static Material sharedBottomMaterial;

        public string BookId = string.Empty;
        public string Title = string.Empty;
        public string PdfFile = string.Empty;
        public bool Purchased;
        public bool JailOnly;
        public BoxCollider InteractionCollider;
        public Rigidbody BookRigidbody;

        private MeshRenderer coverRenderer;
        private Material coverMaterial;
        private Texture2D coverTexture;
        private bool carrying;

        public bool IsCarrying { get { return carrying; } }

        public bool IsWritten
        {
            get { return !string.IsNullOrEmpty(PdfFile) && File.Exists(GetPdfFullPath()); }
        }

        public string GetPdfFullPath()
        {
            if (string.IsNullOrEmpty(PdfFile)) return string.Empty;
            if (Path.IsPathRooted(PdfFile)) return PdfFile;
            return Path.Combine(BooksMod.GetBooksDataFolder(), PdfFile);
        }

        public static GameObject CreateBookPrefab()
        {
            return BuildBookObject();
        }

        public static BookBehaviour Create(
            string id, string title, string pdfFile, bool purchased, bool jailOnly,
            Vector3 worldPosition, Quaternion worldRotation)
        {
            GameObject go = BuildBookObject();
            go.name = "Book(" + id + ")";
            go.transform.position = worldPosition;
            go.transform.rotation = worldRotation;

            BookBehaviour book = go.GetComponent<BookBehaviour>();
            book.BookId = id;
            book.Title = title ?? string.Empty;
            book.PdfFile = pdfFile ?? string.Empty;
            book.Purchased = purchased;
            book.JailOnly = jailOnly;
            book.RefreshCover();
            return book;
        }

        private static GameObject BuildBookObject()
        {
            GameObject root = new GameObject("Book");
            root.layer = 0; // Default
            root.tag = "Untagged";

            BoxCollider col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(0.21f, 0.042f, 0.15f);
            col.isTrigger = false;

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.25f;
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.drag = 0.2f;
            rb.angularDrag = 0.5f;

            BookBehaviour behaviour = root.AddComponent<BookBehaviour>();
            behaviour.InteractionCollider = col;
            behaviour.BookRigidbody = rb;

            EnsureSharedMaterials();

            // Portada superior (con textura propia por libro).
            behaviour.coverMaterial = new Material(GetShader());
            behaviour.coverMaterial.color = Color.white;
            behaviour.coverRenderer = CreatePart("Cover", root.transform,
                new Vector3(0f, 0.019f, 0f), new Vector3(0.21f, 0.004f, 0.15f),
                behaviour.coverMaterial);

            // Contraportada, bloque de paginas y lomo.
            CreatePart("BackCover", root.transform,
                new Vector3(0f, -0.019f, 0f), new Vector3(0.21f, 0.004f, 0.15f),
                sharedBottomMaterial);
            CreatePart("Pages", root.transform,
                new Vector3(0.004f, 0f, 0f), new Vector3(0.196f, 0.032f, 0.140f),
                sharedPagesMaterial);
            CreatePart("Spine", root.transform,
                new Vector3(-0.102f, 0f, 0f), new Vector3(0.010f, 0.042f, 0.15f),
                sharedSpineMaterial);

            return root;
        }

        private static Shader GetShader()
        {
            Shader s = Shader.Find("Legacy Shaders/Diffuse");
            if (s == null) s = Shader.Find("Diffuse");
            if (s == null) s = Shader.Find("Standard");
            return s;
        }

        private static void EnsureSharedMaterials()
        {
            if (sharedPagesMaterial != null) return;
            Shader shader = GetShader();
            sharedPagesMaterial = new Material(shader);
            sharedPagesMaterial.color = new Color(0.93f, 0.90f, 0.82f);
            sharedSpineMaterial = new Material(shader);
            sharedSpineMaterial.color = new Color(0.24f, 0.13f, 0.09f);
            sharedBottomMaterial = new Material(shader);
            sharedBottomMaterial.color = new Color(0.36f, 0.22f, 0.15f);
        }

        private static Mesh GetCubeMesh()
        {
            if (cachedCubeMesh == null)
            {
                GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cachedCubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                UnityEngine.Object.Destroy(tmp);
            }
            return cachedCubeMesh;
        }

        private static MeshRenderer CreatePart(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material material)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            MeshFilter mf = part.AddComponent<MeshFilter>();
            mf.sharedMesh = GetCubeMesh();
            MeshRenderer mr = part.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return mr;
        }

        /// <summary>Regenera la portada segun el estado (en blanco / libro escrito).</summary>
        public void RefreshCover()
        {
            if (coverRenderer == null || coverMaterial == null) return;
            if (coverTexture != null)
            {
                UnityEngine.Object.Destroy(coverTexture);
                coverTexture = null;
            }

            int w = 256;
            int h = 184;
            coverTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            coverTexture.filterMode = FilterMode.Bilinear;
            coverTexture.wrapMode = TextureWrapMode.Clamp;

            bool written = IsWritten;
            Color bg = written ? ColorFromTitle(Title) : new Color(0.56f, 0.43f, 0.29f);
            Color ink = written ? new Color(0.96f, 0.90f, 0.72f) : new Color(0.95f, 0.93f, 0.85f);
            Color gold = new Color(0.78f, 0.63f, 0.36f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = bg;
                    // Banda del lomo a la izquierda y marco dorado.
                    if (x < 22) c = new Color(bg.r * 0.68f, bg.g * 0.68f, bg.b * 0.68f);
                    else if (x == 22 || x == 23 || x == w - 12 || x == w - 13 ||
                             y == 12 || y == 13 || y == h - 12 || y == h - 13)
                        c = gold;
                    else if (x > 30 && y > 20 && y < 40 && written)
                        c = new Color(bg.r * 0.86f, bg.g * 0.86f, bg.b * 0.86f);
                    coverTexture.SetPixel(x, h - 1 - y, c);
                }
            }

            CoverFont.DrawText(coverTexture, "LIBRO", 36, 24, 3, ink);
            CoverFont.DrawText(coverTexture, "--------------------------", 34, 54, 2, gold);

            if (written)
            {
                List<string> lines = WrapTitle(Title, 17);
                int y = 68;
                for (int i = 0; i < lines.Count && i < 4; i++)
                {
                    CoverFont.DrawText(coverTexture, lines[i], 36, y, 2, ink);
                    y += 18;
                }
                CoverFont.DrawText(coverTexture, "PULSA F PARA LEER", 36, h - 32, 2, gold);
            }
            else
            {
                CoverFont.DrawText(coverTexture, "EN BLANCO", 36, 78, 3, ink);
                CoverFont.DrawText(coverTexture, "PULSA F", 36, 118, 2, gold);
                CoverFont.DrawText(coverTexture, "PARA ELEGIR PDF", 36, 138, 2, gold);
            }

            coverTexture.Apply(false, false);
            coverMaterial.mainTexture = coverTexture;
        }

        private static Color ColorFromTitle(string title)
        {
            int hash = 0;
            if (!string.IsNullOrEmpty(title))
            {
                for (int i = 0; i < title.Length; i++) hash = hash * 31 + title[i];
            }
            int variant = Math.Abs(hash) % 4;
            if (variant == 0) return new Color(0.16f, 0.29f, 0.22f); // verde oscuro
            if (variant == 1) return new Color(0.34f, 0.14f, 0.17f); // granate
            if (variant == 2) return new Color(0.15f, 0.21f, 0.34f); // azul marino
            return new Color(0.32f, 0.24f, 0.14f); // marron
        }

        private static List<string> WrapTitle(string title, int maxChars)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(title)) return lines;
            string[] words = title.Split(new char[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            string current = string.Empty;
            for (int i = 0; i < words.Length; i++)
            {
                string candidate = current.Length == 0 ? words[i] : current + " " + words[i];
                if (candidate.Length > maxChars && current.Length > 0)
                {
                    lines.Add(current);
                    current = words[i];
                }
                else
                {
                    current = candidate;
                }
            }
            if (current.Length > 0) lines.Add(current);
            return lines;
        }

        public void StartCarrying()
        {
            carrying = true;
            BookRigidbody.isKinematic = true;
            BookRigidbody.velocity = Vector3.zero;
            BookRigidbody.angularVelocity = Vector3.zero;
            if (transform.parent != null) transform.SetParent(null, true);
            JailOnly = false;
        }

        public void StopCarrying()
        {
            carrying = false;
            Ray ray = new Ray(transform.position + Vector3.up * 0.6f, Vector3.down);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, 3.5f) && hit.normal.y > 0.7f)
                transform.position = hit.point + Vector3.up * 0.025f;

            GameObject jail = GameObject.Find("JAIL");
            if (jail != null && jail.activeInHierarchy &&
                Vector3.Distance(transform.position, jail.transform.position) < 8f)
            {
                transform.SetParent(jail.transform, true);
                JailOnly = true;
            }

            BookRigidbody.isKinematic = false;
            BookRigidbody.velocity = Vector3.zero;
            BookRigidbody.angularVelocity = Vector3.zero;
        }

        private void Update()
        {
            if (!carrying) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 target = cam.transform.position + cam.transform.forward * 0.72f + Vector3.down * 0.20f;
            transform.position = Vector3.Lerp(transform.position, target, 0.35f);
            transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
        }

        private void OnDestroy()
        {
            if (coverTexture != null) UnityEngine.Object.Destroy(coverTexture);
            if (coverMaterial != null) UnityEngine.Object.Destroy(coverMaterial);
        }
    }
}
