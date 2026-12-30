using UnityEngine;

namespace HutongGames.PlayMaker
{
    public class FsmBool
    {
        public bool Value { get; set; }
    }
    public class FsmString
    {
        public string Value { get; set; }
    }
    public class FsmVariables
    {
        public FsmBool FindFsmBool(string name) { return new FsmBool(); }
        public FsmString FindFsmString(string name) { return new FsmString(); }
    }
    public class PlayMakerGlobals
    {
        public static PlayMakerGlobals Instance { get { return new PlayMakerGlobals(); } }
        public FsmVariables Variables { get { return new FsmVariables(); } }
    }
}

public static class cInput
{
    public static bool GetButtonDown(string name) { return false; }
}
