program RoutineAddresses;
{ A routine's address as a pointer (TO-DO-PAS "Native Pascal: A Routine's Address as a Pointer"), as Delphi's @Routine
  and Addr(Routine): a native function Windows' libraries call back. kernel32's EnumSystemCodePagesW calls a routine for
  each code page; msvcrt's qsort orders an array through a comparison of var parameters (pointers to the system) and one
  of objects; CreateThread starts threads on a routine, each with its own thread variable, as threadvar makes it, and
  its exit code its result. The address of a routine is the same each time it is taken. }
type
  TItem = class
    Name: string;
    Rank: Integer;
    constructor Create(const AName: string; ARank: Integer);
  end;

threadvar
  Counter: Integer;

var
  Handles: array[0..2] of THandle;
  Codes: array[0..2] of Cardinal;
  Numbers: array[0..5] of Integer;
  Items: array[0..2] of TItem;
  I, Pages: Integer;
  HasUtf8: Boolean;

function CreateThread(Security: Pointer; StackSize: NativeUInt; Start: Pointer; Parameter: Pointer; Flags: Cardinal; ThreadId: PCardinal): THandle; stdcall; external 'kernel32.dll';
function WaitForSingleObject(Handle: THandle; Milliseconds: Cardinal): Cardinal; stdcall; external 'kernel32.dll';
function GetExitCodeThread(Handle: THandle; Code: PCardinal): LongBool; stdcall; external 'kernel32.dll';
function CloseHandle(Handle: THandle): LongBool; stdcall; external 'kernel32.dll';
function EnumSystemCodePagesW(Callback: Pointer; Flags: Cardinal): LongBool; stdcall; external 'kernel32.dll';
procedure qsort(Base: Pointer; Count, Size: NativeUInt; Compare: Pointer); cdecl; external 'msvcrt.dll';

constructor TItem.Create(const AName: string; ARank: Integer);
begin
  Name := AName;
  Rank := ARank;
end;

function Count(Parameter: Pointer): Cardinal; stdcall;
var
  J: Integer;
begin
  for J := 1 to 1000 do
    Inc(Counter);
  Result := Counter + Cardinal(NativeUInt(Parameter));
end;

function CompareNumbers(var A, B: Integer): Integer; cdecl;
begin
  Result := A - B;
end;

{ qsort gives the addresses of the elements, which are object references. }
function CompareItems(A, B: PPointer): Integer; cdecl;
begin
  Result := TItem(A^).Rank - TItem(B^).Rank;
end;

{ Windows' TRUE, 1, to go on: EnumSystemCodePagesW stops at a LongBool's True, which is -1 (TO-DO-PAS "Native Pascal:
  ByteBool, WordBool and LongBool's True as All Ones"), as with dcc64. }
function CodePage(Text: PWideChar): Integer; stdcall;
var
  S: string;
begin
  S := Text;
  Inc(Pages);
  if S = '65001' then
    HasUtf8 := True;
  Result := 1;
end;

function Twice(P: Pointer): Pointer;
begin
  Result := P;
end;

begin
  Counter := 5;
  for I := 0 to High(Handles) do
    Handles[I] := CreateThread(nil, 0, @Count, Pointer(I * 10), 0, nil);
  for I := 0 to High(Handles) do
  begin
    WaitForSingleObject(Handles[I], 10000);
    GetExitCodeThread(Handles[I], @Codes[I]);
    CloseHandle(Handles[I]);
  end;
  WriteLn('threads: ', Codes[0], ' ', Codes[1], ' ', Codes[2], ', the main thread''s counter ', Counter);

  Numbers[0] := 5; Numbers[1] := -2; Numbers[2] := 9; Numbers[3] := 0; Numbers[4] := 7; Numbers[5] := 3;
  qsort(@Numbers[0], Length(Numbers), SizeOf(Integer), Addr(CompareNumbers));
  Write('sorted:');
  for I := 0 to High(Numbers) do
    Write(' ', Numbers[I]);
  WriteLn;
  Items[0] := TItem.Create('third', 3);
  Items[1] := TItem.Create('first', 1);
  Items[2] := TItem.Create('second', 2);
  qsort(@Items[0], Length(Items), SizeOf(TItem), @CompareItems);
  WriteLn('items: ', Items[0].Name, ' ', Items[1].Name, ' ', Items[2].Name);
  for I := 0 to High(Items) do
    Items[I].Free;

  EnumSystemCodePagesW(@CodePage, 1);
  WriteLn('code pages: ', Pages > 10, ' ', HasUtf8);
  WriteLn('the same address: ', Addr(CodePage) = @CodePage, ' ', Twice(@Count) = @Count, ' ', @Count <> @CodePage);
end.
(* Output:
threads: 1000 1010 1020, the main thread's counter 5
sorted: -2 0 3 5 7 9
items: first second third
code pages: TRUE TRUE
the same address: TRUE TRUE TRUE
*)
