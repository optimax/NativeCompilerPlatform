program RuntimeCodeFields;
{ A plain procedural value made at run time given to native code as its code, as dcc64 37.0 gives it (TO-DO-PAS "Native
  Pascal: A Run-Time Procedural Value Stored in a Native Code Field"): stored in a record's field of a procedural type of
  native code (R.Hook := P of a variable, a parameter, a const parameter, an element, a function's result, nil, a value
  of GetProcAddress, another such field's, a class's record's, in a with statement, a packed record's), which Windows'
  CallWindowProc then calls and Pascal calls through the field; given to an external routine's procedural parameter
  (msvcrt's qsort of a variable and of a parameter); written where an ordinal is (TProc(N) := F) and called from there. }
uses Winapi.Windows;
type
  TWndHook = function(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LRESULT; stdcall;
  TCmp = function(A, B: Pointer): Integer; cdecl;
  TProc = procedure;
  THolder = record
    Tag: Integer;
    Hook: TWndHook;
  end;
  TPackedHolder = packed record
    B: Byte;
    Cmp: TCmp;
  end;
  TBox = class
    Holder: THolder;
  end;

procedure qsort(Base: Pointer; Count, Size: NativeUInt; Compare: TCmp); cdecl; external 'msvcrt.dll';

function First(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LRESULT; stdcall;
begin
  WriteLn('First ', Msg, ' ', WParam, ' ', LParam);
  Result := LRESULT(Msg) + LRESULT(WParam) + LParam;
end;

function Second(Wnd: HWND; Msg: UINT; WParam: WPARAM; LParam: LPARAM): LRESULT; stdcall;
begin
  WriteLn('Second ', Msg);
  Result := -1;
end;

function Ascending(A, B: Pointer): Integer; cdecl;
begin
  Result := PInteger(A)^ - PInteger(B)^;
end;

function Descending(A, B: Pointer): Integer; cdecl;
begin
  Result := PInteger(B)^ - PInteger(A)^;
end;

procedure Hello; begin WriteLn('Hello') end;

function Choose(N: Integer): TWndHook;
begin
  if N = 1 then Result := First else Result := Second;
end;

procedure Store(var H: THolder; Hook: TWndHook);
begin
  H.Hook := Hook;
end;

procedure StoreConst(var H: THolder; const Hook: TWndHook);
begin
  H.Hook := Hook;
end;

procedure SortWith(var A: array of Integer; C: TCmp);
begin
  qsort(@A[0], Length(A), SizeOf(Integer), C);
end;

procedure WriteInts(const A: array of Integer);
var
  I: Integer;
begin
  for I := 0 to High(A) do Write(A[I], ' ');
  WriteLn;
end;

var
  H, H2: THolder;
  P: TWndHook;
  PH: TPackedHolder;
  C: TCmp;
  Box: TBox;
  X, Y: Integer;
  Arr: array[0..1] of TWndHook;
  A: array[0..4] of Integer = (3, 1, 4, 1, 5);
  N: NativeInt;
  F: TProc;

begin
  P := First;
  H.Hook := P;
  WriteLn(CallWindowProc(@H.Hook, 0, 1, 2, 3));
  WriteLn(H.Hook(0, 4, 5, 6));
  WriteLn(@H.Hook = @First, ' ', Assigned(H.Hook));
  P := Second;
  H.Hook := P;
  WriteLn(CallWindowProc(@H.Hook, 0, 7, 0, 0));
  P := nil;
  H.Hook := P;
  WriteLn(Assigned(H.Hook), ' ', @H.Hook = nil);
  Store(H, First);
  WriteLn(CallWindowProc(@H.Hook, 0, 10, 20, 30));
  StoreConst(H, Second);
  WriteLn(CallWindowProc(@H.Hook, 0, 11, 0, 0));
  H.Hook := Choose(1);
  WriteLn(CallWindowProc(@H.Hook, 0, 12, 1, 1));
  P := TWndHook(GetProcAddress(GetModuleHandle('user32.dll'), 'DefWindowProcW'));
  H.Hook := P;
  WriteLn(@H.Hook = GetProcAddress(GetModuleHandle('user32.dll'), 'DefWindowProcW'));
  P := First;
  H2.Hook := P;
  H.Hook := H2.Hook;
  WriteLn(CallWindowProc(@H.Hook, 0, 13, 0, 0));
  C := Ascending;
  PH.Cmp := C;
  X := 5; Y := 3;
  WriteLn(PH.Cmp(@X, @Y));
  Box := TBox.Create;
  P := First;
  Box.Holder.Hook := P;
  WriteLn(CallWindowProc(@Box.Holder.Hook, 0, 14, 0, 0));
  Box.Free;
  Arr[0] := Second;
  Arr[1] := First;
  H.Hook := Arr[1];
  WriteLn(CallWindowProc(@H.Hook, 0, 15, 0, 0));
  with H do
  begin
    P := Second;
    Hook := P;
  end;
  WriteLn(CallWindowProc(@H.Hook, 0, 16, 0, 0));
  qsort(@A[0], 5, SizeOf(Integer), C);
  WriteInts(A);
  SortWith(A, Descending);
  WriteInts(A);
  C := Ascending;
  SortWith(A, C);
  WriteInts(A);
  F := Hello;
  TProc(N) := F;
  WriteLn(N <> 0, ' ', Pointer(N) = @Hello);
  TProc(N)();
end.

(* Output:
First 1 2 3
6
First 4 5 6
15
TRUE TRUE
Second 7
-1
FALSE TRUE
First 10 20 30
60
Second 11
-1
First 12 1 1
14
TRUE
First 13 0 0
13
2
First 14 0 0
14
First 15 0 0
15
Second 16
-1
1 1 3 4 5 
5 4 3 1 1 
1 1 3 4 5 
TRUE TRUE
Hello
*)
