using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object obj) { }
    }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public string tag { get; set; }
        public T GetComponent<T>() where T : class { return null; }
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : class { return new T[0]; }
    }
    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { }
    public enum PrimitiveType { Cube }
    public class GameObject : Object
    {
        public string tag { get; set; }
        public int layer { get; set; }
        public Transform transform { get { return null; } }
        public bool activeInHierarchy { get { return false; } }
        public GameObject() { }
        public GameObject(string name) { this.name = name; }
        public void SetActive(bool value) { }
        public T AddComponent<T>() where T : Component, new() { return new T(); }
        public T GetComponent<T>() where T : class { return null; }
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : class { return new T[0]; }
        public static GameObject CreatePrimitive(PrimitiveType type) { return new GameObject(); }
        public static GameObject Find(string name) { return null; }
    }
    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Transform parent { get; set; }
        public Transform root { get { return null; } }
        public Vector3 forward { get; set; }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public Vector3 TransformPoint(Vector3 p) { return p; }
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public static Vector3 down { get { return new Vector3(0, -1, 0); } }
        public static float Distance(Vector3 a, Vector3 b) { return 0f; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static bool operator ==(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
        public override bool Equals(object o) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Quaternion
    {
        public static Quaternion identity { get { return new Quaternion(); } }
        public static Quaternion Euler(float x, float y, float z) { return new Quaternion(); }
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
    }
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }
    public struct Bounds
    {
        public Vector3 center { get; set; }
        public Vector3 size { get; set; }
        public Vector3 min { get { return center - size * 0.5f; } }
        public Vector3 max { get { return center + size * 0.5f; } }
    }
    public class RectOffset
    {
        public RectOffset(int left, int right, int top, int bottom) { }
    }
    public static class Mathf
    {
        public static float Min(float a, float b) { return a < b ? a : b; }
        public static int Min(int a, int b) { return a < b ? a : b; }
        public static float Max(float a, float b) { return a > b ? a : b; }
        public static float Clamp(float v, float min, float max) { return v; }
        public static int Clamp(int v, int min, int max) { return v; }
        public static int RoundToInt(float v) { return (int)v; }
        public static float Sqrt(float v) { return (float)Math.Sqrt(v); }
    }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp, Repeat }
    public enum FilterMode { Bilinear, Point, Trilinear }
    public class Texture : Object
    {
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
    }
    public class Texture2D : Texture
    {
        public int width { get { return 0; } }
        public int height { get { return 0; } }
        public Texture2D(int w, int h, TextureFormat format, bool mipmap) { }
        public void SetPixel(int x, int y, Color color) { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public void LoadRawTextureData(byte[] data) { }
    }
    public class Shader : Object { public static Shader Find(string name) { return new Shader(); } }
    public class Material : Object
    {
        public Color color { get; set; }
        public Texture mainTexture { get; set; }
        public Material(Shader shader) { }
    }
    public class Renderer : Component
    {
        public Material sharedMaterial { get; set; }
        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
    }
    public class MeshRenderer : Renderer { }
    public class MeshFilter : Component
    {
        public Mesh sharedMesh { get; set; }
        public Mesh mesh { get; set; }
    }
    public class Mesh : Object { }
    public class Collider : Component
    {
        public Bounds bounds { get { return new Bounds(); } }
        public bool isTrigger { get; set; }
    }
    public class BoxCollider : Collider
    {
        public Vector3 size { get; set; }
        public Vector3 center { get; set; }
    }
    public class Rigidbody : Component
    {
        public float mass { get; set; }
        public bool useGravity { get; set; }
        public bool isKinematic { get; set; }
        public float drag { get; set; }
        public float angularDrag { get; set; }
        public Vector3 velocity { get; set; }
        public Vector3 angularVelocity { get; set; }
    }
    public struct Ray
    {
        public Ray(Vector3 origin, Vector3 direction) { }
    }
    public struct RaycastHit
    {
        public Collider collider { get { return null; } }
        public Vector3 point { get { return new Vector3(); } }
        public Vector3 normal { get { return new Vector3(); } }
    }
    public static class Physics
    {
        public static bool Raycast(Ray ray, out RaycastHit hit, float maxDistance) { hit = new RaycastHit(); return false; }
        public static RaycastHit[] RaycastAll(Ray ray, float maxDistance) { return new RaycastHit[0]; }
    }
    public class Camera : Behaviour { public static Camera main { get { return null; } } }
    public static class Cursor
    {
        public static CursorLockMode lockState { get; set; }
        public static bool visible { get; set; }
    }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Time
    {
        public static float timeScale { get; set; }
        public static float deltaTime { get { return 0f; } }
        public static float unscaledDeltaTime { get { return 0f; } }
        public static float realtimeSinceStartup { get { return 0f; } }
    }
    public static class Screen
    {
        public static int width { get { return 0; } }
        public static int height { get { return 0; } }
    }
    public static class Input { public static bool GetKeyDown(KeyCode key) { return false; } }
    public enum KeyCode
    {
        None, Escape, LeftArrow, RightArrow, A, D, Home, End, Equals, KeypadPlus, Minus, KeypadMinus, F5
    }
    public class GUIStyleState
    {
        public Texture2D background { get; set; }
        public Color textColor { get; set; }
    }
    public class GUIStyle
    {
        public GUIStyleState normal { get; set; }
        public GUIStyleState hover { get; set; }
        public GUIStyleState active { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public TextAnchor alignment { get; set; }
        public RectOffset padding { get; set; }
        public bool wordWrap { get; set; }
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
    }
    public enum TextAnchor { UpperLeft, MiddleLeft, MiddleCenter }
    public enum FontStyle { Normal, Bold }
    public class GUISkin
    {
        public GUIStyle box { get; set; }
        public GUIStyle button { get; set; }
        public GUIStyle label { get; set; }
        public GUIStyle textField { get; set; }
    }
    public class GUILayoutOption { }
    public static class GUI
    {
        public static GUISkin skin { get; set; }
        public static void Box(Rect position, string text, GUIStyle style) { }
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect) { return scrollPosition; }
        public static void EndScrollView() { }
        public static void DrawTexture(Rect position, Texture image) { }
    }
    public static class GUILayout
    {
        public static void BeginArea(Rect screenRect) { }
        public static void BeginArea(Rect screenRect, GUIStyle style) { }
        public static void EndArea() { }
        public static void BeginHorizontal(params GUILayoutOption[] options) { }
        public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options) { }
        public static void EndHorizontal() { }
        public static Vector2 BeginScrollView(Vector2 scrollPosition, bool horizontalScrollbar, bool verticalScrollbar, params GUILayoutOption[] options) { return scrollPosition; }
        public static void EndScrollView() { }
        public static void Label(string text, params GUILayoutOption[] options) { }
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options) { }
        public static bool Button(string text, params GUILayoutOption[] options) { return false; }
        public static bool Button(string text, GUIStyle style, params GUILayoutOption[] options) { return false; }
        public static string TextField(string text, GUIStyle style, params GUILayoutOption[] options) { return text; }
        public static void Space(float pixels) { }
        public static void FlexibleSpace() { }
        public static GUILayoutOption Width(float width) { return new GUILayoutOption(); }
        public static GUILayoutOption Height(float height) { return new GUILayoutOption(); }
    }
    public class Event
    {
        public static Event current { get { return null; } }
        public EventType type { get { return EventType.KeyDown; } }
        public KeyCode keyCode { get { return KeyCode.None; } }
        public Vector2 delta { get { return new Vector2(); } }
        public bool control { get { return false; } }
        public void Use() { }
    }
    public enum EventType { KeyDown, ScrollWheel }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
}
