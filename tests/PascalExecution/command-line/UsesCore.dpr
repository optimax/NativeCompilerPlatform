program UsesCore;
{ The program of npas's check of the native core found in its cache (tests\PascalExecution\Program.cs, TO-DO-PAS "npas: The
  Core Looked For in the Core's Cache Too"): its uses clause names the core's namespaces, the command line names no C#
  library and no core, and no NativeCore.nlib is beside npas, so npas built in the repository takes the core from
  runtime\NativeCore.cache. }
uses
  System.IO, System.Text;
var
  D: DriveType;
  B: StringBuilder;
begin
  D := DriveType.Fixed;
  B := StringBuilder.Create;
  B.Append('core ');
  B.Append(Ord(D));
  WriteLn(B.ToString, ' ', B.Length);
  B.Free;
end.
