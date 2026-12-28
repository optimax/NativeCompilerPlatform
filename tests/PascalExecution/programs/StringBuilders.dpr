program StringBuilders;
{ SysUtils' TStringBuilder (TO-DO-PAS "Native Pascal: SysUtils' TStringBuilder"), as Delphi's: Append and Insert of
  each built-in type, a character repeated and a string's or a character array's part; AppendFormat and AppendLine;
  Remove, Replace and Clear; ToString of the whole text or of a part; Length (set, cutting, or growing by the characters
  the buffer held there: 'r' and 'e' of an earlier text, so that B, '#th' grown to 5, is not Other's '#th' grown to 5),
  Capacity, MaxCapacity, Chars[] (the default property, from 0), CopyTo, EnsureCapacity and Equals; calls chained;
  ERangeError for an index outside the text. The output is dcc64 37.0's of this program without the Replace('', 'x')
  before 'replace strings', whose access violation stops it there. }
uses
  System.SysUtils;

type
  TPoint3 = class
    X, Y, Z: Integer;
    constructor Create(AX, AY, AZ: Integer);
    function ToString: string; override;
  end;

constructor TPoint3.Create(AX, AY, AZ: Integer);
begin
  X := AX;
  Y := AY;
  Z := AZ;
end;

function TPoint3.ToString: string;
begin
  Result := Format('(%d, %d, %d)', [X, Y, Z]);
end;

var
  B, Other: TStringBuilder;
  Chars: TCharArray;
  Point: TPoint3;
  I: Integer;
  Small: ShortInt;
  Unsigned: Cardinal;
  Big: Int64;
  Huge: UInt64;
  W: Word;
  Octet: Byte;
  Half: SmallInt;
  Ratio: Double;
  Part: Single;
  Price: Currency;

begin
  B := TStringBuilder.Create;
  WriteLn('empty: [', B.ToString, '] ', B.Length, ' ', B.Capacity, ' ', B.MaxCapacity = MaxInt, ' ', B.Append('') = B);
  I := -42;
  Small := -8;
  Unsigned := 4000000000;
  Big := -9000000000;
  Huge := 18000000000000000000;
  W := 65535;
  Octet := 255;
  Half := -32768;
  Ratio := 2.5;
  Part := 0.25;
  Price := 19.99;
  B.Append(I).Append(' ').Append(Small).Append(' ').Append(Unsigned).Append(' ').Append(Big).Append(' ').Append(Huge);
  WriteLn('integers: ', B.ToString);
  B.Clear;
  B.Append(W).Append(',').Append(Octet).Append(',').Append(Half).Append(',').Append(Ratio).Append(',').Append(Part)
    .Append(',').Append(Price).Append(',').Append(True).Append(',').Append('x').Append(',').Append('text');
  WriteLn('others: ', B.ToString, ' ', B.Length);
  B.Clear;
  Point := TPoint3.Create(1, 2, 3);
  B.Append(Point).Append('-', 3).Append('abcdef', 2, 3).Append('abcdef', 4);
  Chars := ['h', 'e', 'y', #0, 'z'];
  B.Append(Chars).Append(Chars, 1, 2);
  WriteLn('parts: ', B.ToString);
  B.Clear;
  B.AppendFormat('%d + %d = %d', [2, 3, 5]).AppendLine.AppendLine('second').Append('third');
  WriteLn(B.ToString);
  WriteLn('lines: ', B.Length, ' ', Pos(sLineBreak, B.ToString));
  B.Clear;
  B.Append('Hello World');
  B.Insert(5, ',').Insert(0, '>> ').Insert(B.Length, '!').Insert(3, 42).Insert(3, True).Insert(0, 'ab', 3);
  WriteLn('insert: ', B.ToString);
  B.Remove(0, 6).Remove(B.Length - 1, 1);
  WriteLn('remove: ', B.ToString);
  B.Replace('o', '0').Replace('l', 'L', 0, 12);
  WriteLn('replace chars: ', B.ToString);
  B.Clear;
  B.Append('one two one two one');
  B.Replace('one', '1').Replace('two', 'three', 0, 7).Replace('', 'x').Replace('1', '');
  WriteLn('replace strings: [', B.ToString, '] ', B.Length, ' ', TStringBuilder.Create('foo bo').Replace('o', 'oo').ToString);
  WriteLn('part: ', B.ToString(1, 5), ' first [', B[0], '] last [', B.Chars[B.Length - 1], ']');
  B[0] := '#';
  B.Length := 3;
  WriteLn('length: [', B.ToString, ']');
  B.Length := 5;
  WriteLn('padded: ', B.Length, ' ', Ord(B[3]), ' ', Ord(B[4]));
  SetLength(Chars, 4);
  B.CopyTo(0, Chars, 1, 3);
  WriteLn('copied: ', Chars[1], Chars[2], Chars[3]);
  Other := TStringBuilder.Create('#th');
  Other.Length := 5;
  WriteLn('equals: ', B.Equals(Other), ' ', B.Equals(nil));
  Other[1] := 'X';
  Write('differ: ', B.Equals(Other));
  Other[1] := 't';
  Other.Append('!');
  WriteLn(' ', B.Equals(Other));
  Other.Free;
  Other := TStringBuilder.Create(100);
  WriteLn('capacity: ', Other.Capacity, ' ', Other.EnsureCapacity(50), ' ', Other.EnsureCapacity(200) >= 200);
  Other.Free;
  Other := TStringBuilder.Create(4, 8);
  Other.Append('abcd').Append('efgh');
  WriteLn('max: ', Other.ToString, ' ', Other.Capacity, ' ', Other.MaxCapacity);
  try
    Other.Append('i');
  except
    on E: ERangeError do
      WriteLn('beyond the maximum: ', E.ClassName, ': ', E.Message);
  end;
  Other.Free;
  Other := TStringBuilder.Create('abcdef', 1, 3, 10);
  WriteLn('from a part: ', Other.ToString, ' ', Other.Capacity);
  Other.Free;
  for I := 1 to 1000 do
    B.Append(I mod 10);
  WriteLn('grown: ', B.Length, ' ', B.Capacity >= B.Length, ' ', B.ToString(B.Length - 10, 10));
  try
    WriteLn(B[B.Length]);
  except
    on E: ERangeError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    B.Remove(1000, 10);
  except
    on E: ERangeError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    B.Insert(-1, 'x');
  except
    on E: ERangeError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  Point.Free;
  B.Free;
end.
(* Output:
empty: [] 0 16 TRUE TRUE
integers: -42 -8 4000000000 -9000000000 18000000000000000000
others: 65535,255,-32768,2.5,0.25,19.99,True,x,text 43
parts: (1, 2, 3)---cdeefheyey
2 + 3 = 5
second
third
lines: 24 10
insert: ababab>> True42Hello, World!
remove: >> True42Hello, World
replace chars: >> True42HeLl0, W0rld
replace strings: [ three  two ] 12 foooo boo
part: three first [ ] last [ ]
length: [#th]
padded: 5 114 101
copied: #th
equals: FALSE FALSE
differ: FALSE FALSE
capacity: 100 100 TRUE
max: abcdefgh 8 8
beyond the maximum: ERangeError: List capacity out of bounds (8)
from a part: bcd 10
grown: 1005 TRUE 1234567890
ERangeError: List index out of bounds (1005).  TStringBuilder range is 0..1004
ERangeError: List index out of bounds (1009).  TStringBuilder range is 0..1004
ERangeError: List index out of bounds (-1).  TStringBuilder range is 0..1005
*)
