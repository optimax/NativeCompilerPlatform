program StringCharacterTypecastWrites;
{ A typecast of one size of a string's character as an assignment's target writes the character where it is, as dcc64
  37.0 writes it (TO-DO-PAS "Native Pascal: Byte(S[2]) := X of a String's Character Lowered, as dcc64"): Byte(A[2]) := X,
  ShortInt, Boolean and an enumeration of an AnsiString's character, Word(S[2]) := X, SmallInt and an enumeration of two
  bytes of a string's, a record's field (TPair(S[1]).Lo := X) and the whole record, in a routine's local, a var and a
  value parameter, a record's and an object's field, a method's field, a global, a unit's routine and the main block. The
  string is not made the variable's own first, as dcc64's is not: another variable that holds it sees the write (the
  Language Reference's section 15, point 3). A short string's character is a place in any use, Inc and a var argument
  too. Under range checks an index outside the string fails as a read does. The same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, StringCharacterTypecastWritesUnit;

type
  TE1 = (a0, a1, a2);
  TE2 = (b0, b1, b2, bBig = 300);
  TPair = packed record
    Lo, Hi: Byte;
  end;
  TRec = record
    S: string;
    A: AnsiString;
  end;
  TObj = class
    S: string;
    procedure M;
  end;

var
  GS, GT: string;
  GR: TRec;

function Make(const S: string): string;
begin
  Result := S + 'xyz';
end;

function MakeA(const A: AnsiString): AnsiString;
begin
  Result := A + 'xyz';
end;

procedure ViaVar(var S: string);
begin
  Word(S[1]) := 72;
  SmallInt(S[2]) := 73;
end;

procedure ViaValue(S: string);
begin
  TE2(S[3]) := b2;
end;

procedure SetByte(var B: Byte; X: Byte);
begin
  B := X;
end;

procedure TObj.M;
begin
  Word(S[2]) := 74;
  TPair(S[3]).Lo := 75;
end;

procedure Local;
var
  S, T: string;
  A, B: AnsiString;
  P: TPair;
  I: Integer;
begin
  S := Make('ab');
  T := S;
  Word(S[2]) := 65;
  WriteLn('local: ', S, ' ', T, ' ', Ord(S[2]));
  A := MakeA('ab');
  B := A;
  Byte(A[2]) := 66;
  ShortInt(A[3]) := -1;
  Boolean(A[4]) := True;
  TE1(A[5]) := a2;
  WriteLn('bytes: ', Ord(A[1]), ' ', Ord(A[2]), ' ', Ord(A[3]), ' ', Ord(A[4]), ' ', Ord(A[5]), ' ', A = B);
  S := Make('cd');
  Word(S[1]) := $263A;
  WriteLn('wide: ', Ord(S[1]), ' ', Ord(S[2]), ' ', Word(S[1]));
  P.Lo := 70;
  P.Hi := 0;
  TPair(S[1]) := P;
  TPair(S[2]).Lo := 71;
  WriteLn('record: ', S);
  I := 4;
  Word(S[I]) := Word(S[I - 1]) + 2;
  WriteLn('indexed: ', S);
end;

procedure ShortStrings;
var
  SS: string[10];
  Sh: ShortString;
begin
  SS := 'mn';
  Byte(SS[1]) := 79;
  Inc(Byte(SS[2]));
  WriteLn('short: ', SS);
  Sh := 'pq';
  SetByte(Byte(Sh[1]), 80);
  Dec(ShortInt(Sh[2]), 2);
  TE1(Sh[0]) := a1;
  WriteLn('short var: ', Sh);
end;

procedure RangeChecked;
{$R+}
var
  S: string;
  A: AnsiString;
  I: Integer;
begin
  S := Make('ab');
  A := MakeA('ab');
  I := 10;
  try
    Word(S[I]) := 65;
    WriteLn('no check ', S);
  except
    on E: Exception do WriteLn('string: ', E.ClassName, ': ', E.Message);
  end;
  try
    Byte(A[I]) := 65;
    WriteLn('no check ', A);
  except
    on E: Exception do WriteLn('bytes: ', E.ClassName, ': ', E.Message);
  end;
  I := 0;
  try
    Word(S[I]) := 65;
    WriteLn('no check ', S);
  except
    on E: Exception do WriteLn('zero: ', E.ClassName, ': ', E.Message);
  end;
  I := 5;
  Word(S[I]) := 90;
  WriteLn('inside: ', S);
{$R-}
end;

var
  A, B: AnsiString;
  O: TObj;
  T: string;
begin
  Local;
  ShortStrings;
  RangeChecked;
  GS := Make('ef');
  GT := GS;
  ViaVar(GS);
  WriteLn('var: ', GS, ' ', GT);
  GS := Make('gh');
  ViaValue(GS);
  WriteLn('value: ', Ord(GS[3]));
  GR.S := Make('ij');
  T := GR.S;
  Word(GR.S[1]) := 77;
  GR.A := MakeA('ij');
  B := GR.A;
  Byte(GR.A[2]) := 78;
  WriteLn('record fields: ', GR.S, ' ', T, ' ', GR.A, ' ', B);
  O := TObj.Create;
  O.S := Make('kl');
  T := O.S;
  O.M;
  TE2(O.S[1]) := b1;
  WriteLn('object: ', Ord(O.S[1]), ' ', O.S[2], O.S[3], ' ', Ord(T[1]));
  O.Free;
  GS := Make('mn');
  Word(GS[1]) := 81;
  WriteLn('global: ', GS);
  A := MakeA('op');
  B := A;
  UnitWrite(A, 2, 82);
  WriteLn('unit: ', Ord(A[2]), ' ', Ord(A[3]), ' ', A = B);
end.

(* Output:
local: aAxyz aAxyz 65
bytes: 97 66 255 1 2 TRUE
wide: 9786 100 9786
record: FGxyz
indexed: FGxzz
short: Oo
short var: P
string: ERangeError: Range check error
bytes: ERangeError: Range check error
zero: ERangeError: Range check error
inside: abxyZ
var: HIxyz HIxyz
value: 2
record fields: Mjxyz Mjxyz iNxyz iNxyz
object: 1 JK 1
global: Qnxyz
unit: 82 174 TRUE
*)
