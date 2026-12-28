program StringCharacterReferences;
{ A long string's or a byte string's character, and a typecast of it of one size, given to a var or an out parameter
  (typed or untyped), changed by Inc or Dec, or addressed, make the string the variable's own first, as dcc64 37.0 makes
  it (TO-DO-PAS "Native Pascal: Inc(Byte(S[2])) and a Typecast Character Given to a var Parameter, as dcc64"): another
  variable that held the string keeps it as it was, a literal is copied. Word, SmallInt and an enumeration of a string's
  character, Byte, ShortInt and an enumeration of an AnsiString's, a RawByteString's and a UTF8String's, a record's
  field (Inc(TPair(S[1]).Lo)), the character itself, the same character given twice, through a typed pointer that moves
  by an index (PS[1, 2]), in the main block, a routine's local and inline variable, a var and a value parameter, a
  record's and an object's field, a method, an array's element, a dynamic array's, a pointer's target, and a unit's
  routine and method; the index's and the amount's calls in dcc64's order. Under range checks an index outside the
  string fails as a read does. The same at -O0 and -O2. }

{$APPTYPE CONSOLE}
{$POINTERMATH ON}

uses
  System.SysUtils, StringCharacterReferencesUnit;

type
  TObj = class
    FS: string;
    FA: AnsiString;
    procedure Bump;
  end;
  TRec = record
    S: string;
    A: AnsiString;
  end;
  TSmall = (sA, sB, sC, sD, sE, sF, sG);
  TPair = packed record
    Lo, Hi: Byte;
  end;
  PStr = ^string;
  PAStr = ^AnsiString;

var
  Calls: Integer;

function Idx(I: Integer): Integer;
begin
  Inc(Calls);
  Write('[i', I, ']');
  Result := I;
end;

function Amt(N: Integer): Integer;
begin
  Write('[a', N, ']');
  Result := N;
end;

procedure SetW(var W: Word; V: Word);
begin
  Write('[setw]');
  W := W + V;
end;

procedure SetB(var B: Byte; V: Byte);
begin
  Write('[setb]');
  B := B + V;
end;

procedure TakeChar(var C: Char);
begin
  C := Succ(C);
end;

procedure TakeAnsi(var C: AnsiChar);
begin
  C := Succ(C);
end;

procedure OutW(out W: Word);
begin
  W := Ord('Z');
end;

procedure Both(var W1, W2: Word);
begin
  W1 := W1 + 1;
  W2 := W2 + 2;
end;

procedure PutW(var X; V: Word);
begin
  Word(X) := V;
end;

procedure PutB(var X; V: Byte);
begin
  Byte(X) := V;
end;

procedure TObj.Bump;
var
  T: string;
  B: AnsiString;
begin
  FS := 'field';
  T := FS;
  Inc(Word(FS[1]));
  SetW(Word(FS[2]), 1);
  WriteLn(' method ', FS, ' ', T);
  FA := 'field';
  B := FA;
  Dec(Byte(FA[1]));
  SetB(Byte(FA[5]), 2);
  WriteLn(' method ', FA, ' ', B);
end;

procedure ByVar(var S: string; var A: AnsiString);
begin
  Inc(Word(S[1]), 2);
  SetB(Byte(A[2]), 3);
end;

procedure ByValue(S: string; A: AnsiString);
begin
  Inc(Word(S[1]), 2);
  SetB(Byte(A[2]), 3);
  WriteLn(' by value ', S, ' ', A);
end;

procedure Locals;
var
  S, T: string;
  A, B: AnsiString;
