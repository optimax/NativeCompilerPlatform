program ShortStringBytesKept;
{ A short string assigned to a short string place gets its length and its characters alone, no more than its type's
  length, the bytes after them left as they were, as dcc64 37.0 copies them (TO-DO-PAS "Native Pascal: A Short String's
  Bytes Past Its Length After an Assignment, as dcc64"): from a literal, a character, a short string of its type, a
  shorter or a longer one, a ShortString, a string, an AnsiString, an empty one, a function's result, a join, a Copy and
  a typecast of an Int64's bits (its length byte past the type's cut to the type's), to a local, a global, a record's
  field, a static or a dynamic array's element, a pointer's target, a var parameter, a function's Result, a property's
  field, a typecast of an Int64 as the target and a for-in loop's variable, an array's or an enumerator's; Str, Delete and
  Insert write it in place so too; a record holding one is copied whole. Fill sets all 7 characters first; Dump writes
  the bytes. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TS7 = string[7];
  TS3 = string[3];
  TS15 = string[15];
  PS7 = ^TS7;
  TRec = record
    A: Byte;
    S: TS7;
    B: Byte;
  end;
  TPair = record
    S: TS7;
    Tail: Int64;
  end;
  TBox = class
  private
    FS: TS7;
  public
    property S: TS7 read FS write FS;
  end;

  TWords = record
  public
    type
      TEnum = record
        Index: Integer;
        function MoveNext: Boolean;
        function GetCurrent: TS7;
        property Current: TS7 read GetCurrent;
      end;
    function GetEnumerator: TEnum;
  end;

var
  GS: TS7;
  GA: array[0..1] of TS7;

function TWords.TEnum.MoveNext: Boolean;
begin
  Inc(Index);
  Result := Index <= 2;
end;

function TWords.TEnum.GetCurrent: TS7;
begin
  if Index = 1 then Result := 'w1' else Result := 'w2';
end;

function TWords.GetEnumerator: TEnum;
begin
  Result.Index := 0;
end;

procedure Dump(const Name: string; const S; Size: Integer);
var
  P: PByte;
  I: Integer;
begin
  P := @S;
  Write(Name, ':');
  for I := 0 to Size - 1 do
    if (P[I] >= 32) and (P[I] < 127) then Write(' ', Char(P[I])) else Write(' #', P[I]);
  WriteLn;
end;

procedure Fill(var S: TS7);
var
  P: PByte;
  I: Integer;
begin
  P := @S;
  for I := 1 to 7 do
    P[I] := Ord('A') + I - 1;
  P[0] := 7;
end;

function MakeS7(const T: string): TS7;
begin
  Result := T;
end;

function Twice(const T: string): TS7;
begin
  Fill(Result);
  Result := T;
  Dump('Result', Result, SizeOf(Result));
end;

function Leave(const T: string): TS7;
begin
  Fill(Result);
  Exit(T);
end;

procedure ByVar(var S: TS7);
begin
  S := 'v';
end;

procedure Values;
var
  S7, T7: TS7;
  S3: TS3;
  S15: TS15;
  SS: ShortString;
  U: string;
  A: AnsiString;
  C: AnsiChar;
  W: Char;
  I64: Int64;
begin
  WriteLn('-- a literal over a longer one');
  S7 := 'abcdefg';
  S7 := 'ab';
  Dump('S7', S7, SizeOf(S7));
  WriteLn('S7[4] ', Ord(S7[4]), ' ', S7[4]);
  WriteLn('-- a variable of its type');
  T7 := 'qrstuvw';
  T7 := 'xy';
  Fill(S7);
  S7 := T7;
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a shorter type');
  S3 := 'klm';
  S3 := 'n';
  Fill(S7);
  S7 := S3;
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a longer type, cut');
  S15 := '123456789ABCDEF';
  S3 := 'xyz';
  S3 := S15;
  Dump('S3', S3, SizeOf(S3));
  S15 := 'ab';
  Fill(S7);
  S7 := S15;
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a ShortString');
  SS := 'hello';
  Fill(S7);
  S7 := SS;
  Dump('S7', S7, SizeOf(S7));
  SS := 'abcdefghij';
  SS := S7;
  Dump('SS', SS, 12);
  WriteLn('-- a string and an AnsiString');
  U := 'uv';
  Fill(S7);
  S7 := U;
  Dump('S7', S7, SizeOf(S7));
  A := 'pq';
  Fill(S7);
  S7 := A;
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- characters');
  C := 'c';
  Fill(S7);
  S7 := C;
  Dump('S7', S7, SizeOf(S7));
  W := 'w';
  Fill(S7);
  S7 := W;
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  S7 := 'z';
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- empty');
  Fill(S7);
  S7 := '';
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  U := '';
  S7 := U;
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a function''s result');
  Fill(S7);
  S7 := MakeS7('fr');
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  S7 := Twice('tw');
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  S7 := Leave('ex');
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a join and a Copy');
  Fill(S7);
  T7 := 'j';
  S7 := T7 + 'k';
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  S7 := Copy(S7, 2, 2);
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a typecast');
  I64 := $4847464544434202;
  Fill(S7);
  S7 := TS7(I64);
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- Str, Delete and Insert');
  Fill(S7);
  Str(42, S7);
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  Delete(S7, 2, 3);
  Dump('S7', S7, SizeOf(S7));
  Fill(S7);
  S7 := 'ab';
  Insert('Z', S7, 2);
  Dump('S7', S7, SizeOf(S7));
end;

procedure Places;
var
  S7, E: TS7;
  R, R2: TRec;
  Pair: TPair;
  A: array[1..2] of TS7;
  D: array of TS7;
  P: PS7;
  B: TBox;
  I64: Int64;
  Words: TWords;
begin
  WriteLn('-- a global and its array''s element');
  GS := 'abcdefg';
  GS := 'gh';
  Dump('GS', GS, SizeOf(GS));
  Fill(GA[1]);
  GA[1] := 'el';
  Dump('GA[1]', GA[1], SizeOf(TS7));
  WriteLn('-- a record''s field, and the record copied');
  R.A := 1;
  R.B := 2;
  Fill(R.S);
  R.S := 'rs';
  Dump('R', R, SizeOf(R));
  R2.A := 3;
  R2.B := 4;
  R2.S := 'ABCDEFG';
  R2 := R;
  Dump('R2', R2, SizeOf(R2));
  WriteLn('-- a typecast whose length byte is past the type''s');
  Pair.Tail := $5958575655545352;
  Fill(Pair.S);
  Pair.S := 'pa';
  I64 := $474645444342410A;
  Pair.S := TS7(I64);
  Dump('Pair', Pair, SizeOf(Pair));
  WriteLn('-- elements and a pointer''s target');
  Fill(A[1]);
  A[1] := 'el';
  Dump('A[1]', A[1], SizeOf(TS7));
  SetLength(D, 1);
  Fill(D[0]);
  D[0] := 'dy';
  Dump('D[0]', D[0], SizeOf(TS7));
  P := @S7;
  Fill(S7);
  P^ := 'pt';
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a var parameter');
  Fill(S7);
  ByVar(S7);
  Dump('S7', S7, SizeOf(S7));
  WriteLn('-- a property''s field');
  B := TBox.Create;
  Fill(B.FS);
  B.S := 'pr';
  Dump('B.FS', B.FS, SizeOf(TS7));
  B.Free;
  WriteLn('-- a typecast as the target');
  I64 := $4847464544434241;
  TS7(I64) := 'tc';
  Dump('I64', I64, 8);
  WriteLn('-- a for-in loop''s variable');
  A[1] := 'a1';
  A[2] := 'a2';
  Fill(E);
  for E in A do
    Dump('E', E, SizeOf(E));
  Fill(E);
  for E in Words do
    Dump('E', E, SizeOf(E));
end;

begin
  Values;
  Places;
  WriteLn('-- end');
end.

(* Output:
-- a literal over a longer one
S7: #2 a b c d e f g
S7[4] 100 d
-- a variable of its type
S7: #2 x y C D E F G
-- a shorter type
S7: #1 n B C D E F G
-- a longer type, cut
S3: #3 1 2 3
S7: #2 a b C D E F G
-- a ShortString
S7: #5 h e l l o F G
SS: #5 h e l l o f g h i j #0
-- a string and an AnsiString
S7: #2 u v C D E F G
S7: #2 p q C D E F G
-- characters
S7: #1 c B C D E F G
S7: #1 w B C D E F G
S7: #1 z B C D E F G
-- empty
S7: #0 A B C D E F G
S7: #0 A B C D E F G
-- a function's result
S7: #2 f r C D E F G
Result: #2 t w C D E F G
S7: #2 t w C D E F G
S7: #2 e x C D E F G
-- a join and a Copy
S7: #2 j k C D E F G
S7: #2 B C C D E F G
-- a typecast
S7: #2 B C C D E F G
-- Str, Delete and Insert
S7: #2 4 2 C D E F G
S7: #4 A E F G E F G
S7: #3 a Z b D E F G
-- a global and its array's element
GS: #2 g h c d e f g
GA[1]: #2 e l C D E F G
-- a record's field, and the record copied
R: #1 #2 r s C D E F G #2
R2: #1 #2 r s C D E F G #2
-- a typecast whose length byte is past the type's
Pair: #7 A B C D E F G R S T U V W X Y
-- elements and a pointer's target
A[1]: #2 e l C D E F G
D[0]: #2 d y C D E F G
S7: #2 p t C D E F G
-- a var parameter
S7: #1 v B C D E F G
-- a property's field
B.FS: #2 p r C D E F G
-- a typecast as the target
I64: #2 t c D E F G H
-- a for-in loop's variable
E: #2 a 1 C D E F G
E: #2 a 2 C D E F G
E: #2 w 1 C D E F G
E: #2 w 2 C D E F G
-- end
*)
