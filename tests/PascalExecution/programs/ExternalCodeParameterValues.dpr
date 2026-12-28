program ExternalCodeParameterValues;
{ An external routine with a parameter of a plain procedural type as a procedural value, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: An External Routine With a Procedural Parameter as a Procedural Value, as Delphi"): msvcrt's qsort, of a
  comparer of TCompare, declared here, and Winapi.Windows' SetWindowsHookEx and SetAbortProc, of TFNHookProc and
  TFNAbortProc, given to variables of their procedural types (as a routine and as @ and its name), to a typed constant,
  to a record's field, to a parameter and as a function's result, and called through them with a routine, @ and its
  name, a variable or a parameter of the parameter's type, a typed constant of it or nil as the procedural argument,
  which the routine is given as its code: qsort calls the comparer, Windows calls the thread's message hook for a
  message posted to the thread. @V of such a variable is the routine's address. The output is dcc64's. }
{$APPTYPE CONSOLE}
uses
  Winapi.Windows;

type
  TCompare = function(A, B: Pointer): Integer; cdecl;
  TSort = procedure(Base: Pointer; Count, Width: NativeUInt; Compare: TCompare); cdecl;
  TSetHook = function(idHook: Integer; lpfn: TFNHookProc; hmod: HINST; dwThreadId: DWORD): HHOOK; stdcall;
  TSetAbort = function(DC: HDC; lpAbortProc: TFNAbortProc): Integer; stdcall;
  TSorter = record
    Sort: TSort;
    Name: string;
  end;

procedure qsort(Base: Pointer; Count, Width: NativeUInt; Compare: TCompare); cdecl; external 'msvcrt.dll';

var
  Hook: HHOOK;
  Hooked: Integer;
  HookedMessage: UINT;
  Compared: Integer;

function Ascending(A, B: Pointer): Integer; cdecl;
begin
  Inc(Compared);
  Result := PInteger(A)^ - PInteger(B)^;
end;

function Descending(A, B: Pointer): Integer; cdecl;
begin
  Inc(Compared);
  Result := PInteger(B)^ - PInteger(A)^;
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

function AbortProc(Prn: HDC; Error: Integer): BOOL; stdcall;
begin
  Result := Error = 0;
end;

{ A message posted to the thread and taken from its queue, which the thread's message hook sees. }
function Posted(Number: UINT): Boolean;
var
  Msg: TMsg;
begin
  Result := PostMessage(0, Number, 0, 0) and PeekMessage(Msg, 0, Number, Number, PM_REMOVE);
end;

procedure Fill(var A: array of Integer);
begin
  A[0] := 3;
  A[1] := 1;
  A[2] := 4;
  A[3] := 1;
  A[4] := 5;
end;

procedure Show(const A: array of Integer);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    Write(A[I], ' ');
  WriteLn('compared ', Compared > 0);
  Compared := 0;
end;

procedure SortThrough(Sort: TSort; Compare: TCompare);
var
  A: array[0..4] of Integer;
begin
  Fill(A);
  Sort(@A[0], 5, SizeOf(Integer), Compare);
  Show(A);
end;

function Sorter: TSort;
begin
  Result := qsort;
end;

const
  SortConst: TSort = qsort;
  HookConst: TFNHookProc = GetMsgHook;

var
  Sort: TSort;
  Compare: TCompare;
  R: TSorter;
  SetHook: TSetHook;
  SetAbort: TSetAbort;
  HookVar: TFNHookProc;
  AbortVar: TFNAbortProc;
  A: array[0..4] of Integer;
  Message: TMsg;
  DC: HDC;
begin
  Sort := qsort;
  WriteLn(Assigned(Sort), ' ', @Sort = @qsort);
  Fill(A);
  Sort(@A[0], 5, SizeOf(Integer), Ascending);
  Show(A);
  Sort(@A[0], 5, SizeOf(Integer), @Descending);
  Show(A);
  Compare := Ascending;
  Sort(@A[0], 5, SizeOf(Integer), Compare);
  Show(A);
  SortThrough(Sort, Descending);
  SortThrough(qsort, Ascending);
  Sort := @qsort;
  WriteLn(@Sort = @qsort);
  Fill(A);
  SortConst(@A[0], 5, SizeOf(Integer), Descending);
  Show(A);
  WriteLn(@SortConst = @qsort);
  R.Sort := qsort;
  R.Name := 'qsort';
  Fill(A);
  R.Sort(@A[0], 5, SizeOf(Integer), Ascending);
  Show(A);
  WriteLn(@R.Sort = @qsort, ' ', R.Name);
  Fill(A);
  Sorter()(@A[0], 5, SizeOf(Integer), Descending);
  Show(A);

  PeekMessage(Message, 0, 0, 0, PM_NOREMOVE);
  SetHook := SetWindowsHookEx;
  WriteLn(Assigned(SetHook), ' ', @SetHook = @SetWindowsHookEx);
  Hook := SetHook(WH_GETMESSAGE, GetMsgHook, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0401), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  Hook := SetHook(WH_GETMESSAGE, @GetMsgHook, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0402), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  HookVar := GetMsgHook;
  Hook := SetHook(WH_GETMESSAGE, HookVar, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0403), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  Hook := SetHook(WH_GETMESSAGE, HookConst, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0404), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  Hook := SetHook(WH_GETMESSAGE, nil, 0, GetCurrentThreadId);
  WriteLn(Hook <> 0, ' ', Posted($0405), ' ', Hooked);

  DC := CreateCompatibleDC(0);
  SetAbort := SetAbortProc;
  AbortVar := AbortProc;
  WriteLn(@SetAbort = @SetAbortProc, ' ', SetAbort(DC, AbortProc), ' ', SetAbort(DC, @AbortProc), ' ', SetAbort(DC, AbortVar),
    ' ', SetAbort(DC, nil));
  DeleteDC(DC);
end.

(* Output:
TRUE TRUE
1 1 3 4 5 compared TRUE
5 4 3 1 1 compared TRUE
1 1 3 4 5 compared TRUE
5 4 3 1 1 compared TRUE
1 1 3 4 5 compared TRUE
TRUE
5 4 3 1 1 compared TRUE
TRUE
1 1 3 4 5 compared TRUE
TRUE qsort
5 4 3 1 1 compared TRUE
TRUE TRUE
TRUE TRUE 1 1025 TRUE
TRUE TRUE 2 1026 TRUE
TRUE TRUE 3 1027 TRUE
TRUE TRUE 4 1028 TRUE
FALSE TRUE 4
TRUE -1 -1 -1 -1
*)
