program PrecompiledRoutineNames;

// A procedure's name assigned to a record or a dynamic array, or given to a dynamic array's parameter, and a routine's
// given to a procedural type it does not fit, as dcc64 37.0 names it in its E2010 (TO-DO-PAS "Native Pascal: Precompiled
// Units' Routines Named in Messages"): a precompiled unit's routine, the run-time library's, by its unit, its class and its
// name, System's without the unit ('Randomize', 'Move', 'TObject.Free', 'System.SysUtils.Abort', 'System.SysUtils.Now',
// 'System.Classes.TThread.Yield', 'Winapi.Windows.Sleep'); a unit's compiled with the program 'Procedure'; a method of an
// object, a class method, 'Procedure of object' wherever they are declared. Beep, Windows' function of parameters after
// System.SysUtils, and Move are E2035 where they are called.

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, Winapi.Windows, PrecompiledRoutineNamesUnit;

type
  TRec = record
    X: Integer;
  end;
  TInts = array of Integer;
  TMeth = procedure of object;
  TFunc0 = function: Integer;
  TRefF = reference to function: Integer;
  TProc0 = procedure;

procedure TakeDyn(const A: TInts);
begin
end;

procedure TakeRec(const R: TRec);
begin
end;

var
  R: TRec;
  A: TInts;
  I: Integer;
  O: TObject;
  L: TList;
  U: TU;
  M: TMeth;
  F: TFunc0;
  RF: TRefF;
  P: TProc0;
begin
  R := Randomize;
  R := Beep;
  R := Abort;
  R := Move;
  R := Sleep;
  R := O.Free;
  R := L.Clear;
  R := TObject.Free;
  R := TThread.Yield;
  R := UP;
  R := UP1;
  R := U.M;
  R := TU.CM;
  A := Beep;
  A := Randomize;
  A := Abort;
  TakeDyn(Beep);
  TakeDyn(Randomize);
  TakeDyn(TObject.Free);
  R := ExitProcess;
  R := System.Randomize;
  R := System.SysUtils.Abort;
  I := Move;
  TakeRec(Move);
  F := Randomize;
  F := Abort;
  RF := Abort;
  F := TThread.Yield;
  M := TObject.Free;
  F := O.Free;
  M := Abort;
  F := UP;
  M := TU.M;
  P := Now;
  P := Date;
end.