begin
  S := 'local';
  T := S;
  Inc(Word(S[Idx(2)]), Amt(3));
  WriteLn(' ', S, ' ', T);
  S := 'local';
  T := S;
  SetW(Word(S[Idx(3)]), Amt(4));
  WriteLn(' ', S, ' ', T);
  A := 'local';
  B := A;
  Inc(TSmall(A[4]));
  WriteLn(' ', A, ' ', B);
  S := 'local';
  T := S;
  Both(Word(S[1]), Word(S[1]));
  WriteLn(' ', S, ' ', T);
  S := 'local';
  T := S;
  OutW(Word(S[5]));
  WriteLn(' ', S, ' ', T);
  S := 'local';
  T := S;
  TakeChar(S[1]);
  Inc(S[2], 2);
  WriteLn(' ', S, ' ', T);
  A := 'local';
  B := A;
  TakeAnsi(A[1]);
  Dec(A[2]);
  WriteLn(' ', A, ' ', B);
  begin
    var L: string := 'inline';
    var M := L;
    Inc(Word(L[1]));
    WriteLn(' ', L, ' ', M);
  end;
end;

procedure Untyped;
var
  S, T: string;
  A, B: AnsiString;
  P: PWord;
  PB: PByte;
begin
  S := 'abcd';
  T := S;
  PutW(Word(S[2]), 90);
  WriteLn(' ', S, ' ', T);
  A := 'abcd';
  B := A;
  PutB(Byte(A[2]), 89);
  WriteLn(' ', A, ' ', B);
  A := 'abcd';
  B := A;
  PutB(A[3], 88);
  WriteLn(' ', A, ' ', B);
  A := 'abcd';
  B := A;
  FillChar(A[1], 2, 87);
  WriteLn(' ', A, ' ', B);
  A := 'abcd';
  B := A;
  S := 'VW';
  Move(S[1], A[4], 1);
  WriteLn(' ', A, ' ', B);
  S := 'abcd';
  T := S;
  P := @Word(S[3]);
  P^ := 85;
  WriteLn(' ', S, ' ', T);
  A := 'abcd';
  B := A;
  PB := @Byte(A[1]);
  PB^ := 84;
  WriteLn(' ', A, ' ', B);
end;

procedure Fields;
var
  S, T: string;
begin
  S := 'abcd';
  T := S;
  Inc(TPair(S[2]).Lo);
  SetB(TPair(S[3]).Lo, 2);
  WriteLn(' ', S, ' ', T);
end;

procedure Moved;
var
  Arr: array[0..1] of string;
  AArr: array[0..1] of AnsiString;
  PS: PStr;
  PA: PAStr;
  T: string;
  B: AnsiString;
begin
  Arr[1] := 'abcd';
  T := Arr[1];
  PS := @Arr[0];
  TakeChar(PS[1, 2]);
  Inc(PS[1, 3]);
  Inc(Word(PS[1, 4]));
  WriteLn(' ', Arr[1], ' ', T);
  AArr[1] := 'wxyz';
  B := AArr[1];
  PA := @AArr[0];
  SetB(Byte(PA[1, 1]), 2);
  Inc(PA[1, 2]);
  WriteLn(' ', AArr[1], ' ', B);
end;

procedure Ranges;
var
  S, T: string;
  A: AnsiString;
begin
  {$R+}
  S := 'ab';
  T := S;
  try
    Inc(Word(S[3]));
  except
    on E: Exception do WriteLn(' ', E.ClassName, ' ', E.Message);
  end;
  WriteLn(' ', S, ' ', T);
  try
    SetW(Word(S[Idx(0)]), 1);
  except
    on E: Exception do WriteLn(' ', E.ClassName, ' ', E.Message);
  end;
  S := '';
  try
    Inc(Word(S[1]));
  except
    on E: Exception do WriteLn(' ', E.ClassName, ' ', E.Message);
  end;
  A := 'xy';
  try
    Inc(Byte(A[3]));
  except
    on E: Exception do WriteLn(' ', E.ClassName, ' ', E.Message);
  end;
  A := '';
  try
    SetB(Byte(A[1]), 1);
  except
    on E: Exception do WriteLn(' ', E.ClassName, ' ', E.Message);
  end;
  S := 'ab';
  Inc(Word(S[2]));
  WriteLn(' ', S);
  {$R-}
end;

