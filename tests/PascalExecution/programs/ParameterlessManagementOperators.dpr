program ParameterlessManagementOperators;
{ A record's class operators Initialize and Finalize declared without parameters (TO-DO-PAS "Native Pascal: Initialize
  and Finalize Operators Without Parameters, as dcc64"; the Language Reference's section 16, item 248, removed), which
  dcc64 37.0 takes as methods of the record, its Self the record they begin or end, its fields named bare in them, and
  calls where it calls those with a parameter: a local, one of a record holding one, a value parameter's copy (no const
  parameter's), a function's result, a static array's elements, Initialize and Finalize of a variable, a dynamic array's
  elements, a class's field, New and Dispose, a global when the program starts and ends; beside one with a parameter in
  the same record (each order), in a record holding one whose own have parameters, and in a generic record; IsManagedType
  True. Init and Fin are the operators, with the record's serial number. Written for these checks; dcc64 37.0's output
  at -O0 and -O2. }
{$APPTYPE CONSOLE}

type
  TR = record
    V: Integer;
    class operator Initialize;
    class operator Finalize;
  end;

  THolder = record
    N: Integer;
    R: TR;
  end;

  TC = class
    F: TR;
  end;

  PR = ^TR;

  TMix = record
    V: Integer;
    class operator Initialize(out Dest: TMix);
    class operator Finalize;
  end;

  TMix2 = record
    V: Integer;
    class operator Initialize;
    class operator Finalize(var Dest: TMix2);
  end;

  TOuter = record
    A: TR;
    W: Integer;
    class operator Initialize(out Dest: TOuter);
    class operator Finalize(var Dest: TOuter);
  end;

  TG<T> = record
    V: Integer;
    Item: T;
    class operator Initialize;
    class operator Finalize;
  end;

var
  Serial: Integer;

class operator TR.Initialize;
begin
  Inc(Serial);
  V := Serial;
  WriteLn('  Init ', V);
end;

class operator TR.Finalize;
begin
  WriteLn('  Fin ', Self.V);
end;

class operator TMix.Initialize(out Dest: TMix);
begin
  Inc(Serial);
  Dest.V := Serial;
  WriteLn('  Mix Init ', Dest.V);
end;

class operator TMix.Finalize;
begin
  WriteLn('  Mix Fin ', V);
end;

class operator TMix2.Initialize;
begin
  Inc(Serial);
  V := Serial;
  WriteLn('  Mix2 Init ', V);
end;

class operator TMix2.Finalize(var Dest: TMix2);
begin
  WriteLn('  Mix2 Fin ', Dest.V);
end;

class operator TOuter.Initialize(out Dest: TOuter);
begin
  Dest.W := 100 + Dest.A.V;
  WriteLn('  Outer Init ', Dest.W);
end;

class operator TOuter.Finalize(var Dest: TOuter);
begin
  WriteLn('  Outer Fin ', Dest.W);
end;

class operator TG<T>.Initialize;
begin
  Inc(Serial);
  V := Serial;
  Item := Default(T);
  WriteLn('  G Init ', V);
end;

class operator TG<T>.Finalize;
begin
  WriteLn('  G Fin ', V);
end;

procedure Local;
var
  R: TR;
begin
  WriteLn(' in Local ', R.V);
end;

procedure Holder;
var
  H: THolder;
begin
  H.N := 5;
  WriteLn(' in Holder ', H.R.V);
end;

procedure ByValue(R: TR);
begin
  WriteLn(' in ByValue ', R.V);
end;

procedure ByConst(const R: TR);
begin
  WriteLn(' in ByConst ', R.V);
end;

function Make: TR;
begin
  WriteLn(' in Make ', Result.V);
  Result.V := 70;
end;

procedure Assigning;
var
  A, B: TR;
begin
  WriteLn(' assign ', A.V, ' ', B.V);
  B := A;
  WriteLn(' B ', B.V);
end;

procedure StaticArray;
var
  S: array[0..1] of TR;
begin
  WriteLn(' in StaticArray ', S[0].V, ' ', S[1].V);
end;

procedure Calls;
var
  R: TR;
begin
  WriteLn(' Initialize(R)');
  Initialize(R);
  WriteLn(' Finalize(R)');
  Finalize(R);
  WriteLn(' end of Calls');
end;

procedure Mixed;
var
  M: TMix;
  M2: TMix2;
  O: TOuter;
begin
  WriteLn(' in Mixed ', M.V, ' ', M2.V, ' ', O.A.V, ' ', O.W);
end;

procedure Generic;
var
  GI: TG<Integer>;
  GS: TG<string>;
begin
  GS.Item := 'x';
  WriteLn(' in Generic ', GI.V, ' ', GS.V, ' ', GS.Item);
end;

var
  G: TR;
  A: array of TR;
  O: TC;
  P: PR;
  X: TR;
begin
  WriteLn('start ', G.V, ' ', X.V);
  WriteLn('IsManagedType ', IsManagedType(TR), ' ', IsManagedType(THolder), ' ', IsManagedType(TMix), ' ',
    IsManagedType(TMix2), ' ', IsManagedType(TG<Integer>));
  WriteLn('Local');
  Local;
  WriteLn('Holder');
  Holder;
  WriteLn('ByValue');
  ByValue(G);
  WriteLn('ByConst');
  ByConst(G);
  WriteLn('Make');
  X := Make;
  WriteLn('X ', X.V);
  WriteLn('Assigning');
  Assigning;
  WriteLn('StaticArray');
  StaticArray;
  WriteLn('Calls');
  Calls;
  WriteLn('SetLength');
  SetLength(A, 2);
  WriteLn('elements ', A[0].V, ' ', A[1].V);
  WriteLn('nil');
  A := nil;
  WriteLn('Create');
  O := TC.Create;
  WriteLn('field ', O.F.V);
  WriteLn('Free');
  O.Free;
  WriteLn('New');
  New(P);
  WriteLn('pointed ', P^.V);
  WriteLn('Dispose');
  Dispose(P);
  WriteLn('Mixed');
  Mixed;
  WriteLn('Generic');
  Generic;
  WriteLn('end');
end.

(* Output:
  Init 1
  Init 2
start 1 2
IsManagedType TRUE TRUE TRUE TRUE TRUE
Local
  Init 3
 in Local 3
  Fin 3
Holder
  Init 4
 in Holder 4
  Fin 4
ByValue
  Init 5
 in ByValue 1
  Fin 1
ByConst
 in ByConst 1
Make
  Init 6
 in Make 6
  Fin 70
X 70
Assigning
  Init 7
  Init 8
 assign 7 8
 B 7
  Fin 7
  Fin 7
StaticArray
  Init 9
  Init 10
 in StaticArray 9 10
  Fin 9
  Fin 10
Calls
  Init 11
 Initialize(R)
  Init 12
 Finalize(R)
  Fin 12
 end of Calls
  Fin 12
SetLength
  Init 13
  Init 14
elements 13 14
nil
  Fin 13
  Fin 14
Create
  Init 15
field 15
Free
  Fin 15
New
  Init 16
pointed 16
Dispose
  Fin 16
Mixed
  Mix Init 17
  Mix2 Init 18
  Init 19
  Outer Init 119
 in Mixed 17 18 19 119
  Outer Fin 119
  Fin 19
  Mix2 Fin 18
  Mix Fin 17
Generic
  G Init 20
  G Init 21
 in Generic 20 21 x
  G Fin 21
  G Fin 20
end
  Fin 1
  Fin 70
*)
