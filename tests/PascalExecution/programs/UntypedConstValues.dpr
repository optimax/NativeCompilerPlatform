program UntypedConstValues;

{ What an untyped const parameter is given, as dcc64 37.0 passes it (TO-DO-PAS "Native Pascal: Untyped Const Arguments
  Taken but Not Lowered"): a string constant its characters, ending with #0, a byte string constant's bytes; a set
  constant its bytes; a variable's typecast, narrowing or of its size, the variable; a routine's name its code; a
  property a field reads the field. The callee reads them through @X. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TSet = set of 0..7;
  TBig = set of Byte;
  TObj = class
    FF: Integer;
    property PF: Integer read FF;
  end;

const
  KS = 'str';
  KSet = [1, 2];
  KA = AnsiString('ansi');

var
  I: Integer;
  W: Word;
  Ch: Char;
  P: Pointer;
  Q: Pointer;
  O: TObj;

procedure Dump(const Name: string; const X; Count: Integer);
var
  B: PByte;
  K: Integer;
begin
  B := @X;
  Write(Name, ':');
  for K := 0 to Count - 1 do Write(' ', IntToHex(B[K], 2));
  WriteLn;
end;

procedure AsPChar(const X);
begin
  WriteLn('PChar ', PChar(@X));
end;

procedure AsPAnsi(const X);
begin
  WriteLn('PAnsiChar ', string(AnsiString(PAnsiChar(@X))));
end;

procedure AsSet(const X);
var
  S: TSet;
begin
  S := TSet(PByte(@X)^);
  WriteLn('set ', 1 in S, ' ', 2 in S, ' ', 3 in S);
end;

procedure AsBig(const X);
var
  B: PByte;
begin
  B := @X;
  WriteLn('big ', B[0], ' ', B[25]);
end;

procedure AsAddr(const Name: string; const X);
begin
  WriteLn(Name, ' ', Pointer(@X) = Q);
end;

function F: Integer;
begin
  Result := 3;
end;

procedure PP;
begin
end;

begin
  AsPChar('abc');
  AsPChar(KS);
  AsPAnsi(KA);
  Dump('abc', 'abc', 8);
  Dump('KS', KS, 8);
  Dump('KA', KA, 5);
  AsSet([1, 2]);
  AsSet(KSet);
  AsSet([]);
  AsSet([2, 3]);
  Dump('[1, 2]', [1, 2], 1);
  AsBig([1, 200]);
  I := $12345678;
  Dump('Byte(I)', Byte(I), 4);
  Dump('SmallInt(I)', SmallInt(I), 4);
  Dump('Cardinal(I)', Cardinal(I), 4);
  Q := @I;
  AsAddr('Byte(I)', Byte(I));
  AsAddr('SmallInt(I)', SmallInt(I));
  AsAddr('Cardinal(I)', Cardinal(I));
  W := $ABCD;
  Dump('Byte(W)', Byte(W), 2);
  Dump('Char(W)', Char(W), 2);
  Q := @W;
  AsAddr('Byte(W)', Byte(W));
  AsAddr('Char(W)', Char(W));
  Ch := 'Z';
  Dump('Word(Ch)', Word(Ch), 2);
  Dump('Byte(Ch)', Byte(Ch), 2);
  P := Pointer($1234);
  Dump('Integer(P)', Integer(P), 8);
  Q := @P;
  AsAddr('Integer(P)', Integer(P));
  Q := @F;
  AsAddr('F', F);
  Q := @PP;
  AsAddr('PP', PP);
  O := TObj.Create;
  O.FF := 77;
  Dump('O.PF', O.PF, 4);
  Q := @O.FF;
  AsAddr('O.PF', O.PF);
  O.Free;
end.

(* Output:
PChar abc
PChar str
PAnsiChar ansi
abc: 61 00 62 00 63 00 00 00
KS: 73 00 74 00 72 00 00 00
KA: 61 6E 73 69 00
set TRUE TRUE FALSE
set TRUE TRUE FALSE
set FALSE FALSE FALSE
set FALSE TRUE TRUE
[1, 2]: 06
big 2 1
Byte(I): 78 56 34 12
SmallInt(I): 78 56 34 12
Cardinal(I): 78 56 34 12
Byte(I) TRUE
SmallInt(I) TRUE
Cardinal(I) TRUE
Byte(W): CD AB
Char(W): CD AB
Byte(W) TRUE
Char(W) TRUE
Word(Ch): 5A 00
Byte(Ch): 5A 00
Integer(P): 34 12 00 00 00 00 00 00
Integer(P) TRUE
F TRUE
PP TRUE
O.PF: 4D 00 00 00
O.PF TRUE
*)
