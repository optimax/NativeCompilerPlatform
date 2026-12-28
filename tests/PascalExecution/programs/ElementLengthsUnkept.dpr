program ElementLengthsUnkept;
{ Length, High, Low, a comparison with nil and Pointer of a dynamic array that is no plain variable (an element of an array
  of arrays, P^, a field of an element, an object's field reached through a call) keep no reference to it, as dcc64 37.0
  keeps none (TO-DO-PAS "Native Pascal: An Element of an Array of Arrays Read by Length Kept No Longer Than dcc64 Keeps
  It"): where the array's last other reference goes right after (E := nil), its records' Finalize comes at once, before
  'released'. A call's result measured (Length(MakeRow), a property's getter) is kept until the routine ends, as dcc64
  keeps it. Init and Fin are the operators, with the record's serial number. Written for these checks; dcc64 37.0's output
  at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Serial: Integer;

type
  TA = record
    X: Integer;
    class operator Initialize(out D: TA);
    class operator Finalize(var D: TA);
  end;

  TRow = array of TA;
  TRows = array of TRow;
  TGrid = array of TRows;
  PRow = ^TRow;
  TStaticRows = array[0..1] of TRow;

  TBox = class
    Row: TRow;
    Rows: TRows;
    function GetRow: TRow;
    property RowF: TRow read Row;
    property RowG: TRow read GetRow;
  end;

  TRec = record
    Row: TRow;
    Rows: TRows;
    Fixed: TStaticRows;
  end;
  PRec = ^TRec;
  TRecs = array of TRec;

var
  Box: TBox;
  GlobalRows: TRows;

class operator TA.Initialize(out D: TA);
begin
  Inc(Serial);
  D.X := Serial;
  WriteLn('Init A', D.X);
end;

class operator TA.Finalize(var D: TA);
begin
  WriteLn('Fin A', D.X);
end;

function TBox.GetRow: TRow;
begin
  Result := Row;
end;

function GetBox: TBox;
begin
  Result := Box;
end;

{ E[1] an array of one record, E[0] nil. }
procedure FillRows(var E: TRows);
begin
  SetLength(E, 2);
  SetLength(E[1], 1);
end;

function MakeRow: TRow;
begin
  SetLength(Result, 1);
end;

function MakeRows: TRows;
begin
  FillRows(Result);
end;

procedure Take(N: Integer);
begin
  WriteLn('took ', N);
end;

procedure LengthWritten;
var
  E: TRows;
begin
  FillRows(E);
  WriteLn(Length(E[1]));
  E := nil;
  WriteLn('released');
end;

procedure LengthPassed;
var
  E: TRows;
begin
  FillRows(E);
  Take(Length(E[1]));
  E := nil;
  WriteLn('released');
end;

procedure LengthAssigned;
var
  E: TRows;
  N: Integer;
begin
  FillRows(E);
  N := Length(E[1]);
  E := nil;
  WriteLn('released ', N);
end;

procedure HighAssigned;
var
  E: TRows;
  N: Integer;
begin
  FillRows(E);
  N := High(E[1]);
  E := nil;
  WriteLn('released ', N);
end;

procedure HighWritten;
var
  E: TRows;
begin
  FillRows(E);
  WriteLn(High(E[1]));
  E := nil;
  WriteLn('released');
end;

procedure LowAssigned;
var
  E: TRows;
  N: Integer;
begin
  FillRows(E);
  N := Low(E[1]);
  E := nil;
  WriteLn('released ', N);
end;

procedure HighLessLow;
var
  E: TRows;
  N: Integer;
begin
  FillRows(E);
  N := High(E[1]) - Low(E[1]);
  E := nil;
  WriteLn('released ', N);
end;

procedure NilCompared;
var
  E: TRows;
  B, C: Boolean;
begin
  FillRows(E);
  B := E[1] = nil;
  C := nil <> E[1];
  E := nil;
  WriteLn('released ', B, ' ', C);
end;

procedure AssignedOf;
var
  E: TRows;
  B: Boolean;
begin
  FillRows(E);
  B := Assigned(E[1]);
  E := nil;
  WriteLn('released ', B);
end;

procedure PointerOf;
var
  E: TRows;
  B: Boolean;
begin
  FillRows(E);
  B := Pointer(E[1]) <> nil;
  E := nil;
  WriteLn('released ', B);
end;

procedure TwoCompared;
var
  E: TRows;
  B: Boolean;
begin
  FillRows(E);
  B := E[1] = E[0];
  E := nil;
  WriteLn('released ', B);
end;

procedure NilElement;
var
  E: TRows;
  N: Integer;
begin
  FillRows(E);
  N := Length(E[0]) + High(E[0]);
  E := nil;
  WriteLn('released ', N);
end;

procedure LengthTested;
var
  E: TRows;
begin
  FillRows(E);
  if Length(E[1]) > 0 then
    WriteLn('long');
  E := nil;
  WriteLn('released');
end;

procedure LengthWhile;
var
  E: TRows;
  I: Integer;
begin
  FillRows(E);
  I := 0;
  while I < Length(E[1]) do
    Inc(I);
  E := nil;
  WriteLn('released ', I);
end;

procedure HighFor;
var
  E: TRows;
  I, N: Integer;
begin
  FillRows(E);
  N := 0;
  for I := 0 to High(E[1]) do
    Inc(N);
  E := nil;
  WriteLn('released ', N);
end;

procedure LengthCase;
var
  E: TRows;
begin
  FillRows(E);
  case Length(E[1]) of
    1: WriteLn('one');
  else
    WriteLn('other');
  end;
  E := nil;
  WriteLn('released');
end;

function HighResult: Integer;
var
  E: TRows;
begin
  FillRows(E);
  Result := High(E[1]);
  E := nil;
  WriteLn('released');
end;

procedure TwiceInOne;
var
  E: TRows;
  N: Integer;
begin
  FillRows(E);
  N := Length(E[1]) + High(E[1]);
  E := nil;
  WriteLn('released ', N);
end;

procedure VariableIndex;
var
  E: TRows;
  I, N: Integer;
begin
  FillRows(E);
  I := 1;
  N := Length(E[I]);
  E := nil;
  WriteLn('released ', N);
end;

procedure InLoop;
var
  E: TRows;
  I, N: Integer;
begin
  N := 0;
  for I := 1 to 2 do
  begin
    FillRows(E);
    Inc(N, Length(E[1]));
    E := nil;
    WriteLn('released ', I);
  end;
  WriteLn('loop ', N);
end;

procedure GridElement;
var
  G: TGrid;
  N: Integer;
begin
  SetLength(G, 1);
  FillRows(G[0]);
  N := Length(G[0, 1]);
  G := nil;
  WriteLn('released ', N);
end;

procedure GridRows;
var
  G: TGrid;
  N: Integer;
begin
  SetLength(G, 1);
  FillRows(G[0]);
  N := Length(G[0]);
  G := nil;
  WriteLn('released ', N);
end;

procedure PointedRow;
var
  R: TRow;
  P: PRow;
  N: Integer;
begin
  R := MakeRow;
  P := @R;
  N := Length(P^);
  R := nil;
  WriteLn('released ', N);
end;

procedure ElementField;
var
  E: TRecs;
  N: Integer;
begin
  SetLength(E, 1);
  SetLength(E[0].Row, 1);
  N := Length(E[0].Row);
  E := nil;
  WriteLn('released ', N);
end;

procedure PointedRecordRows;
var
  R: TRec;
  P: PRec;
  N: Integer;
begin
  FillRows(R.Rows);
  P := @R;
  N := Length(P^.Rows[1]);
  R.Rows := nil;
  WriteLn('released ', N);
end;

procedure StaticRows;
var
  R: TRec;
  I, N, M: Integer;
begin
  SetLength(R.Fixed[1], 1);
  N := Length(R.Fixed[1]);
  I := 1;
  M := Length(R.Fixed[I]);
  R.Fixed[1] := nil;
  WriteLn('released ', N, ' ', M);
end;

procedure ObjectFields;
var
  O: TBox;
  N, M: Integer;
begin
  O := TBox.Create;
  SetLength(O.Row, 1);
  N := Length(O.Row);
  M := Length(O.RowF);
  O.Row := nil;
  WriteLn('released ', N, ' ', M);
  FillRows(O.Rows);
  N := Length(O.Rows[1]);
  O.Rows := nil;
  WriteLn('released ', N);
  FillRows(O.Rows);
  with O do
    N := Length(Rows[1]);
  O.Rows := nil;
  WriteLn('released ', N);
  O.Free;
end;

procedure ObjectOfCall;
var
  N: Integer;
begin
  Box := TBox.Create;
  SetLength(Box.Row, 1);
  N := Length(GetBox.Row);
  Box.Row := nil;
  WriteLn('released ', N);
  FillRows(Box.Rows);
  N := Length(GetBox.Rows[1]);
  Box.Rows := nil;
  WriteLn('released ', N);
  Box.Free;
end;

procedure VarParameter(var E: TRows);
var
  N: Integer;
begin
  N := Length(E[1]);
  E := nil;
  WriteLn('released ', N);
end;

procedure ConstParameter(const E: TRows);
var
  N: Integer;
begin
  N := Length(E[1]);
  GlobalRows := nil;
  WriteLn('released ', N);
end;

procedure NestedReads;
var
  E: TRows;
  N: Integer;

  procedure Inner;
  begin
    N := Length(E[1]);
    E := nil;
    WriteLn('released ', N);
  end;

begin
  FillRows(E);
  Inner;
end;

procedure ForInElement;
var
  E: TRows;
  A: TA;
  N: Integer;
begin
  FillRows(E);
  N := 0;
  for A in E[1] do
    Inc(N);
  E := nil;
  WriteLn('released ', N);
end;

procedure PropertyGetter;
var
  O: TBox;
  N: Integer;
begin
  O := TBox.Create;
  O.Row := MakeRow;
  N := Length(O.RowG);
  O.Row := nil;
  WriteLn('released ', N);
  O.Free;
end;

procedure CallMeasured;
var
  N, M: Integer;
begin
  N := Length(MakeRow);
  M := Length(MakeRows[1]);
  WriteLn('measured ', N, ' ', M);
end;

var
  E: TRows;
begin
  WriteLn('-- LengthWritten'); LengthWritten; WriteLn('end');
  WriteLn('-- LengthPassed'); LengthPassed; WriteLn('end');
  WriteLn('-- LengthAssigned'); LengthAssigned; WriteLn('end');
  WriteLn('-- HighAssigned'); HighAssigned; WriteLn('end');
  WriteLn('-- HighWritten'); HighWritten; WriteLn('end');
  WriteLn('-- LowAssigned'); LowAssigned; WriteLn('end');
  WriteLn('-- HighLessLow'); HighLessLow; WriteLn('end');
  WriteLn('-- NilCompared'); NilCompared; WriteLn('end');
  WriteLn('-- AssignedOf'); AssignedOf; WriteLn('end');
  WriteLn('-- PointerOf'); PointerOf; WriteLn('end');
  WriteLn('-- TwoCompared'); TwoCompared; WriteLn('end');
  WriteLn('-- NilElement'); NilElement; WriteLn('end');
  WriteLn('-- LengthTested'); LengthTested; WriteLn('end');
  WriteLn('-- LengthWhile'); LengthWhile; WriteLn('end');
  WriteLn('-- HighFor'); HighFor; WriteLn('end');
  WriteLn('-- LengthCase'); LengthCase; WriteLn('end');
  WriteLn('-- HighResult'); WriteLn(HighResult); WriteLn('end');
  WriteLn('-- TwiceInOne'); TwiceInOne; WriteLn('end');
  WriteLn('-- VariableIndex'); VariableIndex; WriteLn('end');
  WriteLn('-- InLoop'); InLoop; WriteLn('end');
  WriteLn('-- GridElement'); GridElement; WriteLn('end');
  WriteLn('-- GridRows'); GridRows; WriteLn('end');
  WriteLn('-- PointedRow'); PointedRow; WriteLn('end');
  WriteLn('-- ElementField'); ElementField; WriteLn('end');
  WriteLn('-- PointedRecordRows'); PointedRecordRows; WriteLn('end');
  WriteLn('-- StaticRows'); StaticRows; WriteLn('end');
  WriteLn('-- ObjectFields'); ObjectFields; WriteLn('end');
  WriteLn('-- ObjectOfCall'); ObjectOfCall; WriteLn('end');
  WriteLn('-- VarParameter'); FillRows(E); VarParameter(E); WriteLn('end');
  WriteLn('-- ConstParameter'); FillRows(GlobalRows); ConstParameter(GlobalRows); WriteLn('end');
  WriteLn('-- NestedReads'); NestedReads; WriteLn('end');
  WriteLn('-- ForInElement'); ForInElement; WriteLn('end');
  WriteLn('-- PropertyGetter'); PropertyGetter; WriteLn('end');
  WriteLn('-- CallMeasured'); CallMeasured; WriteLn('end');
  WriteLn('-- end');
end.

(* Output:
-- LengthWritten
Init A1
1
Fin A1
released
end
-- LengthPassed
Init A2
took 1
Fin A2
released
end
-- LengthAssigned
Init A3
Fin A3
released 1
end
-- HighAssigned
Init A4
Fin A4
released 0
end
-- HighWritten
Init A5
0
Fin A5
released
end
-- LowAssigned
Init A6
Fin A6
released 0
end
-- HighLessLow
Init A7
Fin A7
released 0
end
-- NilCompared
Init A8
Fin A8
released FALSE TRUE
end
-- AssignedOf
Init A9
Fin A9
released TRUE
end
-- PointerOf
Init A10
Fin A10
released TRUE
end
-- TwoCompared
Init A11
Fin A11
released FALSE
end
-- NilElement
Init A12
Fin A12
released -1
end
-- LengthTested
Init A13
long
Fin A13
released
end
-- LengthWhile
Init A14
Fin A14
released 1
end
-- HighFor
Init A15
Fin A15
released 1
end
-- LengthCase
Init A16
one
Fin A16
released
end
-- HighResult
Init A17
Fin A17
released
0
end
-- TwiceInOne
Init A18
Fin A18
released 1
end
-- VariableIndex
Init A19
Fin A19
released 1
end
-- InLoop
Init A20
Fin A20
released 1
Init A21
Fin A21
released 2
loop 2
end
-- GridElement
Init A22
Fin A22
released 1
end
-- GridRows
Init A23
Fin A23
released 2
end
-- PointedRow
Init A24
Fin A24
released 1
end
-- ElementField
Init A25
Fin A25
released 1
end
-- PointedRecordRows
Init A26
Fin A26
released 1
end
-- StaticRows
Init A27
Fin A27
released 1 1
end
-- ObjectFields
Init A28
Fin A28
released 1 1
Init A29
Fin A29
released 1
Init A30
Fin A30
released 1
end
-- ObjectOfCall
Init A31
Fin A31
released 1
Init A32
Fin A32
released 1
end
-- VarParameter
Init A33
Fin A33
released 1
end
-- ConstParameter
Init A34
Fin A34
released 1
end
-- NestedReads
Init A35
Fin A35
released 1
end
-- ForInElement
Init A36
Init A37
Fin A37
released 1
Fin A37
end
-- PropertyGetter
Init A38
released 1
Fin A38
end
-- CallMeasured
Init A39
Init A40
measured 1 1
Fin A40
Fin A39
end
-- end
*)
