// COMPILE-SHAPE STUB - NOT THE CSI API. Assumed shapes of the six [UNVERIFIED-API] members only.
// Every member throws: this assembly must never execute against a model.
using System;

namespace ETABSv1
{
    public enum eUnits { Unverified_Stub = 0 }

    public interface cSapModel
    {
        int GetVersion(ref string Version, ref double MyVersionNumber);
        string GetModelFilename(bool IncludePath = true);
        bool GetModelIsLocked();
        eUnits GetPresentUnits();
    }

    public interface cOAPI
    {
        cSapModel SapModel { get; }
    }

    public interface cHelper
    {
        cOAPI GetObject(string typeName);
    }

    public class Helper : cHelper
    {
        public cOAPI GetObject(string typeName) =>
            throw new NotSupportedException("Compile-shape stub: not the CSI API.");
    }
}
