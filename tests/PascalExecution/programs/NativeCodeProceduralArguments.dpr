program NativeCodeProceduralArguments;
{ A procedural value made of native code (GetProcAddress's, a Pointer cast to the type, an external routine's address or
  a routine's of the program's, a record's field of a procedural type of native code) whose type has a parameter of a
  plain procedural type is called with a routine's name, @ and its name, a variable, a Pointer cast to the parameter's type,
  native code or nil as that argument, and gives it the routine's code, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal:
  A Routine's Address Taking a Routine's Code for a Plain Procedural Parameter, as Delphi"): msvcrt's qsort calls the
  comparer, Windows calls the thread's message hook for a message posted to the thread; a routine of the program's whose
  address is taken is given the code and calls it, its @F the routine's address, Assigned(F) False for nil, F kept after
  the call; a method pointer made of a TMethod whose Code is such an address gives the routine its argument's code too, its
  Data as the first parameter. The output is dcc64's at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  Winapi.Windows;

type
  TCompare = function(A, B: Pointer): Integer; cdecl;
  TSort = procedure(Base: Pointer; Num, Width: NativeUInt; Compare: TCompare); cdecl;
  TSortMethod = procedure(Num, Width: NativeUInt; Compare: TCompare) of object; cdecl;
  TSetHook = function(idHook: Integer; lpfn: TFNHookProc; hmod: HINST; dwThreadId: DWORD): HHOOK; stdcall;
  TIntFunc = function(X: Integer): Integer;
  TApply = function(X: Integer; F: TIntFunc): Integer;
  TApplyMethod = function(F: TIntFunc): Integer of object;
  TCallMethod = function(X: Integer): Integer of object;
  TPass = procedure(F: TIntFunc; const Title: string);
  TPassConst = procedure(const F: TIntFunc; const Title: string);
  TSorter = record
    Sort: TSort;
    Name: string;
  end;

procedure qsort(Base: Pointer; Num, Width: NativeUInt; Compare: TCompare); cdecl; external 'msvcrt.dll';

var
  A: array[0..4] of Integer;
  Calls: Integer;
  Hook: HHOOK;
  Hooked: Integer;
  HookedMessage: UINT;
  Kept: TIntFunc;

function Ascending(A, B: Pointer): Integer; cdecl;
begin
  Inc(Calls);
  Result := PInteger(A)^ - PInteger(B)^;
end;

function Descending(A, B: Pointer): Integer; cdecl;
begin
  Inc(Calls);
  Result := PInteger(B)^ - PInteger(A)^;
end;

procedure Fill;
begin
  A[0] := 5; A[1] := 3; A[2] := 4; A[3] := 1; A[4] := 2;
  Calls := 0;
end;

procedure Show(const Title: string);
var
  I: Integer;
begin
  Write(Title, ':');
  for I := 0 to 4 do
    Write(' ', A[I]);
  WriteLn(' (', Calls > 0, ')');
end;

{ A sort of the program's own, of TSort's parameters: an insertion sort through Compare. }
procedure MySort(Base: Pointer; Num, Width: NativeUInt; Compare: TCompare); cdecl;
var
  I, J: NativeUInt;
  T: Integer;
  P: PInteger;
begin
  WriteLn('  MySort: assigned ', Assigned(Compare), ', ascending ', @Compare = @Ascending,
    ', descending ', @Compare = @Descending);
  if not Assigned(Compare) then
    Exit;
  P := Base;
  for I := 1 to Num - 1 do
  begin
    J := I;
    while (J > 0) and (Compare(@PInteger(NativeUInt(P) + (J - 1) * Width)^, @PInteger(NativeUInt(P) + J * Width)^) > 0) do
    begin
      T := PInteger(NativeUInt(P) + (J - 1) * Width)^;
      PInteger(NativeUInt(P) + (J - 1) * Width)^ := PInteger(NativeUInt(P) + J * Width)^;
      PInteger(NativeUInt(P) + J * Width)^ := T;
      Dec(J);
    end;
  end;
end;

function GetMsgHook(nCode: Integer; wParam: WPARAM; lParam: LPARAM): LRESULT; stdcall;
begin
  Result := CallNextHookEx(Hook, nCode, wParam, lParam);
  if (nCode >= 0) and (PMsg(lParam)^.message >= $0401) then
  begin
    Inc(Hooked);
    HookedMessage := PMsg(lParam)^.message;
  end;
end;

{ A message posted to the thread and taken from its queue, which the thread's message hook sees. }
function Posted(Number: UINT): Boolean;
var
  Msg: TMsg;
begin
  Result := PostMessage(0, Number, 0, 0) and PeekMessage(Msg, 0, Number, Number, PM_REMOVE);
end;

function Twice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function Thrice(X: Integer): Integer;
begin
  Result := X * 3;
end;

function Apply(X: Integer; F: TIntFunc): Integer;
begin
  WriteLn('  Apply: ', @F = @Twice);
  Result := F(F(X));
end;

function CallFirst(F: TIntFunc; X: Integer): Integer;
begin
  WriteLn('  CallFirst: ', @F = @Twice);
  Result := F(X);
end;

procedure Pass(F: TIntFunc; const Title: string);
begin
  WriteLn('  ', Title, ': ', Assigned(F), ' ', @F = @Twice, ' ', @F = @Thrice);
  if Assigned(F) then
    WriteLn('  ', F(7));
  Kept := F;
end;

procedure PassConst(const F: TIntFunc; const Title: string);
begin
  WriteLn('  ', Title, ': ', Assigned(F), ' ', @F = @Twice, ' ', @F = @Thrice);
  if Assigned(F) then
    WriteLn('  ', F(7));
end;

procedure NativeCode;
var
  H: HMODULE;
  Sort: TSort;
  P: Pointer;
  C: TCompare;
  R: TSorter;
begin
  H := LoadLibrary('msvcrt.dll');
  Sort := GetProcAddress(H, 'qsort');
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), Ascending);
  Show('GetProcAddress, a routine');
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), @Descending);
  Show('GetProcAddress, an address');
  C := Ascending;
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), C);
  Show('GetProcAddress, a variable');
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), TCompare(@Descending));
  Show('GetProcAddress, a pointer cast');
  P := GetProcAddress(H, 'qsort');
  Fill;
  TSort(P)(@A[0], 5, SizeOf(Integer), Ascending);
  Show('a pointer cast');
  P := @qsort;
  Fill;
  TSort(P)(@A[0], 5, SizeOf(Integer), Descending);
  Show('an external routine''s address');
  R.Sort := GetProcAddress(H, 'qsort');
  R.Name := 'qsort';
  Fill;
  R.Sort(@A[0], 5, SizeOf(Integer), Ascending);
  Show('a record''s field');
