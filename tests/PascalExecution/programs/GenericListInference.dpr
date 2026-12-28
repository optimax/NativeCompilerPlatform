program GenericListInference;
{ A type parameter inferred from a bracketed list, as dcc64 37.0 infers it (TO-DO-PAS "Native Pascal: A Type Parameter
  Inferred From a Bracketed List"): given to an open array of T, const or not, the list's elements' type, each integer
  constant by its value (0..127 of one byte, Byte, 0..32767 of two, Word, 0..2147483647 of four, Cardinal, Int64; below 0
  ShortInt, SmallInt, Integer, Int64), a typecast's by its type, a real constant an Extended, a character constant a Char,
  a string constant a string, nil a Pointer, a variable's, an enumeration's value's and a Boolean's their own types; the
  instance one for each such type ([5], [6] and [7, 8] one); the open array built of that type. Given to T, a set of the
  list's elements: of their range where all are constants, a set type of its own for each call, but one of an enumeration's
  values for each range of whole bytes; of all a Byte's or an AnsiChar's values where one is a variable. Each line: the
  type's kind (Ord of GetTypeKind), the bytes it takes, those bytes where it is not managed, and the instance's count. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue, Cyan, Magenta, Yellow, Black, White, Gray);

  TBox<T> = class
    class var Count: Integer;
  end;

  TUtil = class
    class procedure Elem<T>(const A: array of T);
    class procedure Open<T>(A: array of T);
    class procedure Count<T>(const A: array of T);
    class procedure One<T>(const X: T);
    class procedure Two<T>(const A: array of T; const X: T);
  end;

var
  I: Integer;
  B: Byte;
  W: Word;
  L: Int64;
  D: Double;
  S: string;
  C: Char;
  AC: AnsiChar;
  K: TColor;
  Flag: Boolean;
  N: Integer;

procedure Bytes(P: PByte; Size: Integer);
var
  J: Integer;
begin
  Write(':');
  for J := 0 to Size - 1 do
  begin
    if J > 0 then Write(',');
    Write(P[J]);
  end;
end;

class procedure TUtil.Elem<T>(const A: array of T);
begin
  Write(' ', Ord(GetTypeKind(T)), '/', Length(A) * SizeOf(T));
  if not IsManagedType(T) then Bytes(@A[0], Length(A) * SizeOf(T));
end;

class procedure TUtil.Open<T>(A: array of T);
begin
  Write(' ', Ord(GetTypeKind(T)), '/', Length(A) * SizeOf(T));
  if not IsManagedType(T) then Bytes(@A[0], Length(A) * SizeOf(T));
end;

class procedure TUtil.Count<T>(const A: array of T);
begin
  Inc(TBox<T>.Count);
  Write(' ', TBox<T>.Count);
end;

class procedure TUtil.One<T>(const X: T);
begin
  Inc(TBox<T>.Count);
  Write(' ', Ord(GetTypeKind(T)), '/', SizeOf(T));
  Bytes(@X, SizeOf(T));
  Write('#', TBox<T>.Count);
end;

class procedure TUtil.Two<T>(const A: array of T; const X: T);
begin
  Write(' ', Length(A) * SizeOf(T));
end;

begin
  I := 3; B := 4; W := 5; L := 6; D := 1.5; S := 'x'; C := 'c'; AC := 'a'; K := Green; Flag := True;
  Write('ints:');
  TUtil.Elem([5, 6]);
  TUtil.Elem([5]);
  TUtil.Elem([127]);
  TUtil.Elem([200, 128]);
  TUtil.Elem([300]);
  TUtil.Elem([40000]);
  TUtil.Elem([70000]);
  TUtil.Elem([3000000000]);
  TUtil.Elem([5000000000]);
  WriteLn;
  Write('signed:');
  TUtil.Elem([-5, -6]);
  TUtil.Elem([-300]);
  TUtil.Elem([-70000]);
  TUtil.Elem([-5000000000]);
  WriteLn;
  Write('typed:');
  TUtil.Elem([Byte(5)]);
  TUtil.Elem([Integer(5)]);
  TUtil.Elem([2 + 3]);
  TUtil.Elem([High(Integer)]);
  WriteLn;
  Write('vars:');
  TUtil.Elem([I]);
  TUtil.Elem([B]);
  TUtil.Elem([W]);
  TUtil.Elem([L]);
  TUtil.Elem([I, I]);
  WriteLn;
  Write('reals:');
  TUtil.Elem([1.5, 2.5]);
  TUtil.Elem([D]);
  WriteLn;
  Write('chars:');
  TUtil.Elem(['a', 'b', 'c']);
  TUtil.Elem([C]);
  TUtil.Elem([C, 'a']);
  TUtil.Elem([AC]);
  TUtil.Elem(['ab', 'cd']);
  TUtil.Elem([S]);
  WriteLn;
  Write('others:');
  TUtil.Elem([True, False]);
  TUtil.Elem([Red, Blue]);
  TUtil.Elem([K, Red]);
  TUtil.Elem([nil]);
  WriteLn;
  Write('open:');
  TUtil.Open([5, 6]);
  TUtil.Open([I]);
  TUtil.Open(['a', 'b']);
  TUtil.Open([1.5]);
  WriteLn;
  Write('instances:');
  TUtil.Count([5]);
  TUtil.Count([6]);
  TUtil.Count([7, 8]);
  TUtil.Count([200]);
  TUtil.Count([B]);
  TUtil.Count([Byte(9)]);
  TUtil.Count([I]);
  TUtil.Count([-5]);
  TUtil.Count([ShortInt(-6)]);
  TUtil.Count(['a']);
  TUtil.Count([C]);
  for N := 1 to 2 do TUtil.Count([10]);
  WriteLn;
  Write('two:');
  TUtil.Two([5], 6);
  TUtil.Two([I], I);
  WriteLn;
  WriteLn('sets:');
  TUtil.One([5, 6]);
  TUtil.One([5, 6]);
  TUtil.One([1..3]);
  TUtil.One([200]);
  TUtil.One(['a', 'b']);
  TUtil.One([True]);
  for N := 1 to 2 do TUtil.One([7]);
  WriteLn;
  TUtil.One([0, 255]);
  WriteLn;
  TUtil.One([Red, Blue]);
  TUtil.One([Green]);
  TUtil.One([Red..Gray]);
  TUtil.One([K]);
  TUtil.One([K, Red]);
  TUtil.One([Flag]);
  TUtil.One([Flag]);
  WriteLn;
  TUtil.One([I]);
  WriteLn;
  TUtil.One([C]);
  WriteLn;
end.

(* Output:
ints: 1/2:5,6 1/1:5 1/1:127 1/2:200,128 1/2:44,1 1/2:64,156 1/4:112,17,1,0 1/4:0,94,208,178 16/8:0,242,5,42,1,0,0,0
signed: 1/2:251,250 1/2:212,254 1/4:144,238,254,255 16/8:0,14,250,213,254,255,255,255
typed: 1/1:5 1/4:5,0,0,0 1/1:5 1/4:255,255,255,127
vars: 1/4:3,0,0,0 1/1:4 1/2:5,0 16/8:6,0,0,0,0,0,0,0 1/8:3,0,0,0,3,0,0,0
reals: 4/16:0,0,0,0,0,0,248,63,0,0,0,0,0,0,4,64 4/8:0,0,0,0,0,0,248,63
chars: 9/6:97,0,98,0,99,0 9/2:99,0 9/4:99,0,97,0 2/1:97 18/16 18/8
others: 3/2:1,0 3/2:0,2 3/2:1,0 20/8:0,0,0,0,0,0,0,0
open: 1/2:5,6 1/4:3,0,0,0 9/4:97,0,98,0 4/8:0,0,0,0,0,0,248,63
instances: 1 2 3 1 2 3 1 1 2 1 2 4 5
two: 1 4
sets:
 6/1:96#1 6/1:96#1 6/1:14#1 6/1:1#1 6/1:6#1 6/1:2#1 6/1:128#1 6/1:128#2
 6/32:1,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,128#1
 6/1:5#1 6/1:2#2 6/2:255,1#1 6/2:2,0#2 6/2:3,0#3 6/1:2#1 6/1:2#2
 6/32:8,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0#1
 6/32:0,0,0,0,0,0,0,0,0,0,0,0,8,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0#1
*)
