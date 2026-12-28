program ExternalLibraries;
{ External routines of other libraries than kernel32 (TO-DO-PAS "Native Pascal: External Routines of Other Libraries"),
  passed their parameters as Delphi's Win64 calls pass them: user32's and ole32's, a library named by a constant, in
  capitals or without .dll, the routine's name given by a constant (CharUpperW, which writes the characters of a string
  made its own); a var parameter (kernel32's
  QueryPerformanceFrequency) and an out record (ole32's CoCreateGuid) by their addresses, a const record of 16 bytes by
  its address and a record of 8 bytes by value as the integer of its bytes (user32's PtInRect), a const record with
  delayed (ole32's StringFromGUID2); SysUtils' CreateGUID and TGUID.NewGuid, which call ole32's CoCreateGuid. }
uses
  SysUtils;

const
  User32 = 'user32.dll';
  OleLibrary = 'OLE32';
  Upper = 'CharUpperW';

type
  TRect = record
    Left, Top, Right, Bottom: Integer;
  end;

  TPoint = record
    X, Y: Integer;
  end;

function CharUpper(Text: PChar): PChar; stdcall; external User32 name Upper;
function PtInRect(const Rect: TRect; Point: TPoint): LongBool; stdcall; external 'USER32.DLL';
function QueryPerformanceFrequency(var Frequency: Int64): LongBool; stdcall; external 'kernel32.dll';
function CoCreateGuid(out Guid: TGUID): HResult; stdcall; external OleLibrary;
function StringFromGUID2(const Guid: TGUID; Buffer: PChar; Size: Integer): Integer; stdcall; external 'ole32.dll' delayed;

function Point(X, Y: Integer): TPoint;
begin
  Result.X := X;
  Result.Y := Y;
end;

var
  Text: string;
  Rect: TRect;
  Frequency: Int64;
  A, B: TGUID;
  Buffer: array[0..63] of Char;

begin
  Text := 'abcdef';
  UniqueString(Text);
  CharUpper(PChar(Text));
  WriteLn(Text);
  Rect.Left := 10;
  Rect.Top := 20;
  Rect.Right := 30;
  Rect.Bottom := 40;
  WriteLn(PtInRect(Rect, Point(15, 25)), ' ', PtInRect(Rect, Point(5, 25)), ' ', PtInRect(Rect, Point(15, 45)));
  Frequency := 0;
  WriteLn(QueryPerformanceFrequency(Frequency), ' ', Frequency > 0);
  WriteLn(CoCreateGuid(A), ' ', CoCreateGuid(B), ' ', IsEqualGUID(A, B), ' ', IsEqualGUID(A, TGUID.Empty));
  A := StringToGUID('{00000000-0000-0000-C000-000000000046}');
  WriteLn(StringFromGUID2(A, @Buffer[0], Length(Buffer)), ' ', string(PChar(@Buffer[0])));
  WriteLn(CreateGUID(A), ' ', IsEqualGUID(A, TGUID.Empty), ' ', IsEqualGUID(TGUID.NewGuid, TGUID.NewGuid), ' ', Length(GUIDToString(TGUID.NewGuid)));
end.

(* Output:
ABCDEF
TRUE FALSE FALSE
TRUE TRUE
0 0 FALSE FALSE
39 {00000000-0000-0000-C000-000000000046}
0 FALSE FALSE 38
*)
