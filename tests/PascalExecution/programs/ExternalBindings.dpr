program ExternalBindings;
{ Routines of a unit's interface bound to their libraries in its implementation (BoundExternals.pas; TO-DO-PAS "Native
  Pascal: Routines of a Unit's Interface Bound to a Library in Its Implementation"), called by the program, as procedural
  values and by their addresses, from the unit's source and from its .nlib; a routine of the program declared forward and
  bound to its library by an external heading after another routine (GetTickCount64), as Delphi allows. }
uses
  BoundExternals;

function GetTickCount64: UInt64; stdcall; forward;

function Ticking: Boolean;
begin
  Result := GetTickCount64 > 0;
end;

function GetTickCount64; external 'kernel32.dll';

var
  Rect: TRect;
  Point: TPoint;
  Frequency: Int64;
  Text: Pointer;
  Upper: function(Text: PChar): PChar; stdcall;
  S: string;

begin
  WriteLn(UpperOf('bound'));
  S := 'abc';
  UniqueString(S);
  CharUpper(PChar(S));
  WriteLn(S);
  Rect.Left := 10;
  Rect.Top := 20;
  Rect.Right := 30;
  Rect.Bottom := 40;
  Point.X := 15;
  Point.Y := 25;
  WriteLn(PtInRect(Rect, Point), ' ', PtInRect(@Rect, Point));
  Point.X := 5;
  WriteLn(PtInRect(Rect, Point), ' ', PtInRect(@Rect, Point));
  Frequency := 0;
  WriteLn(QueryPerformanceFrequency(Frequency), ' ', Frequency > 0);
  Text := SysAllocString('seven');
  WriteLn(SysStringLen(Text));
  SysFreeString(Text);
  Upper := CharUpper;
  S := 'xyz';
  UniqueString(S);
  Upper(PChar(S));
  WriteLn(S, ' ', Assigned(@QueryPerformanceFrequency), ' ', @CharUpper <> nil);
  WriteLn(Ticking, ' ', GetTickCount64 > 0);
end.

(* Libraries: BoundExternals *)

(* Output:
BOUND
ABC
TRUE TRUE
FALSE FALSE
TRUE TRUE
5
XYZ TRUE TRUE
TRUE TRUE
*)