var
  S, T: string;
  A, B: AnsiString;
  R: RawByteString;
  U: UTF8String;
  O: TObj;
  Rec: TRec;
  P: ^string;
  Arr: array[1..2] of string;
  Dyn: TArray<AnsiString>;
  SS: ShortString;
  UO: TUnitObj;
begin
  S := 'main';
  T := S;
  Inc(Word(S[1]));
  WriteLn(S, ' ', T);
  S := 'main';
  T := S;
  Dec(SmallInt(S[2]), 5);
  WriteLn(S, ' ', T);
  A := 'main';
  B := A;
  Inc(ShortInt(A[3]), -2);
  SetB(Byte(A[4]), 1);
  WriteLn(A, ' ', B);
  R := 'raw';
  B := R;
  Inc(Byte(R[1]));
  WriteLn(R, ' ', B);
  U := 'utf';
  Inc(Byte(U[3]));
  WriteLn(U);
  O := TObj.Create;
  O.Bump;
  Inc(Word(O.FS[3]));
  WriteLn(O.FS);
  O.Free;
  Rec.S := 'rec';
  T := Rec.S;
  Inc(Word(Rec.S[1]));
  Rec.A := 'rec';
  B := Rec.A;
  SetB(Byte(Rec.A[2]), 1);
  WriteLn(Rec.S, ' ', T, ' ', Rec.A, ' ', B);
  S := 'ptr';
  T := S;
  P := @S;
  Inc(Word(P^[1]));
  WriteLn(S, ' ', T);
  Arr[2] := 'elem';
  T := Arr[2];
  SetW(Word(Arr[2][1]), 3);
  WriteLn(Arr[2], ' ', T);
  SetLength(Dyn, 1);
  Dyn[0] := 'dyn';
  B := Dyn[0];
  Inc(Byte(Dyn[0][2]));
  WriteLn(Dyn[0], ' ', B);
  S := 'var';
  T := S;
  A := 'var';
  B := A;
  ByVar(S, A);
  WriteLn(S, ' ', T, ' ', A, ' ', B);
  S := 'val';
  A := 'val';
  ByValue(S, A);
  WriteLn(S, ' ', A);
  SS := 'short';
  Inc(Byte(SS[1]));
  SetB(Byte(SS[2]), 1);
  WriteLn(SS);
  S := 'unit';
  T := S;
  A := 'unit';
  B := A;
  UnitBump(S, A);
  WriteLn(S, ' ', T, ' ', A, ' ', B);
  UO := TUnitObj.Create;
  UO.S := 'unit method';
  T := UO.S;
  UO.Bump(2);
  WriteLn(UO.S, ' ', T);
  UO.Free;
  WriteLn('locals');
  Locals;
  WriteLn('untyped');
  Untyped;
  WriteLn('fields');
  Fields;
  WriteLn('moved');
  Moved;
  WriteLn('ranges');
  Ranges;
  WriteLn('calls ', Calls);
end.

(* Output:
nain main
m\in main
[setb]mago main
saw raw
utg
[setw] method gjeld field
[setb] method eielf field
gjfld
[setb]sec rec rfc rec
qtr ptr
[setw]hlem elem
dzn dyn
[setb]xar var vdr var
[setb] by value xal vdl
val val
[setb]tiort
vpit unit unhu unit
uqkt method unit method
locals
[i2][a3] lrcal local
[i3][a4][setw] logal local
 locbl local
 oocal local
 locaZ local
 mqcal local
 mncal local
 jnline inline
untyped
 aZcd abcd
 aYcd abcd
 abXd abcd
 WWcd abcd
 abcV abcd
 abUd abcd
 Tbcd abcd
fields
[setb] aced abcd
moved
 acde abcd
[setb] yyyz wxyz
ranges
 ERangeError Range check error
 ab ab
[i0] ERangeError Range check error
 ERangeError Range check error
 ERangeError Range check error
 ERangeError Range check error
 ac
calls 3
*)
