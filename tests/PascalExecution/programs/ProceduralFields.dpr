program ProceduralFields;
{ A procedural type of native code laid out as Delphi's (TO-DO-PAS "Native Pascal: A Procedural Type Laid Out as a Code
  Pointer"): a record's field of a plain procedural type declared with a calling convention, as the Windows units declare
  their hooks (Winapi.CommDlg's lpfnHook, of an anonymous type; Winapi.RichEdit's TEditStream.pfnCallback), is 8 bytes of
  code at Delphi's offset, in records packed, aligned and under $A4, and in a record inside another: a routine assigned
  with @ and without, nil, Assigned and @F = nil, calls through the field, its code as a Pointer (@R.Hook, compared with
  one) and its address (@@R.Hook), a Pointer stored back (THook(P), @R.Hook := P), one field assigned and compared with
  another, typed constants, a field read into a variable, a with statement's fields, and Windows calling routines through
  such fields: user32's CallWindowProcW given one, and a rich edit's EM_STREAMIN and EM_STREAMOUT given a TEditStream
  packed as Windows packs it (an aligned one, whose callback is at 16, Windows would read at 12). A field of a procedural
  type without a convention, Pascal's register, is laid out alike in a record not packed. }
type
  HWND = NativeUInt;
  UINT = Cardinal;
  WPARAM = NativeUInt;
  LPARAM = NativeInt;
  THook = function(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): NativeUInt; stdcall;
  TStreamCallback = function(Cookie: NativeUInt; Buffer: PByte; Count: Integer; var Done: Integer): Integer; stdcall;
  TStep = procedure(var N: Integer); cdecl;

  { Winapi.RichEdit's EDITSTREAM packed to 4 bytes, as Windows' headers pack it: the callback at 12. }
  TEditStream = packed record
    Cookie: NativeUInt;
    Error: Integer;
    Callback: TStreamCallback;
  end;
  { Aligned: the callback at 16. }
  TAlignedStream = record
    Cookie: NativeUInt;
    Error: Integer;
    Callback: TStreamCallback;
  end;
  TPackedHook = packed record
    B: Byte;
    Hook: THook;
    C: Byte;
  end;
  PPackedHook = ^TPackedHook;
{$A4}
  TFourHook = record
    Size: Cardinal;
    Hook: THook;
    Flags: Word;
  end;
{$A8}
  { Winapi.CommDlg's way: a field of an anonymous procedural type. }
  TDialog = record
    Size: Cardinal;
    Hook: function(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): NativeUInt stdcall;
    Flags: Word;
  end;
  TOuter = packed record
    B: Byte;
    Inner: TPackedHook;
    Step: TStep;
  end;
  { A procedural type without a convention, Pascal's register: laid out alike in a record not packed. }
  TDouble = function(X: Integer): Integer;
  TPlain = record
    B: Byte;
    Twice: TDouble;
    C: Byte;
  end;

const
  EM_STREAMIN = $0449;
  EM_STREAMOUT = $044A;
  SF_TEXT = 1;
  WS_POPUP = $80000000;

var
  Calls, StreamCalls, Position, N: Integer;
  WrongCookies: Integer;
  Source, Written: AnsiString;
  PH: TPackedHook;
  F4: TFourHook;
  D: TDialog;
  O: TOuter;
  ES: TEditStream;
  AS2: TAlignedStream;
  PR: TPlain;
  Hooks: array[0..1] of TPackedHook;
  PP: PPackedHook;
  H: THook;
  P: Pointer;
  Wnd: HWND;

function CallWindowProcW(Proc: THook; Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LPARAM; stdcall; external 'user32.dll';
function LoadLibraryW(Name: PChar): NativeUInt; stdcall; external 'kernel32.dll';
function CreateWindowExW(ExStyle: Cardinal; ClassName, WindowName: PChar; Style: Cardinal; X, Y, Width, Height: Integer;
  Parent: HWND; Menu, Instance: NativeUInt; Param: Pointer): HWND; stdcall; external 'user32.dll';
function DestroyWindow(Wnd: HWND): LongBool; stdcall; external 'user32.dll';
function SendMessageW(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LPARAM; stdcall; external 'user32.dll';
function GetWindowTextLengthW(Wnd: HWND): Integer; stdcall; external 'user32.dll';

function ShowHook(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): NativeUInt; stdcall;
begin
  Inc(Calls);
  Result := Wnd + Msg * 10 + WParam * 100 + NativeUInt(LParam) * 1000;
end;

procedure Twice(var N: Integer); cdecl;
begin
  N := 2 * N;
end;

function Doubled(X: Integer): Integer;
begin
  Result := 2 * X;
end;

{ The rich edit reads the text from Source, as much as it asks for each time. }
function StreamIn(Cookie: NativeUInt; Buffer: PByte; Count: Integer; var Done: Integer): Integer; stdcall;
var
  I: Integer;
begin
  Inc(StreamCalls);
  if Cookie <> 7 then
    Inc(WrongCookies);
  Done := Length(Source) - Position;
  if Done > Count then
    Done := Count;
  for I := 0 to Done - 1 do
    PAnsiChar(Buffer)[I] := Source[Position + I + 1];
  Inc(Position, Done);
  Result := 0;
end;

{ The rich edit writes its text to Written. }
function StreamOut(Cookie: NativeUInt; Buffer: PByte; Count: Integer; var Done: Integer): Integer; stdcall;
var
  I: Integer;
begin
  if Cookie <> 100 then
    Inc(WrongCookies);
  for I := 0 to Count - 1 do
    Written := Written + PAnsiChar(Buffer)[I];
  Done := Count;
  Result := 0;
end;

const
  Hooked: TFourHook = (Size: 16; Hook: ShowHook; Flags: 3);
  Unhooked: TEditStream = (Cookie: 1; Error: 2; Callback: nil);

{ The offset in a record where its bytes hold a routine's code, -1 where none does. }
function CodeAt(Base: Pointer; Size: Integer; Code: Pointer): Integer;
var
  I: Integer;
begin
  for I := 0 to Size - 8 do
    if PPointer(NativeUInt(Base) + NativeUInt(I))^ = Code then
      Exit(I);
  Result := -1;
end;

begin
  Writeln('Sizes ', SizeOf(THook), ' ', SizeOf(TStreamCallback), ' ', SizeOf(TStep));
  Writeln('Records ', SizeOf(TEditStream), ' ', SizeOf(TAlignedStream), ' ', SizeOf(TPackedHook), ' ', SizeOf(TFourHook), ' ',
    SizeOf(TDialog), ' ', SizeOf(TOuter), ' ', SizeOf(TPlain));
  Writeln('Fields at ', NativeInt(@@ES.Callback) - NativeInt(@ES), ' ', NativeInt(@@AS2.Callback) - NativeInt(@AS2), ' ',
    NativeInt(@@F4.Hook) - NativeInt(@F4), ' ', NativeInt(@@O.Step) - NativeInt(@O), ' ', NativeInt(@PR.C) - NativeInt(@PR));
  Writeln('Zero ',Assigned(PH.Hook), ' ', @PH.Hook = nil, ' ', Assigned(ES.Callback));
  PH.Hook := ShowHook;
  Writeln('Packed ', Assigned(PH.Hook), ' ', @PH.Hook <> nil, ' at ', CodeAt(@PH, SizeOf(PH), @ShowHook), ' C at ',
    NativeInt(@PH.C) - NativeInt(@PH));
  PH.Hook := nil;
  Writeln('Nil ', Assigned(PH.Hook), ' ', CodeAt(@PH, SizeOf(PH), @ShowHook));
  PH.Hook := @ShowHook;
  Writeln('Address ', CodeAt(@PH, SizeOf(PH), @ShowHook), ' ', @PH.Hook = @ShowHook);
  Writeln('Call ', PH.Hook(1, 2, 3, 4), ' calls ', Calls);
  F4.Hook := PH.Hook;
  Writeln('Four ', CodeAt(@F4, SizeOf(F4), @ShowHook), ' ', F4.Hook(5, 6, 7, 8), ' flags at ', NativeInt(@F4.Flags) - NativeInt(@F4), ' ',
    @F4.Hook = @PH.Hook, ' ', @F4.Hook <> @PH.Hook);
  D.Hook := ShowHook;
  Writeln('Dialog ', CodeAt(@D, SizeOf(D), @ShowHook), ' ', D.Hook(0, 0, 0, 1), ' flags at ', NativeInt(@D.Flags) - NativeInt(@D));
  O.Inner.Hook := ShowHook;
  O.Step := Twice;
  N := 21;
  O.Step(N);
  Writeln('Outer ', CodeAt(@O, SizeOf(O), @ShowHook), ' ', CodeAt(@O, SizeOf(O), @Twice), ' ', N, ' ', O.Inner.Hook(9, 0, 0, 0));
  Hooks[1].Hook := ShowHook;
  PP := @Hooks[1];
  Writeln('Elements ', Assigned(Hooks[0].Hook), ' ', Assigned(Hooks[1].Hook), ' ', PP^.Hook(3, 0, 0, 0), ' ', PP.Hook(4, 0, 0, 0));
  P := @PH.Hook;
  Writeln('Pointer ', P = @ShowHook, ' ', @PH.Hook = P, ' ', @AS2.Callback = P);
  AS2.Callback := TStreamCallback(@StreamOut);
  Writeln('Typecast ', CodeAt(@AS2, SizeOf(AS2), @StreamOut));
  PH.Hook := nil;
  @PH.Hook := P;
  Writeln('Pointer back ', PH.Hook(6, 0, 0, 0));
  H := D.Hook;
  Writeln('Variable ', H(7, 0, 0, 0), ' ', Assigned(H));
  PR.Twice := Doubled;
  Writeln('Register ', PR.Twice(21), ' ', Assigned(PR.Twice));
  Writeln('Constants ', CodeAt(@Hooked, SizeOf(Hooked), @ShowHook), ' ', Hooked.Hook(8, 0, 0, 0), ' ', Assigned(Unhooked.Callback),
    ' ', Unhooked.Cookie, ' ', Unhooked.Error);
  Calls := 0;
  Writeln('CallWindowProcW ', CallWindowProcW(PH.Hook, 1, 2, 3, 4), ' ', CallWindowProcW(D.Hook, 4, 3, 2, 1), ' calls ', Calls);
  LoadLibraryW('Msftedit.dll');
  Wnd := CreateWindowExW(0, 'RICHEDIT50W', '', WS_POPUP, 0, 0, 300, 100, 0, 0, 0, nil);
  Writeln('Window ', Wnd <> 0);
  Source := 'Streamed through a packed record';
  with ES do
  begin
    Cookie := 7;
    Error := 0;
    Callback := StreamIn;
  end;
  SendMessageW(Wnd, EM_STREAMIN, SF_TEXT, LPARAM(@ES));
  Writeln('Stream in ', StreamCalls > 0, ' ', Position, ' error ', ES.Error, ' length ', GetWindowTextLengthW(Wnd));
  ES.Cookie := 100;
  ES.Callback := AS2.Callback;
  SendMessageW(Wnd, EM_STREAMOUT, SF_TEXT, LPARAM(@ES));
  Writeln('Stream out [', Written, '] error ', ES.Error);
  Writeln('Wrong cookies ', WrongCookies);
  DestroyWindow(Wnd);
end.

(* Output:
Sizes 8 8 8
Records 20 24 10 16 24 19 24
Fields at 12 16 4 11 16
Zero FALSE TRUE FALSE
Packed TRUE TRUE at 1 C at 9
Nil FALSE -1
Address 1 TRUE
Call 4321 calls 1
Four 4 8765 flags at 12 TRUE FALSE
Dialog 8 1000 flags at 16
Outer 2 11 42 9
Elements FALSE TRUE 3 4
Pointer TRUE TRUE FALSE
Typecast 16
Pointer back 6
Variable 7 TRUE
Register 42 TRUE
Constants 4 8 FALSE 1 2
CallWindowProcW 4321 1234 calls 2
Window TRUE
Stream in TRUE 32 error 0 length 32
Stream out [Streamed through a packed record] error 0
Wrong cookies 0
*)
