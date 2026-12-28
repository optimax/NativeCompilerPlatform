program AbsoluteFieldErrors;

{ Variables declared absolute over a part of a variable that does not start where the variable starts, or that is no
  part of its own storage, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: absolute Over a Record Variable's
  Field, as dcc64"): E2088 for a record's field after its first (a nested record's too, and a typed constant's), a
  record's first field after another, a class's field, a field through a pointer, a property read by a function, an
  expression, an array's element after its first, a dynamic array's element, a string's character; E2003 for a field no
  record declares; E2064 for writes through one over a typed constant's field or a const parameter's field. }

{$APPTYPE CONSOLE}

type
  TRec = record A, B: Word; end;
  TOuter = record R: TRec; C: Integer; end;
  TOuterLate = record C: Integer; R: TRec; end;
  TObjClass = class F: Integer; end;
  PRec = ^TRec;
  TGetter = record
    FA: Word;
    function GetA: Word;
    property A: Word read GetA;
  end;
  TColor = (Red, Green);

function TGetter.GetA: Word;
begin
  Result := FA;
end;

const
  CR: TRec = (A: 1; B: 2);

var
  R: TRec;
  O: TOuter;
  OL: TOuterLate;
  Obj: TObjClass;
  P: PRec;
  G: TGetter;
  AR: array[0..1] of TRec;
  DA: array of Word;
  S: string;
  AE: array[TColor] of Word;
  X1: Word absolute R.B;
  X2: Integer absolute O.C;
  X3: Word absolute O.R.B;
  X4: Word absolute OL.R.A;
  X5: Integer absolute Obj.F;
  X6: Word absolute P^.A;
  X7: Word absolute G.A;
  X8: Word absolute CR.B;
  X9: Word absolute R.A + 1;
  X10: Word absolute AR[1];
  X11: Word absolute AR[1].A;
  X12: Word absolute AR[0].B;
  X13: Word absolute DA[0];
  X14: Char absolute S[1];
  X15: Word absolute AE[Green];
  X16: Word absolute R.Missing;
  CA: Word absolute CR.A;
  WA: Word absolute R.A;

procedure ByConst(const C: TRec);
var
  CF: Word absolute C.A;
begin
  CF := 3;
  Inc(CF);
end;

begin
  CA := 5;
  Inc(CA);
  WA := 6;
end.
