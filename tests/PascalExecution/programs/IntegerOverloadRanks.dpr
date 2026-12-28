program IntegerOverloadRanks;
{ Overloads of integer parameters chosen as dcc64 37.0 chooses them (TO-DO-PAS "Native Pascal: IntToHex's Overloads and
  the Registry's Root Keys Sign-Extended"), a letter for each overload: a constant (a literal, a folded expression, Ord of
  a character, an untyped named constant) by its value, of the types that hold it the smallest, a signed one before an
  unsigned one of its size; a constant a typecast gave its type, that type, else by its value; a variable by its type's
  size and sign (a subrange by its own: 0..200 as a Byte), its own size and sign first, then of the types that hold all its
  values the smallest, signed first, then a real, then of those that do not the largest, unsigned first. dcc64 prints
  the same. }
{$APPTYPE CONSOLE}
type
  TSmall = 0..200;
  TNeg = -5..5;
  TMid = 0..40000;
  TSigned = -100..40000;
  TBig = 0..$80000000;
const
  K5 = 5;
  K200 = 200;
  KNeg = -1;
  KCast = Integer(5);
  KByte = Byte(5);

function A(V: Integer): string; overload; begin Result := 'I'; end;
function A(V: Cardinal): string; overload; begin Result := 'C'; end;
function B(V: Integer): string; overload; begin Result := 'I'; end;
function B(V: Int64): string; overload; begin Result := 'L'; end;
function C(V: Byte): string; overload; begin Result := 'b'; end;
function C(V: Integer): string; overload; begin Result := 'I'; end;
function E(V: Word): string; overload; begin Result := 'w'; end;
function E(V: Integer): string; overload; begin Result := 'I'; end;
function J(V: Cardinal): string; overload; begin Result := 'C'; end;
function J(V: Int64): string; overload; begin Result := 'L'; end;
function G(V: Int64): string; overload; begin Result := 'L'; end;
function G(V: UInt64): string; overload; begin Result := 'U'; end;
function H(V: Integer): string; overload; begin Result := 'I'; end;
function H(V: Double): string; overload; begin Result := 'D'; end;
function M(V: ShortInt): string; overload; begin Result := 's'; end;
function M(V: Word): string; overload; begin Result := 'w'; end;
function N(V: SmallInt): string; overload; begin Result := 'm'; end;
function N(V: Cardinal): string; overload; begin Result := 'C'; end;
function P(V: Byte): string; overload; begin Result := 'b'; end;
function P(V: ShortInt): string; overload; begin Result := 's'; end;

procedure Row(const Name, AV, BV, CV, EV, JV, GV, HV, MV, NV, PV: string);
begin
  WriteLn(Name, ' ', AV, BV, CV, EV, JV, GV, HV, MV, NV, PV);
end;

var
  Sm: TSmall; Ng: TNeg; Md: TMid; Sg: TSigned; Bg: TBig; U8: Byte; U16: Word; U32: Cardinal; S8: ShortInt;
