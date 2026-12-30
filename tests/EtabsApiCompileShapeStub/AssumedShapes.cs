// COMPILE-SHAPE STUB - NOT THE CSI API. Assumed shapes of the [UNVERIFIED-API] members only (P0-01 six + Batch 06 reaction members).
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
        cPointObj PointObj { get; }
        cCombo RespCombo { get; }
        cAnalysisResults Results { get; }
        cLoadCases LoadCases { get; }   // EV-04C-I02
        cAnalyze Analyze { get; }       // EV-04C-I02 (GetCaseStatus only, read-only)
        cDatabaseTables DatabaseTables { get; }   // EV-04C-R02 diagnostic (display-selection getters only, read-only)
        cFile File { get; }             // R1-CI4: OpenFile, on the disposable copy in a separate instance only
        cSelect SelectObj { get; }      // R1-CI4: GetSelected (read-only, live session via the plug-in)
    }

    // R1-CI4 (assumed shapes, UNVERIFIED-API)
    public interface cFile
    {
        int OpenFile(string FileName);
    }

    public interface cSelect
    {
        int GetSelected(ref int NumberItems, ref int[] ObjectType, ref string[] ObjectName);
    }

    // EV-04C-R02 diagnostic (assumed shapes, UNVERIFIED-API; read-only getters only)
    public interface cDatabaseTables
    {
        int GetLoadCasesSelectedForDisplay(ref int NumberSelectedLoadCases, ref string[] LoadCaseList);
        int GetLoadCombinationsSelectedForDisplay(ref int NumberSelectedLoadCombinations, ref string[] LoadCombinationList);
    }

    // EV-04C-I02 controlled output-selection transaction (assumed shapes, UNVERIFIED-API)
    public interface cAnalysisResultsSetup
    {
        int GetCaseSelectedForOutput(string Name, ref bool Selected);
        int GetComboSelectedForOutput(string Name, ref bool Selected);
        int SetCaseSelectedForOutput(string Name, bool Selected = true);
        int SetComboSelectedForOutput(string Name, bool Selected = true);
    }

    public interface cLoadCases
    {
        int GetNameList(ref int NumberNames, ref string[] MyName);
        int GetTypeOAPI(string Name, ref eLoadCaseType CaseType, ref int SubType);   // R1-T3j
    }

    /// <summary>R1-T3j: assumed CSI load case types (names as in the public OAPI documentation; values unverified).</summary>
    public enum eLoadCaseType
    {
        LinearStatic = 1, NonlinearStatic = 2, Modal = 3, ResponseSpectrum = 4, LinearHistory = 5, NonlinearHistory = 6, LinearDynamic = 7,
        NonlinearDynamic = 8, MovingLoad = 9, Buckling = 10, SteadyState = 11, PowerSpectralDensity = 12, LinearStaticMultiStep = 13, HyperStatic = 14,
    }

    /// <summary>R1-T3j: item type of a combination (assumed).</summary>
    public enum eCNameType { LoadCase = 0, LoadCombo = 1 }

    public interface cAnalyze
    {
        int GetCaseStatus(ref int NumberItems, ref string[] CaseName, ref int[] Status);
    }

    public enum eItemTypeElm { ObjectElm = 0, Element = 1, GroupElm = 2, SelectionElm = 3 }

    public interface cPointObj
    {
        int GetNameList(ref int NumberNames, ref string[] MyName);
        int GetRestraint(string Name, ref bool[] Value);
        int GetCoordCartesian(string Name, ref double X, ref double Y, ref double Z, string CSys = "Global");
        int GetLocalAxes(string Name, ref double a, ref double b, ref double c, ref bool Advanced);
    }

    public interface cCombo
    {
        int GetNameList(ref int NumberNames, ref string[] MyName);
        int GetTypeOAPI(string Name, ref int ComboType);
        int GetCaseList(string Name, ref int NumberItems, ref eCNameType[] CNameType, ref string[] CName, ref double[] SF);   // R1-T3j
    }

    public interface cAnalysisResults
    {
        int JointReact(string Name, eItemTypeElm ItemTypeElm, ref int NumberResults, ref string[] Obj, ref string[] Elm,
            ref string[] LoadCase, ref string[] StepType, ref double[] StepNum,
            ref double[] F1, ref double[] F2, ref double[] F3, ref double[] M1, ref double[] M2, ref double[] M3);
        cAnalysisResultsSetup Setup { get; }   // EV-04C-I02
    }

    public interface cOAPI
    {
        cSapModel SapModel { get; }
        int ApplicationStart();                 // R1-CI4: separate instance for the disposable copy only
        int ApplicationExit(bool FileSave);     // R1-CI4: always FileSave = false
    }

    public interface cHelper
    {
        cOAPI GetObject(string typeName);
        cOAPI GetObjectProcess(string typeName, int pid);   // Batch 11A-C1 F-3 (used successfully live on ETABS 22.7 by the operator session)
        cOAPI CreateObjectProgID(string typeName);          // R1-CI4: a new instance object for the disposable copy
    }

    // Batch 11A plug-in contract (assumed shapes, UNVERIFIED-API).
    public interface cPluginCallback
    {
        void Finish(int iVal);
    }

    public interface cPluginContract
    {
        void Main(ref cSapModel SapModel, ref cPluginCallback ISapPlugin);
        int Info(ref string Text);
    }

    public class Helper : cHelper
    {
        public cOAPI GetObject(string typeName) =>
            throw new NotSupportedException("Compile-shape stub: not the CSI API.");
        public cOAPI GetObjectProcess(string typeName, int pid) =>
            throw new NotSupportedException("Compile-shape stub: not the CSI API.");
        public cOAPI CreateObjectProgID(string typeName) =>
            throw new NotSupportedException("Compile-shape stub: not the CSI API.");
    }
}
