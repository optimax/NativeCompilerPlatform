program MathFracAndInt64Errors;

{ Frac of a value it does not take, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: Abs, Sqr, Round, Trunc, Sqrt, Int
  and Frac Arguments Checked as dcc64's"): E2250, as Sqrt's and Int's in MathRealArgumentErrors. Round and Trunc of an
  integer of 8 bytes as dcc64 takes it (an Int64, a UInt64, a NativeInt, a NativeUInt, a subrange of 8 bytes, an
  operation of one, an untyped constant beyond a Cardinal's and an Integer's values, a typecast to one) are E2008; of an
  integer of 4 bytes or fewer they are taken, and Abs, Sqr and the real functions take any integer. }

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
  TBig = 0..5000000000;

var
  S: string; SA: AnsiString; SS: ShortString; C: Char; AC: AnsiChar; B: Boolean; BB: ByteBool;
  E: TE; ST: TSet; R: TRec; P: Pointer; PI: PInteger; PC: PChar; O: TObj; CR: TObjClass; F: IFoo;
  PR: PRI; A: TSA; DA: array of Integer; I: Integer; D: Double; L: Int64; U: UInt64; NI: NativeInt;
  NU: NativeUInt; Bg: TBig; By: Byte; Ca: Cardinal;

begin
  D := Frac(S);
  D := Frac(SA);
  D := Frac(SS);
  D := Frac(C);
  D := Frac(AC);
  D := Frac(B);
  D := Frac(BB);
  D := Frac(E);
  D := Frac(ST);
  D := Frac(R);
  D := Frac(P);
  D := Frac(PI);
  D := Frac(PC);
  D := Frac(O);
  D := Frac(CR);
  D := Frac(F);
  D := Frac(PR^);
  D := Frac(A);
  D := Frac(DA);
  D := Frac(nil);
  // Round and Trunc of 8 bytes.
  L := Round(L);
  L := Round(U);
  L := Round(NI);
  L := Round(NU);
  L := Round(Bg);
  L := Round(U + 1);
  L := Round(I * L);
  L := Trunc(L);
  L := Trunc(U);
  L := Trunc(NU);
  L := Round(5000000000);
  L := Round(-3000000000);
  L := Round(High(Int64));
  L := Trunc(UInt64(5));
  // Taken.
  L := Round(By);
  L := Round(Ca);
  L := Trunc(Ca + 1);
  L := Round(4000000000);
  L := Round(2147483648);
  L := Round(-2147483648);
  L := Abs(L);
  L := Sqr(U);
  D := Sqrt(U);
  D := Int(NU);
  D := Frac(L);
end.