begin
  Sm := 1; Ng := 1; Md := 1; Sg := 1; Bg := 1; U8 := 1; U16 := 1; U32 := 1; S8 := 1;
  WriteLn('columns: A(I|C) B(I|L) C(b|I) E(w|I) J(C|L) G(L|U) H(I|D) M(s|w) N(m|C) P(b|s)');
  Row('5', A(5), B(5), C(5), E(5), J(5), G(5), H(5), M(5), N(5), P(5));
  Row('200', A(200), B(200), C(200), E(200), J(200), G(200), H(200), M(200), N(200), P(200));
  Row('-1', A(-1), B(-1), C(-1), E(-1), J(-1), G(-1), H(-1), M(-1), N(-1), P(-1));
  Row('300', A(300), B(300), C(300), E(300), J(300), G(300), H(300), M(300), N(300), '-');
  Row('40000', A(40000), B(40000), C(40000), E(40000), J(40000), G(40000), H(40000), M(40000), N(40000), '-');
  Row('70000', A(70000), B(70000), C(70000), '-', J(70000), G(70000), H(70000), '-', N(70000), '-');
  Row('$80000000', A($80000000), B($80000000), '-', '-', J($80000000), G($80000000), H($80000000), '-', N($80000000), '-');
  Row('-$80000000', A(-$80000000), B(-$80000000), C(-$80000000), E(-$80000000), J(-$80000000), G(-$80000000), H(-$80000000), '-', '-', '-');
  Row('$100000000', '-', B($100000000), '-', '-', J($100000000), G($100000000), H($100000000), '-', '-', '-');
  Row('Ord(A)', A(Ord('A')), B(Ord('A')), C(Ord('A')), E(Ord('A')), J(Ord('A')), G(Ord('A')), H(Ord('A')), M(Ord('A')), N(Ord('A')), P(Ord('A')));
  Row('K5', A(K5), B(K5), C(K5), E(K5), J(K5), G(K5), H(K5), M(K5), N(K5), P(K5));
  Row('K200', A(K200), B(K200), C(K200), E(K200), J(K200), G(K200), H(K200), M(K200), N(K200), P(K200));
  Row('KNeg', A(KNeg), B(KNeg), C(KNeg), E(KNeg), J(KNeg), G(KNeg), H(KNeg), M(KNeg), N(KNeg), P(KNeg));
  Row('KCast', A(KCast), B(KCast), C(KCast), E(KCast), J(KCast), G(KCast), H(KCast), M(KCast), N(KCast), P(KCast));
  Row('KByte', A(KByte), B(KByte), C(KByte), E(KByte), J(KByte), G(KByte), H(KByte), M(KByte), N(KByte), P(KByte));
  Row('Integer(5)', A(Integer(5)), B(Integer(5)), C(Integer(5)), E(Integer(5)), J(Integer(5)), G(Integer(5)), H(Integer(5)), M(Integer(5)), N(Integer(5)), P(Integer(5)));
  Row('5+5', A(5 + 5), B(5 + 5), C(5 + 5), E(5 + 5), J(5 + 5), G(5 + 5), H(5 + 5), M(5 + 5), N(5 + 5), P(5 + 5));
  Row('TSmall', A(Sm), B(Sm), C(Sm), E(Sm), J(Sm), G(Sm), H(Sm), M(Sm), N(Sm), P(Sm));
  Row('TNeg', A(Ng), B(Ng), C(Ng), E(Ng), J(Ng), G(Ng), H(Ng), M(Ng), N(Ng), P(Ng));
  Row('TMid', A(Md), B(Md), C(Md), E(Md), J(Md), G(Md), H(Md), M(Md), N(Md), P(Md));
  Row('TSigned', A(Sg), B(Sg), C(Sg), E(Sg), J(Sg), G(Sg), H(Sg), M(Sg), N(Sg), P(Sg));
  Row('TBig', A(Bg), B(Bg), C(Bg), E(Bg), J(Bg), G(Bg), H(Bg), M(Bg), N(Bg), P(Bg));
  Row('Byte', A(U8), B(U8), C(U8), E(U8), J(U8), G(U8), H(U8), M(U8), N(U8), P(U8));
  Row('Word', A(U16), B(U16), C(U16), E(U16), J(U16), G(U16), H(U16), M(U16), N(U16), P(U16));
  Row('Cardinal', A(U32), B(U32), C(U32), E(U32), J(U32), G(U32), H(U32), M(U32), N(U32), P(U32));
  Row('ShortInt', A(S8), B(S8), C(S8), E(S8), J(S8), G(S8), H(S8), M(S8), N(S8), P(S8));
end.

(* Output:
columns: A(I|C) B(I|L) C(b|I) E(w|I) J(C|L) G(L|U) H(I|D) M(s|w) N(m|C) P(b|s)
5 IIbwCLIsms
200 IIbwCLIwmb
-1 IIIILLIsms
300 IIIwCLIwm-
40000 IIIwCLIwC-
70000 III-CLI-C-
$80000000 CL--CLD-C-
-$80000000 IIIILLI---
$100000000 -L--LLD---
Ord(A) IIbwCLIsms
K5 IIbwCLIsms
K200 IIbwCLIwmb
KNeg IIIILLIsms
KCast IIIICLIsms
KByte IIbwCLIsmb
Integer(5) IIIICLIsms
5+5 IIbwCLIsms
TSmall IIbwCLIwmb
TNeg IIIILLIsms
TMid IIIwCLIwCb
TSigned IIIILLIwCb
TBig CLIICLDwCb
Byte IIbwCLIwmb
Word IIIwCLIwCb
Cardinal CLIICLDwCb
ShortInt IIIILLIsms
*)
