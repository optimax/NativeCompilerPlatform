// The codes of the frontend's diagnostics (NCC12xx); Caesar's are NCC10xx and NCC11xx.
namespace NativeC.Frontend;

public static class DiagnosticIds
{
    public const string Conversion = "NCC1201";
    public const string Undeclared = "NCC1202";
    public const string Redefined = "NCC1203";
    public const string NotConstant = "NCC1204";
    public const string NotSupported = "NCC1205";
    public const string Incomplete = "NCC1206";
    public const string BadOperand = "NCC1207";
    public const string BadInitializer = "NCC1208";
    public const string BadStatement = "NCC1209";
    public const string BadArguments = "NCC1210";
    public const string Undefined = "NCC1211";
    public const string BadType = "NCC1212";
    public const string AssertionFailed = "NCC1213";
    public const string LibraryNotFound = "NCC1214";
    public const string PointerConversion = "NCC1250";
}