end;

procedure Hooks;
var
  P: Pointer;
  SetHook: TSetHook;
  Message: TMsg;
begin
  PeekMessage(Message, 0, 0, 0, PM_NOREMOVE);
  P := @SetWindowsHookEx;
  Hook := TSetHook(P)(WH_GETMESSAGE, GetMsgHook, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0401), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  SetHook := GetProcAddress(GetModuleHandle('user32.dll'), 'SetWindowsHookExW');
  Hook := SetHook(WH_GETMESSAGE, @GetMsgHook, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0402), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
end;

procedure PascalCode;
var
  Sort: TSort;
  P: Pointer;
  C: TCompare;
  R: TSorter;
begin
  P := @MySort;
  Fill;
  TSort(P)(@A[0], 5, SizeOf(Integer), Ascending);
  Show('MySort cast, a routine');
  Sort := P;
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), @Descending);
  Show('MySort, an address');
  C := Ascending;
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), C);
  Show('MySort, a variable');
  C := TCompare(@Descending);
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), C);
  Show('MySort, a variable of a pointer cast');
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), nil);
  Show('MySort, nil');
  Fill;
  Sort(@A[0], 5, SizeOf(Integer), TCompare(GetProcAddress(GetModuleHandle('msvcrt.dll'), 'strcmp')));
  Show('MySort, native code');
  R.Sort := @MySort;
  R.Name := 'MySort';
  Fill;
  R.Sort(@A[0], 5, SizeOf(Integer), Descending);
  Show('MySort, a record''s field');
