program SizeOfOpenArrays;
{ SizeOf of an open array parameter (TO-DO-PAS "Native Pascal: SizeOf of an Open Array Parameter, as dcc64"): its
  elements' size in bytes, Length times the element type's size, 0 for an empty array, as dcc64 37.0 gives it: of a
  value, const, var and out parameter alike, of a static array, a dynamic array, a list, a slice and a single variable
  given to it, of integers, characters, reals, Booleans, strings, short strings, sets, enumerations, pointers, objects,
  plain procedural values, dynamic arrays, records, packed records, static arrays and custom managed records (a value
  one named only so is not copied, none of its operators run); in an expression, as an Int64's value, in a routine nested
  in the parameter's, and in a generic routine's instance. Written for these checks; dcc64 37.0's output at -O0 and
  -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TPoint2 = record
    X, Y: Integer;
  end;

  TPacked3 = packed record
    A: Byte;
    B: Word;
  end;

  TTriple = array[0..2] of Byte;

  TSmall = record
    Id: Integer;
    class operator Initialize(out Dest: TSmall);
    class operator Finalize(var Dest: TSmall);
    class operator Assign(var Dest: TSmall; const [ref] Src: TSmall);
  end;

  TColor3 = (Red, Green, Blue);
  TBits = set of 0..15;
  TStr10 = string[10];
  TProc = procedure;

  TGen = class
    class function Size<T>(const A: array of T): Integer; static;
    class function ValueSize<T>(A: array of T): Integer; static;
  end;

var
  Serial: Integer;
  Log: string;

procedure Note(const S: string);
begin
  if Log <> '' then
    Log := Log + ' ';
  Log := Log + S;
end;

class operator TSmall.Initialize(out Dest: TSmall);
begin
  Inc(Serial);
  Dest.Id := Serial;
  Note('I' + IntToStr(Dest.Id));
end;

class operator TSmall.Finalize(var Dest: TSmall);
begin
  Note('F' + IntToStr(Dest.Id));
end;

class operator TSmall.Assign(var Dest: TSmall; const [ref] Src: TSmall);
begin
  Note('A' + IntToStr(Dest.Id) + '<' + IntToStr(Src.Id));
end;

class function TGen.Size<T>(const A: array of T): Integer;
begin
  Result := SizeOf(A);
end;

class function TGen.ValueSize<T>(A: array of T): Integer;
begin
  Result := SizeOf(A);
end;

function ValInts(A: array of Integer): Integer;
begin
  Result := SizeOf(A);
end;

function ConstInts(const A: array of Integer): Integer;
begin
  Result := SizeOf(A);
end;

function VarInts(var A: array of Integer): Integer;
begin
  Result := SizeOf(A);
end;

function OutInts(out A: array of Integer): Integer;
begin
  Result := SizeOf(A);
end;

function Bytes(const A: array of Byte): Integer;
begin
  Result := SizeOf(A);
end;

function Int64s(A: array of Int64): Integer;
begin
  Result := SizeOf(A);
end;

function Strings(const A: array of string): Integer;
begin
  Result := SizeOf(A);
end;

function ValStrings(A: array of string): Integer;
begin
  Result := SizeOf(A);
end;

function Points(A: array of TPoint2): Integer;
begin
  Result := SizeOf(A);
end;

function Packs(const A: array of TPacked3): Integer;
begin
  Result := SizeOf(A);
end;

function Triples(const A: array of TTriple): Integer;
begin
  Result := SizeOf(A);
end;

function Smalls(A: array of TSmall): Integer;
begin
  Result := SizeOf(A);
end;

function ConstSmalls(const A: array of TSmall): Integer;
begin
  Result := SizeOf(A);
end;

function SmallsAndLength(A: array of TSmall): Integer;
begin
  Result := SizeOf(A) * 10 + Length(A);
end;

function SmallsRead(A: array of TSmall): Integer;
begin
  Result := SizeOf(A) + A[0].Id - A[0].Id;
end;

function NestedSmalls(A: array of TSmall): Integer;
  function Inner: Integer;
  begin
    Result := SizeOf(A);
  end;
begin
  Result := Inner;
end;

function Chars(const A: array of Char): Integer;
begin
  Result := SizeOf(A);
end;

function AnsiChars(const A: array of AnsiChar): Integer;
begin
  Result := SizeOf(A);
end;

function Doubles(const A: array of Double): Integer;
begin
  Result := SizeOf(A);
end;

function Extendeds(const A: array of Extended): Integer;
begin
  Result := SizeOf(A);
end;

function Currencies(const A: array of Currency): Integer;
begin
  Result := SizeOf(A);
end;

function Booleans(const A: array of Boolean): Integer;
begin
  Result := SizeOf(A);
end;

function Shorts(const A: array of ShortString): Integer;
begin
  Result := SizeOf(A);
end;

function Str10s(const A: array of TStr10): Integer;
begin
  Result := SizeOf(A);
end;

function Sets(const A: array of TBits): Integer;
begin
  Result := SizeOf(A);
end;

function Enums(const A: array of TColor3): Integer;
begin
  Result := SizeOf(A);
end;

function Pointers(const A: array of Pointer): Integer;
begin
  Result := SizeOf(A);
end;

function Objects(const A: array of TObject): Integer;
begin
  Result := SizeOf(A);
end;

function Procs(const A: array of TProc): Integer;
begin
  Result := SizeOf(A);
end;

function DynArrays(const A: array of TArray<Integer>): Integer;
begin
  Result := SizeOf(A);
end;

function Elem(const A: array of TPoint2): Integer;
begin
  Result := SizeOf(A[0]);
end;

function Nested(const A: array of Int64): Integer;
  function Inner: Integer;
  begin
    Result := SizeOf(A);
  end;
begin
  Result := Inner;
end;

function Mixed(const A: array of Word): Integer;
begin
  Result := SizeOf(A) div 2 * 100 + Length(A) * 10 + High(A);
end;

function Typed(const A: array of Integer): Int64;
var
  N: Int64;
begin
  N := SizeOf(A);
  Result := N;
end;

function Compared(const A: array of Integer): string;
begin
  if SizeOf(A) = 0 then
    Result := 'empty'
  else if SizeOf(A) > 8 then
    Result := 'large'
  else
    Result := 'small';
end;

procedure Run;
var
  I: array[0..4] of Integer;
  D: TArray<Integer>;
  S: array[0..1] of TSmall;
  P: array[0..2] of TPoint2;
  E: TArray<Int64>;
  K: Integer;
begin
  for K := 0 to 4 do
    I[K] := K;
  K := 7;
  SetLength(D, 3);
  WriteLn('ValInts ', ValInts(I), ' ', ValInts(D), ' ', ValInts([1, 2]), ' ', ValInts(K));
  WriteLn('ConstInts ', ConstInts(I), ' ', ConstInts(D), ' ', ConstInts([]), ' ', ConstInts(Slice(I, 2)));
  WriteLn('VarInts ', VarInts(I), ' ', VarInts(D));
  WriteLn('OutInts ', OutInts(I), ' ', OutInts(D));
  WriteLn('Bytes ', Bytes([1, 2, 3]));
  SetLength(E, 0);
  WriteLn('Int64s ', Int64s([1, 2, 3]), ' ', Int64s(E));
  WriteLn('Strings ', Strings(['a', 'b']), ' ', ValStrings(['a', 'b', 'c']));
  WriteLn('Points ', Points(P));
  WriteLn('Packs ', Packs([Default(TPacked3), Default(TPacked3)]));
  WriteLn('Triples ', Triples([Default(TTriple), Default(TTriple), Default(TTriple)]));
  Log := '';
  WriteLn('Smalls ', Smalls(S), ' ', ConstSmalls(S), ' ', SmallsAndLength(S), ' ', NestedSmalls(S), ' [', Log, ']');
  Log := '';
  WriteLn('SmallsRead ', SmallsRead(S), ' [', Log, ']');
  Log := '';
  WriteLn('Chars ', Chars(['a', 'b', 'c']), ' ', AnsiChars([AnsiChar('a'), AnsiChar('b'), AnsiChar('c')]));
  WriteLn('Doubles ', Doubles([1.0, 2.0]), ' ', Extendeds([1.0, 2.0]), ' ', Currencies([1, 2]));
  WriteLn('Booleans ', Booleans([True, False, True]));
  WriteLn('Shorts ', Shorts(['a', 'b']), ' ', Str10s(['a']));
  WriteLn('Sets ', Sets([[1], [2], [3]]), ' ', Enums([Red, Blue]));
  WriteLn('Pointers ', Pointers([nil, nil]), ' ', Objects([nil]), ' ', Procs([nil, nil, nil]));
  WriteLn('DynArrays ', DynArrays([D, D]));
  WriteLn('Elem ', Elem(P));
  WriteLn('Nested ', Nested([1, 2, 3, 4]));
  WriteLn('Mixed ', Mixed([1, 2, 3]));
  WriteLn('Typed ', Typed([1, 2, 3]));
  WriteLn('Compared ', Compared([]), ' ', Compared([1]), ' ', Compared(I));
  WriteLn('Gen ', TGen.Size<Integer>([1, 2, 3]), ' ', TGen.Size<Byte>([1, 2]), ' ', TGen.Size<TPoint2>(P), ' ', TGen.Size<string>(['a']));
  Log := '';
  WriteLn('Gen value ', TGen.ValueSize<Integer>(I), ' ', TGen.ValueSize<TSmall>(S), ' [', Log, ']');
  Log := '';
end;

begin
  Run;
  WriteLn('end [', Log, ']');
end.

(* Output:
ValInts 20 12 8 4
ConstInts 20 12 0 8
VarInts 20 12
OutInts 20 12
Bytes 3
Int64s 24 0
Strings 16 24
Points 24
Packs 6
Triples 9
Smalls 8 8 82 8 []
SmallsRead 8 [I3 I4 A3<1 A4<2 F3 F4]
Chars 6 3
Doubles 16 16 16
Booleans 3
Shorts 512 11
Sets 6 2
Pointers 16 8 24
DynArrays 16
Elem 8
Nested 32
Mixed 332
Typed 12
Compared empty small large
Gen 12 2 24 8
Gen value 20 8 []
end [F1 F2]
*)
