// Compile-only reference for the UnityEngine.UI types exposed by MSCLoader.
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace UnityEngine.UI
{
    public class InputField : UnityEngine.Behaviour
    {
        public enum ContentType { Standard, AutoCorrected, IntegerNumber, DecimalNumber, Alphanumeric, Name, EmailAddress, Password, Pin, Custom }
    }
    public class Text : UnityEngine.Behaviour { }
    public class Button : UnityEngine.Behaviour { }
    public class Toggle : UnityEngine.Behaviour { }
    public class Slider : UnityEngine.Behaviour { }
    public class Dropdown : UnityEngine.Behaviour { }
}