end;

procedure Passed;
var
  P: Pointer;
  F: TIntFunc;
begin
  WriteLn(TApply(@Apply)(5, Twice));
  P := @Pass;
  TPass(P)(Twice, 'routine');
  TPass(P)(@Thrice, 'address');
  F := Twice;
  TPass(P)(F, 'variable');
  TPass(P)(nil, 'nil');
  TPass(P)(TIntFunc(@Thrice), 'pointer cast');
  P := @PassConst;
  TPassConst(P)(Twice, 'const routine');
  F := Thrice;
  TPassConst(P)(F, 'const variable');
  P := @Pass;
  TPass(P)(Thrice, 'kept');
  WriteLn(Kept(10), ' ', @Kept = @Thrice);
end;

procedure Methods;
var
  M: TMethod;
begin
  M.Code := @Apply;
  M.Data := Pointer(7);
  WriteLn(TApplyMethod(M)(Twice));
  M.Code := @CallFirst;
  M.Data := @Twice;
  WriteLn(TCallMethod(M)(5));
  M.Code := @qsort;
  M.Data := @A[0];
  Fill;
  TSortMethod(M)(5, SizeOf(Integer), Ascending);
  Show('qsort as a method');
end;

begin
  WriteLn('-- NativeCode');
  NativeCode;
  WriteLn('-- Hooks');
  Hooks;
  WriteLn('-- PascalCode');
  PascalCode;
  WriteLn('-- Passed');
  Passed;
  WriteLn('-- Methods');
  Methods;
  WriteLn('-- end');
end.

(* Output:
-- NativeCode
GetProcAddress, a routine: 1 2 3 4 5 (TRUE)
GetProcAddress, an address: 5 4 3 2 1 (TRUE)
GetProcAddress, a variable: 1 2 3 4 5 (TRUE)
GetProcAddress, a pointer cast: 5 4 3 2 1 (TRUE)
a pointer cast: 1 2 3 4 5 (TRUE)
an external routine's address: 5 4 3 2 1 (TRUE)
a record's field: 1 2 3 4 5 (TRUE)
-- Hooks
TRUE TRUE 1 1025 TRUE
TRUE TRUE 2 1026 TRUE
-- PascalCode
  MySort: assigned TRUE, ascending TRUE, descending FALSE
MySort cast, a routine: 1 2 3 4 5 (TRUE)
  MySort: assigned TRUE, ascending FALSE, descending TRUE
MySort, an address: 5 4 3 2 1 (TRUE)
  MySort: assigned TRUE, ascending TRUE, descending FALSE
MySort, a variable: 1 2 3 4 5 (TRUE)
  MySort: assigned TRUE, ascending FALSE, descending TRUE
MySort, a variable of a pointer cast: 5 4 3 2 1 (TRUE)
  MySort: assigned FALSE, ascending FALSE, descending FALSE
MySort, nil: 5 3 4 1 2 (FALSE)
  MySort: assigned TRUE, ascending FALSE, descending FALSE
MySort, native code: 1 2 3 4 5 (FALSE)
  MySort: assigned TRUE, ascending FALSE, descending TRUE
MySort, a record's field: 5 4 3 2 1 (TRUE)
-- Passed
  Apply: TRUE
20
  routine: TRUE TRUE FALSE
  14
  address: TRUE FALSE TRUE
  21
  variable: TRUE TRUE FALSE
  14
  nil: FALSE FALSE FALSE
  pointer cast: TRUE FALSE TRUE
  21
  const routine: TRUE TRUE FALSE
  14
  const variable: TRUE FALSE TRUE
  21
  kept: TRUE FALSE TRUE
  21
30 TRUE
-- Methods
  Apply: TRUE
28
  CallFirst: TRUE
10
qsort as a method: 1 2 3 4 5 (TRUE)
-- end
*)
