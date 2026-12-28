program OpenArrayPlacesUnkept;
{ A dynamic array given to a const or var open array parameter that is a place but a local variable's or a value
  parameter's (a global variable, an element of an array of arrays, a record's or an object's field, Self's field, a
  with statement's, a class variable, a property that reads a field, a pointer's target, a var parameter, an outer
  routine's variable, a static array's element, an element's field) is passed as its own elements, kept by no reference
  of the call's, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: A Global's or an Element's Dynamic Array Given to an
  Open Array Parameter Unkept, as dcc64"): where the routine lets go of its last other reference, its records' Finalize
  comes at once, before 'released'. A local variable's array is passed so too, and a call's result is kept until the
  routine ends, as dcc64 keeps it. Init and Fin are the operators, with the record's serial number. Written for these
  checks; dcc64 37.0's output at -O0 and -O2. }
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
  PRow = ^TRow;
  TStaticRows = array[0..1] of TRow;

  TRec = record
    Row: TRow;
  end;
  TRecs = array of TRec;

  TBox = class
    Row: TRow;
    class var Shared: TRow;
    function GetRow: TRow;
    procedure Pass;
    procedure PassWritten;
    property RowF: TRow read Row;
    property RowG: TRow read GetRow;
  end;

var
  G: TRow;
  E: TRows;
  GR: TRec;
  ER: TRecs;
  S: TStaticRows;
  Box: TBox;
  PG: PRow;
  Release: procedure;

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

function MakeRow: TRow;
begin
  SetLength(Result, 1);
end;

procedure Open(const A: array of TA);
begin
  Release;
  WriteLn('released ', Length(A));
end;

procedure OpenWritten(var A: array of TA);
begin
  Release;
  WriteLn('released ', Length(A));
end;

{ R let go of before 'released', A its array. }
procedure OpenOwn(var R: TRow; const A: array of TA);
begin
  R := nil;
  WriteLn('released ', Length(A));
end;

procedure OpenRows(var Rows: TRows; const A: array of TA);
begin
  Rows := nil;
  WriteLn('released ', Length(A));
end;

procedure ReleaseG; begin G := nil; end;
procedure ReleaseE; begin E := nil; end;
procedure ReleaseGR; begin GR.Row := nil; end;
procedure ReleaseER; begin ER := nil; end;
procedure ReleaseS; begin S[1] := nil; end;
procedure ReleaseBox; begin Box.Row := nil; end;
procedure ReleaseShared; begin TBox.Shared := nil; end;
procedure ReleasePG; begin PG^ := nil; end;
procedure ReleaseNothing; begin end;

procedure TBox.Pass;
begin
  Open(Row);
end;

procedure TBox.PassWritten;
begin
  OpenWritten(Row);
end;

procedure Globals;
begin
  Release := ReleaseG;
  SetLength(G, 1);
  Open(G);
  WriteLn('after');
  SetLength(G, 1);
  OpenWritten(G);
  WriteLn('after');
  SetLength(G, 1);
  Open((G));
  WriteLn('after');
end;

procedure Elements;
var
  L: TRows;
begin
  Release := ReleaseE;
  SetLength(E, 2);
  SetLength(E[1], 1);
  Open(E[1]);
  WriteLn('after');
  SetLength(E, 2);
  SetLength(E[1], 1);
  OpenWritten(E[1]);
  WriteLn('after');
  SetLength(L, 2);
  SetLength(L[1], 1);
  OpenRows(L, L[1]);
  WriteLn('after');
end;

procedure Fields;
begin
  Release := ReleaseGR;
  SetLength(GR.Row, 1);
  Open(GR.Row);
  WriteLn('after');
  SetLength(GR.Row, 1);
  OpenWritten(GR.Row);
  WriteLn('after');
  Release := ReleaseBox;
  SetLength(Box.Row, 1);
  Open(Box.Row);
  WriteLn('after');
  SetLength(Box.Row, 1);
  OpenWritten(Box.Row);
  WriteLn('after');
  SetLength(Box.Row, 1);
  Box.Pass;
  WriteLn('after');
  SetLength(Box.Row, 1);
  Box.PassWritten;
  WriteLn('after');
  SetLength(Box.Row, 1);
  with Box do
    Open(Row);
  WriteLn('after');
  SetLength(Box.Row, 1);
  Open(Box.RowF);
  WriteLn('after');
  Release := ReleaseShared;
  SetLength(TBox.Shared, 1);
  Open(TBox.Shared);
  WriteLn('after');
  Release := ReleaseER;
  SetLength(ER, 2);
  SetLength(ER[1].Row, 1);
  Open(ER[1].Row);
  WriteLn('after');
  Release := ReleaseS;
  SetLength(S[1], 1);
  Open(S[1]);
  WriteLn('after');
end;

procedure Pointers;
begin
  Release := ReleasePG;
  New(PG);
  SetLength(PG^, 1);
  Open(PG^);
  WriteLn('after');
  SetLength(PG^, 1);
  OpenWritten(PG^);
  WriteLn('after');
  Dispose(PG);
end;

procedure VarParameter(var R: TRow);
begin
  Open(R);
  WriteLn('after');
end;

procedure ConstParameter(const R: TRow);
begin
  Open(R);
  WriteLn('after');
end;

procedure ValueParameter(R: TRow);
begin
  Open(R);
  WriteLn('after');
end;

procedure Parameters;
begin
  Release := ReleaseG;
  SetLength(G, 1);
  VarParameter(G);
  SetLength(G, 1);
  ConstParameter(G);
  SetLength(G, 1);
  ValueParameter(G);
end;

procedure Outer;
var
  L: TRow;

  procedure Inner;
  begin
    OpenOwn(L, L);
    WriteLn('after inner');
  end;

begin
  SetLength(L, 1);
  Inner;
  WriteLn('after outer');
end;

procedure Locals;
var
  L: TRow;
begin
  SetLength(L, 1);
  OpenOwn(L, L);
  WriteLn('after');
end;

procedure Results;
begin
  Release := ReleaseNothing;
  Open(MakeRow);
  WriteLn('after');
  Release := ReleaseBox;
  SetLength(Box.Row, 1);
  Open(Box.RowG);
  WriteLn('after');
end;

begin
  Box := TBox.Create;
  WriteLn('-- Globals');
  Globals;
  WriteLn('-- Elements');
  Elements;
  WriteLn('-- Fields');
  Fields;
  WriteLn('-- Pointers');
  Pointers;
  WriteLn('-- Parameters');
  Parameters;
  WriteLn('-- Outer');
  Outer;
  WriteLn('-- Locals');
  Locals;
  WriteLn('-- Results');
  Results;
  Box.Free;
  WriteLn('-- end');
end.

(* Output:
-- Globals
Init A1
Fin A1
released 1
after
Init A2
Fin A2
released 1
after
Init A3
Fin A3
released 1
after
-- Elements
Init A4
Fin A4
released 1
after
Init A5
Fin A5
released 1
after
Init A6
Fin A6
released 1
after
-- Fields
Init A7
Fin A7
released 1
after
Init A8
Fin A8
released 1
after
Init A9
Fin A9
released 1
after
Init A10
Fin A10
released 1
after
Init A11
Fin A11
released 1
after
Init A12
Fin A12
released 1
after
Init A13
Fin A13
released 1
after
Init A14
Fin A14
released 1
after
Init A15
Fin A15
released 1
after
Init A16
Fin A16
released 1
after
Init A17
Fin A17
released 1
after
-- Pointers
Init A18
Fin A18
released 1
after
Init A19
Fin A19
released 1
after
-- Parameters
Init A20
Fin A20
released 1
after
Init A21
Fin A21
released 1
after
Init A22
released 1
after
Fin A22
-- Outer
Init A23
Fin A23
released 1
after inner
after outer
-- Locals
Init A24
Fin A24
released 1
after
-- Results
Init A25
released 1
after
Init A26
released 1
after
Fin A26
Fin A25
-- end
*)
