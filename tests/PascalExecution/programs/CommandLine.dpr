program CommandLine;
{ ParamCount and ParamStr (TO-DO-PAS "Native Pascal: Finalization Sections, ParamStr and Untyped Places"), as Delphi's:
  the parameters after the program's name, separated by spaces and tabs, a part in double quotes kept whole and the
  quotes left out, also within a parameter; ParamStr(0) the executable's path, and '' for an index outside. }
uses
  SysUtils;

var
  I: Integer;

begin
  WriteLn(ParamCount);
  for I := 1 to ParamCount do
    WriteLn('[', ParamStr(I), ']');
  WriteLn(LowerCase(ExtractFileExt(ParamStr(0))), ' ', FileExists(ParamStr(0)));
  WriteLn('[', ParamStr(ParamCount + 1), '] [', ParamStr(-1), ']');
end.

(* Arguments: one   "two words" three"4 5"6 C:\Some\Path\ *)
(* Output:
4
[one]
[two words]
[three4 56]
[C:\Some\Path\]
.exe TRUE
[] []
*)
