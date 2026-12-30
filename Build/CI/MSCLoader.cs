using System;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("1.4.2.410")]

namespace MSCLoader
{
    public enum Setup { OnNewGame, OnMenuLoad, PreLoad, OnLoad, PostLoad, OnSave, OnGUI, Update, FixedUpdate, OnModEnabled, OnModDisabled, ModSettingsLoaded, ModSettings }
    public abstract class Mod
    {
        public abstract string ID { get; }
        public virtual string Name { get { return ID; } }
        public abstract string Version { get; }
        public abstract string Author { get; }
        public virtual string Description { get; set; }
        public virtual void ModSetup() { }
        public void SetupFunction(Setup functionType, Action function) { }
        public void SetupFunction(Setup functionType, Action function, string customStatusText) { }
    }
    public static class SaveLoad
    {
        public static void SerializeSaveFile<T>(Mod mod, T saveDataClass, string fileName) { }
        public static T DeserializeSaveFile<T>(Mod mod, string fileName) where T : new() { return new T(); }
    }
    public class SettingsCheckBox
    {
        public bool IsChecked { get; set; }
        public bool GetValue() { return IsChecked; }
        public void SetValue(bool value) { IsChecked = value; }
    }
    public class SettingsSliderInt
    {
        public int SliderValue { get; set; }
        public int GetValue() { return SliderValue; }
        public void SetValue(int value) { SliderValue = value; }
    }
    public class SettingsTextBox
    {
        public string TextBoxValue { get; set; }
        public string GetValue() { return TextBoxValue; }
        public void SetValue(string value) { TextBoxValue = value; }
    }
    public class SettingsHeader { }
    public class SettingsText { }
    public static class Settings
    {
        public static SettingsCheckBox AddCheckBox(string id, string name, bool value = false, Action onValueChanged = null, bool visibleByDefault = true) { return new SettingsCheckBox(); }
        public static SettingsSliderInt AddSlider(string id, string name, int minValue, int maxValue, int value = 0, Action onValueChanged = null, string[] textValues = null, bool visibleByDefault = true) { return new SettingsSliderInt(); }
        public static SettingsHeader AddHeader(string title, bool collapsedByDefault = false, bool visibleByDefault = true) { return new SettingsHeader(); }
        public static SettingsText AddText(string text, bool visibleByDefault = true) { return new SettingsText(); }
        public static SettingsTextBox AddTextBox(string id, string name, string value, string placeholderText, bool visibleByDefault = true) { return new SettingsTextBox(); }
        public static void AddSaveResetButton(Mod mod) { }
    }
    public static class ModLoader
    {
        public static string GetModAssetsFolder(Mod mod) { return ""; }
        public static string GetModSettingsFolder(Mod mod) { return ""; }
    }
    public static class ModConsole
    {
        public static void Print(string str) { }
        public static void Error(string str) { }
        public static void Warning(string str) { }
    }
    public static class ModUI
    {
        public static void ShowMessage(string message, string title) { }
    }
    public static class UnifiedRaycast
    {
        public static bool GetHit(Collider collider) { return false; }
    }
}
