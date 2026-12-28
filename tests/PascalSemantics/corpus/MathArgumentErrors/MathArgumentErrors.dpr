program MathArgumentErrors;

{ Abs, Sqr, Round and Trunc of a value they do not take, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Abs, Sqr,
  Round, Trunc, Sqrt, Int and Frac Arguments Checked as dcc64's"): E2008 for a string, a character, a Boolean, an
  enumeration, a set, a pointer, a class reference, an array and nil; Abs's and Sqr's E2008 for a record, an object and an
  interface too, Round's and Trunc's E2015 for them (a reference to type's value that no name reads, PR^, an interface's
  too). A reference to function that a name reads and a function's procedural value are called, a Variant, an integer and
  a real are taken, and a record of its own Round or Trunc operator by Round or Trunc, of an Implicit operator to a number
  by Abs and Sqr. Sqrt, Int and Frac are MathRealArgumentErrors'. }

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
  TFI = function: Integer;
  TSA = array[0..1] of Integer;
  TRR = record
    X: Double;
    class operator Round(const A: TRR): Int64;
    class operator Trunc(const A: TRR): Int64;
  end;
  TRN = record
    X: Integer;
    class operator Implicit(const A: TRN): Integer;
  end;

class operator TRR.Round(const A: TRR): Int64; begin Result := 1; end;
class operator TRR.Trunc(const A: TRR): Int64; begin Result := 2; end;
class operator TRN.Implicit(const A: TRN): Integer; begin Result := A.X; end;

var
  S: string; SA: AnsiString; SS: ShortString; C: Char; AC: AnsiChar; B: Boolean; BB: ByteBool;
  E: TE; ST: TSet; R: TRec; P: Pointer; PI: PInteger; PC: PChar; O: TObj; CR: TObjClass; F: IFoo;
  RI: TRI; PR: PRI; FI: TFI; A: TSA; DA: array of Integer; V: Variant; I: Integer; D: Double;
  L: Int64; Cu: Currency; Co: Comp; RR: TRR; RN: TRN;

begin
  I := Abs(S);
  I := Abs(SA);
  I := Abs(SS);
  I := Abs(C);
  I := Abs(AC);
  I := Abs(B);
  I := Abs(BB);
  I := Abs(E);
  I := Abs(ST);
  I := Abs(R);
  I := Abs(P);
  I := Abs(PI);
  I := Abs(PC);
  I := Abs(O);
  I := Abs(CR);
  I := Abs(F);
  I := Abs(PR^);
  I := Abs(A);
  I := Abs(DA);
  I := Abs(nil);
  I := Sqr(S);
  I := Sqr(SA);
  I := Sqr(SS);
  I := Sqr(C);
  I := Sqr(AC);
  I := Sqr(B);
  I := Sqr(BB);
  I := Sqr(E);
  I := Sqr(ST);
  I := Sqr(R);
  I := Sqr(P);
  I := Sqr(PI);
  I := Sqr(PC);
  I := Sqr(O);
  I := Sqr(CR);
  I := Sqr(F);
  I := Sqr(PR^);
  I := Sqr(A);
  I := Sqr(DA);
  I := Sqr(nil);
  L := Round(S);
  L := Round(SA);
  L := Round(SS);
  L := Round(C);
  L := Round(AC);
  L := Round(B);
  L := Round(BB);
  L := Round(E);
  L := Round(ST);
  L := Round(R);
  L := Round(P);
  L := Round(PI);
  L := Round(PC);
  L := Round(O);
  L := Round(CR);
  L := Round(F);
  L := Round(PR^);
  L := Round(A);
  L := Round(DA);
  L := Round(nil);
  L := Trunc(S);
  L := Trunc(SA);
  L := Trunc(SS);
  L := Trunc(C);
  L := Trunc(AC);
  L := Trunc(B);
  L := Trunc(BB);
  L := Trunc(E);
  L := Trunc(ST);
  L := Trunc(R);
  L := Trunc(P);
  L := Trunc(PI);
  L := Trunc(PC);
  L := Trunc(O);
  L := Trunc(CR);
  L := Trunc(F);
  L := Trunc(PR^);
  L := Trunc(A);
  L := Trunc(DA);
  L := Trunc(nil);
  // Taken.
  I := Abs(RI);
  I := Sqr(FI);
  L := Round(RI);
  L := Trunc(FI);
  D := Abs(V);
  D := Sqr(V);
  L := Round(V);
  L := Trunc(V);
  I := Abs(I);
  L := Sqr(L);
  L := Round(I);
  L := Trunc(D);
  D := Abs(Cu);
  D := Sqr(Co);
  L := Round(Co);
  L := Trunc(Cu);
  L := Round(RR);
  L := Trunc(RR);
  D := Abs(RN);
  D := Sqr(RN);
end.
