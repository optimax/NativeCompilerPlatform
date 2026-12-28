program MathRealArgumentErrors;

{ Sqrt and Int of a value they do not take, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Abs, Sqr, Round, Trunc,
  Sqrt, Int and Frac Arguments Checked as dcc64's"): E2250, as of its System's overloads, for a string, a character, a
  Boolean, an enumeration, a set, a record, a pointer, an object, a class reference, an interface, a reference to type's
  value that no name reads, an array and nil; a record of an Implicit operator to a number is taken, by Frac too. Abs,
  Round and Sqrt of an open array, and of an old-style object, as dcc64 reports them. dcc64 counts each E2250 twice
  towards its limit of errors, so Frac's are MathFracAndInt64Errors'. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TE = (eA, eB);
  TSet = set of TE;
  TObj = class end;
  TObjClass = class of TObj;
  IFoo = interface end;
  TRI = reference to function: Integer;
  PRI = ^TRI;
  TSA = array[0..1] of Integer;
  TRD = record
    X: Double;
    class operator Implicit(const A: TRD): Double;
  end;
  TOld = object X: Integer; end;

class operator TRD.Implicit(const A: TRD): Double; begin Result := A.X; end;

var
  S: string; SA: AnsiString; SS: ShortString; C: Char; AC: AnsiChar; B: Boolean; BB: ByteBool;
  E: TE; ST: TSet; R: TRec; P: Pointer; PI: PInteger; PC: PChar; O: TObj; CR: TObjClass; F: IFoo;
  PR: PRI; A: TSA; DA: array of Integer; I: Integer; D: Double; L: Int64; RD: TRD; OO: TOld;

procedure Open(const OA: array of Integer);
begin
  I := Abs(OA);
  L := Round(OA);
  D := Sqrt(OA);
end;

begin
  D := Sqrt(S);
  D := Sqrt(SA);
  D := Sqrt(SS);
  D := Sqrt(C);
  D := Sqrt(AC);
  D := Sqrt(B);
  D := Sqrt(BB);
  D := Sqrt(E);
  D := Sqrt(ST);
  D := Sqrt(R);
  D := Sqrt(P);
  D := Sqrt(PI);
  D := Sqrt(PC);
  D := Sqrt(O);
  D := Sqrt(CR);
  D := Sqrt(F);
  D := Sqrt(PR^);
  D := Sqrt(A);
  D := Sqrt(DA);
  D := Sqrt(nil);
  D := Int(S);
  D := Int(SA);
  D := Int(SS);
  D := Int(C);
  D := Int(AC);
  D := Int(B);
  D := Int(BB);
  D := Int(E);
  D := Int(ST);
  D := Int(R);
  D := Int(P);
  D := Int(PI);
  D := Int(PC);
  D := Int(O);
  D := Int(CR);
  D := Int(F);
  D := Int(PR^);
  D := Int(A);
  D := Int(DA);
  D := Int(nil);
  D := Sqrt(RD);
  D := Int(RD);
  D := Frac(RD);
  // An old-style object.
  L := Round(OO);
  L := Trunc(OO);
  I := Abs(OO);
  D := Sqrt(OO);
end.
