program JSON;
{ System.JSON (TO-DO-PAS "Native Pascal: System.JSON"): documents built (AddPair's and Add's overloads, nested objects
  and arrays), written (ToString, ToJSON and its escapes, Format), parsed (every kind of value, escapes, white space,
  UTF-8 bytes) and written back the same; queried with paths (GetValue<T>, TryGetValue<T>, FindValue, defaults and
  conversions), enumerated, changed (RemovePair, Remove, a pair's value replaced) and cloned; values not owned outliving
  their parent; and malformed documents refused with dcc64 37.0's message, path, line, position and offset, or nil
  (TO-DO-PAS "Native Pascal: ParseJSONValue's Errors and TJSONNumber.Create of a Text Not a Number, as dcc64"). Numbers
  and the other values converted (AsInt, AsInt64, GetValue<T> of integers, reals, Booleans, strings and classes) as
  dcc64 37.0 converts them, with its exceptions (TO-DO-PAS "Native Pascal: A UTF-8 Text File's Characters Beyond the
  BMP, ToJSON's Escapes and System's Code Page Constants, as dcc64"). The output is dcc64 37.0's. }
uses
  System.SysUtils, System.JSON;

type
  TNoisyString = class(TJSONString)
  public
    destructor Destroy; override;
  end;

destructor TNoisyString.Destroy;
begin
  WriteLn('freed ', Value);
  inherited Destroy;
end;

function NumberText(N: TJSONNumber): string;
begin
  Result := N.ToString;
  N.Free;
end;

{ An exception's class and message, an object's address in the message (dcc64 37.0's message of a value not converted
  shows an object's) written as ADDR. }
function Shown(E: Exception): string;
var
  P: Integer;
begin
  Result := E.Message;
  P := Pos(' @ ', Result);
  if P > 0 then
  begin
    Delete(Result, P + 3, 16);
    Insert('ADDR', Result, P + 3);
  end;
  Result := E.ClassName + ': ' + Result;
end;

function AsIntText(N: TJSONNumber): string;
begin
  try
    Result := IntToStr(N.AsInt);
  except
    on E: Exception do
      Result := Shown(E);
  end;
end;

function AsInt64Text(N: TJSONNumber): string;
begin
  try
    Result := IntToStr(N.AsInt64);
  except
    on E: Exception do
      Result := Shown(E);
  end;
end;

{ A value at a path as a type of the kind given, or the exception that raises. }
function ConvertedText(O: TJSONObject; const Path: string; Kind: Integer): string;
var
  I: Integer;
begin
  try
    case Kind of
      0: Result := IntToStr(O.GetValue<Integer>(Path));
      1: Result := IntToStr(O.GetValue<Int64>(Path));
      2: Result := IntToStr(O.GetValue<Byte>(Path));
      3: Result := UIntToStr(O.GetValue<UInt64>(Path));
      4: Result := FloatToStr(O.GetValue<Double>(Path));
      5: Result := BoolToStr(O.GetValue<Boolean>(Path), True);
      6: Result := '[' + O.GetValue<string>(Path) + ']';
      7: Result := IntToStr(O.GetValue<Integer>(Path, -1));
      8:
        if O.TryGetValue<Integer>(Path, I) then
          Result := 'True ' + IntToStr(I)
        else
          Result := 'False ' + IntToStr(I);
      9: Result := O.GetValue<TJSONString>(Path).ClassName;
    else
      Result := O.GetValue<TJSONValue>(Path).AsType<TJSONNumber>.ClassName;
    end;
  except
    on E: Exception do
      Result := Shown(E);
  end;
end;

procedure Build;
var
  O, Inner: TJSONObject;
  A: TJSONArray;
begin
  WriteLn('-- built');
  O := TJSONObject.Create;
  try
    O.AddPair('string', 'text').AddPair('integer', 42).AddPair('int64', Int64(9007199254740993)).AddPair('double', 2.5);
    O.AddPair('true', True).AddPair('false', False).AddPair('null', TJSONNull.Create);
    Inner := TJSONObject.Create(TJSONPair.Create('x', '1'));
    Inner.AddPair(TJSONString.Create('y'), TJSONNumber.Create(-7));
    O.AddPair('object', Inner);
    A := TJSONArray.Create(TJSONString.Create('first'), TJSONNumber.Create(2));
    A.Add('three').Add(4).Add(Int64(5000000000)).Add(0.125).Add(True).Add(False);
    A.Add(TJSONObject.Create).Add(TJSONArray.Create);
    A.AddElement(TJSONNull.Create);
    O.AddPair('array', A);
    O.AddPair(TJSONPair.Create('empty', ''));
    WriteLn(O.ToString);
    WriteLn(O.Count, ' ', A.Count, ' ', Inner.Count);
    WriteLn(O.Format(2));
    WriteLn(Inner.Format);
    WriteLn(A.Items[8].Format(1), ' ', TJSONObject(O.GetValue('object')).Format(1));
    WriteLn(NumberText(TJSONNumber.Create(1.5E-7)), ' ', NumberText(TJSONNumber.Create(1E20)), ' ', NumberText(TJSONNumber.Create(-0.75)));
    WriteLn(NumberText(TJSONNumber.Create('12.50')), ' ', NumberText(TJSONNumber.Create(Int64(-9223372036854775807))));
  finally
    O.Free;
  end;
end;

procedure Escapes;
var
  S: TJSONString;
  N: TJSONNumber;
  P: TJSONPair;
begin
  WriteLn('-- escapes');
  S := TJSONString.Create('q"b\s/t'#9'n'#10'r'#13'b'#8'f'#12'c'#1'x'#$1F'e'#$E9#$20AC#$D83D#$DE00'.');
  try
    WriteLn(S.ToJSON);
    WriteLn(S.ToString = '"q\"b\\s/t\tn\nr\rb\bf\fc\u0001x\u001fe' + #$E9#$20AC#$D83D#$DE00 + '."');
    WriteLn(S.ToJSON([]) = S.ToString, ' ', S.ToJSON([TJSONAncestor.TJSONOutputOption.EncodeAbove127]) = S.ToJSON);
    WriteLn(Length(S.Value), ' ', S.Value = 'q"b\s/t'#9'n'#10'r'#13'b'#8'f'#12'c'#1'x'#$1F'e'#$E9#$20AC#$D83D#$DE00'.');
  finally
    S.Free;
  end;
  S := TJSONString.Create;
  try
    Write(S.ToString, ' ', S.Null, ' ', S.Equals(''), ' ');
    S.AddChar('x');
    WriteLn(S.ToString, ' ', S.Null, ' ', S.Equals('x'));
  finally
    S.Free;
  end;
  N := TJSONNumber.Create('-2.75');
  WriteLn(AsIntText(N), ' | ', AsInt64Text(N), ' | ', N.AsDouble:0:2, ' ', N.Value);
  N.Free;
  P := TJSONPair.Create('a "name"', 'a\value');
  try
    WriteLn(P.ToString, ' ', P.JsonString.Value, ' ', P.JsonValue.Value);
  finally
    P.Free;
  end;
end;

procedure Parse;
const
  Doc = ' {'#13#10#9'"a" : [ 1 , -2.5e3 , 0 , -0 , 1E+2 , 3.25E-2 ] ,'#10' "b":{ } , "c" : [ ] , '
    + '"d" : "\"\\\/\b\f\n\r\tAé😀" , "e" : true , "f" : false , "g" : null } '#13#10;
var
  V, W: TJSONValue;
  Name, Line: string;
  Bytes: TBytes;
begin
  WriteLn('-- parsed');
  V := TJSONValue.ParseJSONValue(Doc);
  try
    WriteLn(V.ClassName, ' ', V.ToJSON);
    Line := '';
    for Name in ['a[1]', 'b', 'c', 'd', 'e', 'f', 'g'] do
      Line := Line + V.GetValue<TJSONValue>(Name).ClassName + ' ';
    WriteLn(Trim(Line));
    WriteLn(V.GetValue<TJSONValue>('e') is TJSONBool, ' ', V.GetValue<TJSONValue>('f') is TJSONBool, ' ', V.GetValue<TJSONValue>('g').Null);
    WriteLn(TJSONNumber(V.FindValue('a[1]')).Value, ' ', TJSONNumber(V.FindValue('a[1]')).AsDouble:0:1, ' ', AsIntText(TJSONNumber(V.FindValue('a[4]'))), ' ', V.GetValue<Integer>('a[4]'));
    WriteLn(Length(V.GetValue<string>('d')), ' ', V.GetValue<string>('d') = '"\/'#8#12#10#13#9'A'#$E9#$D83D#$DE00);
    W := TJSONValue.ParseJSONValue(V.ToJSON);
    try
      WriteLn('again: ', W.ToJSON = V.ToJSON, ' ', W.ToString = V.ToString);
    finally
      W.Free;
    end;
    W := TJSONValue.ParseJSONValue(V.Format(3));
    try
      WriteLn('formatted: ', W.ToJSON = V.ToJSON);
    finally
      W.Free;
    end;
  finally
    V.Free;
  end;
  Line := '';
  for Name in ['42', ' -1.5 ', '"s"', 'true', 'false', 'null', '[]', '{}', '[[[]]]', '{"":{"":""}}', ' 42', '42 ', '"s" ', '[1] '] do
  begin
    V := TJSONValue.ParseJSONValue(Name);
    if V = nil then
      Line := Line + 'nil | '
    else
    begin
      Line := Line + V.ClassName + ' ' + V.ToString + ' ' + V.Value + ' | ';
      V.Free;
    end;
  end;
  WriteLn(Trim(Line));
  Bytes := TEncoding.UTF8.GetBytes('ab{"k":["'#$E9#$20AC'",1]}');
  V := TJSONValue.ParseJSONValue(Bytes, 2);
  try
    WriteLn(V.ToJSON);
  finally
    V.Free;
  end;
  V := TJSONValue.ParseJSONValue('[' + StringOfChar('[', 511) + StringOfChar(']', 511) + ']');
  WriteLn('512 deep: ', Length(V.ToString));
  V.Free;
  V := TJSONValue.ParseJSONValue('true', True);
  WriteLn(V.ClassName, ' ', (V as TJSONBool).AsBoolean);
  V.Free;
end;

procedure Query;
const
  Doc = '{"name":"Ann","age":42,"height":1.75,"admin":false,"tags":["a","b"],"address":{"city":"Paris","zip":"75001",'
    + '"geo":[48.85,2.35]},"odd key":{"x y":1},"big":12345678901234,"count":"17","whole":3.0,"null":null,"flag":"true"}';
var
  O: TJSONObject;
  S: string;
  I: Integer;
  B: Boolean;
  D: Double;
  Arr: TJSONArray;
  Path: string;
begin
  WriteLn('-- queried');
  O := TJSONValue.ParseJSONValue(Doc) as TJSONObject;
  try
    WriteLn(O.GetValue<string>('name'), ' ', O.GetValue<Integer>('age'), ' ', O.GetValue<Double>('height'):0:2, ' ', O.GetValue<Boolean>('admin'));
    WriteLn(O.GetValue<string>('tags[1]'), ' ', O.GetValue<string>('address.city'), ' ', O.GetValue<Double>('address.geo[0]'):0:2);
    WriteLn(O.GetValue<Integer>('[''odd key'']["x y"]'), ' ', O.GetValue<Int64>('big'), ' ', O.GetValue<Integer>('count'), ' ', O.GetValue<Integer>('whole'));
    WriteLn(O.GetValue<string>('age'), ' ', O.GetValue<string>('admin'), ' ', O.GetValue<Boolean>('flag'), ' ', O.GetValue<Single>('height'):0:2);
    WriteLn(O.GetValue<Currency>('height'):0:4, ' ', O.GetValue<Byte>('age'), ' ', O.GetValue<Word>('count'), ' ', O.GetValue<Cardinal>('age'));
    WriteLn(O.GetValue<TJSONArray>('tags').Count, ' ', O.GetValue<TJSONObject>('address').Count, ' ', O.GetValue<TJSONValue>('name').ClassName);
    WriteLn(O.GetValue<TJSONNumber>('age').ClassName, ' ', O.GetValue<TJSONNull>('null').ToString, ' ', O.GetValue<TJSONObject>('').Count);
    WriteLn(O.GetValue<string>('missing', 'none'), ' ', O.GetValue<Integer>('name', -1), ' ', O.GetValue<Integer>('age', -1), ' ', O.GetValue<string>('null', 'was null'), ' ', O.GetValue<Integer>('height', -1));
    I := 99;
    WriteLn(O.TryGetValue<string>('address.zip', S), ' ', S, ' ', O.TryGetValue<Integer>('tags[5]', I), ' ', I, ' ', O.TryGetValue<Boolean>('admin', B), ' ', B);
    WriteLn(O.TryGetValue<Double>('name', D), ' ', D:0:1, ' ', O.TryGetValue<TJSONArray>('address.geo', Arr), ' ', Arr.Count);
    WriteLn(O.GetValue<TJSONValue>('name').TryGetValue<string>(S), ' ', S, ' ', O.GetValue<TJSONValue>('age').AsType<Integer> * 2, ' ', O.GetValue<TJSONValue>('tags[0]').AsType<string>);
    WriteLn(O.FindValue('address.geo[1]').Value, ' ', O.FindValue('nope') = nil, ' ', O.FindValue('') = O, ' ', O.FindValue('name.x') = nil, ' ', O.FindValue('tags[2]') = nil);
    WriteLn(O.GetValue('age').Value, ' ', O.GetValue('nope') = nil, ' ', O.Get(0).JsonString.Value, ' ', O.Get('age').JsonValue.Value, ' ', O.Get('nope') = nil);
    WriteLn(O.Pairs[1].ToString, ' ', O.GetValue<TJSONArray>('tags').Items[1].ToString, ' ', O.GetValue<TJSONArray>('tags').Get(0).Value);
    WriteLn(O.GetValue('null').Null, ' ', O.GetValue('name').Null, ' ', O.GetValue('admin').Value, ' ', O.GetValue('null').Value, ' [', O.Value, ']');
    for Path in ['missing', 'name.first', 'tags[2]'] do
      try
        O.GetValue<string>(Path);
      except
        on E: EJSONException do
          WriteLn(E.ClassName, ': ', E.Message);
      end;
    for Path in ['name', 'address'] do
      try
        O.GetValue<Integer>(Path);
      except
        on E: EJSONException do
          WriteLn(Shown(E));
      end;
    try
      O.GetValue<TJSONArray>('address');
    except
      on E: EInvalidCast do
        WriteLn(Shown(E));
    end;
    try
      O.FindValue('tags[-1]');
    except
      on E: Exception do
        WriteLn(Shown(E));
    end;
    WriteLn('[', O.GetValue<string>('null'), ']');
    for Path in ['tags[x]', 'address..city', '[''open', 'tags[1', 'address.', '[''name''x]'] do
      try
        O.FindValue(Path);
      except
        on E: EJSONException do
          WriteLn(E.ClassName, ': ', E.Message);
      end;
  finally
    O.Free;
  end;
end;

procedure Numbers;
const
  Doc = '{"frac":-2.75,"whole":3.0,"exp":1E+2,"tenth":25e-1,"int":2147483647,"over":2147483648,"under":-2147483649,'
    + '"big":9223372036854775808,"huge":1e20,"neg":-1,"byte":255,"zero":-0.0,"s":"17","sexp":"1e2","sfrac":"2.5",'
    + '"shex":"$1F","sx":"x1e2","spad":"17 ","strue":"TRUE","t":true,"f":false,"n":null,"o":{},"a":[]}';
var
  O: TJSONObject;
  Name, Line: string;
  Kind: Integer;
begin
  WriteLn('-- numbers');
  WriteLn(TJSONNumber.ClassParent.ClassName, ' ', TJSONString.ClassParent.ClassName, ' ', TJSONTrue.ClassParent.ClassName);
  O := TJSONValue.ParseJSONValue(Doc) as TJSONObject;
  try
    for Name in ['frac', 'whole', 'exp', 'int', 'over', 'big', 'zero'] do
      WriteLn(Name, ': ', AsIntText(O.GetValue<TJSONNumber>(Name)), ' | ', AsInt64Text(O.GetValue<TJSONNumber>(Name)));
    for Name in ['frac', 'whole', 'exp', 'tenth', 'int', 'over', 'under', 'big', 'huge', 'neg', 'byte', 'zero', 's', 'sexp',
      'sfrac', 'shex', 'sx', 'spad', 'strue', 't', 'f', 'n', 'o', 'a'] do
    begin
      Line := Name + ':';
      for Kind := 0 to 10 do
        Line := Line + ' ' + ConvertedText(O, Name, Kind) + ' |';
      WriteLn(Line);
    end;
  finally
    O.Free;
  end;
end;

procedure EnumerateAndChange;
var
  O: TJSONObject;
  A: TJSONArray;
  Pair: TJSONPair;
  V: TJSONValue;
  Line: string;
begin
  WriteLn('-- enumerated and changed');
  O := TJSONValue.ParseJSONValue('{"a":1,"b":[true,"x",null,{"c":2}],"d":"e","a":"again"}') as TJSONObject;
  try
    Line := '';
    for Pair in O do
      Line := Line + Pair.JsonString.Value + '=' + Pair.JsonValue.ToString + ' ';
    WriteLn(Trim(Line));
    A := O.GetValue('b') as TJSONArray;
    Line := '';
    for V in A do
      Line := Line + V.ClassName + ' ';
    WriteLn(Trim(Line));
    WriteLn(O.Count, ' ', O.GetValue('a').Value, ' ', O.GetValue<string>('a'));
    Pair := O.RemovePair('a');
    WriteLn(Pair.ToString, ' ', O.Count, ' ', O.GetValue('a').Value, ' ', O.RemovePair('nope') = nil);
    Pair.Free;
    V := A.Remove(1);
    WriteLn(V.ToString, ' ', A.Count, ' ', A.ToString);
    V.Free;
    Pair := O.Get('d');
    Pair.JsonValue := TJSONNumber.Create(5);
    Pair.JsonString := TJSONString.Create('dd');
    WriteLn(O.ToString);
    O.AddPair('e', TJSONArray.Create(TJSONNumber.Create(1)));
    O.RemovePair('b').Free;
    WriteLn(O.ToString, ' ', O.Count);
  finally
    O.Free;
  end;
end;

procedure Ownership;
var
  A: TJSONArray;
  O: TJSONObject;
  Kept: TNoisyString;
  Pair: TJSONPair;
begin
  WriteLn('-- owned');
  Kept := TNoisyString.Create('kept');
  Kept.Owned := False;
  A := TJSONArray.Create;
  A.AddElement(Kept);
  A.AddElement(TNoisyString.Create('owned by the array'));
  WriteLn(A.ToString, ' ', Kept.Owned, ' ', A.Items[1].Owned);
  A.Free;
  WriteLn(Kept.Value);
  O := TJSONObject.Create;
  O.AddPair('k', Kept);
  O.AddPair('n', TNoisyString.Create('owned by the object'));
  Pair := TJSONPair.Create('p', TNoisyString.Create('replaced'));
  O.AddPair(Pair);
  Pair.JsonValue := TNoisyString.Create('owned by the pair');
  WriteLn(O.ToString);
  O.RemovePair('n').Free;
  O.Free;
  Kept.Free;
end;

procedure Cloned;
var
  O, C: TJSONObject;
begin
  WriteLn('-- cloned');
  O := TJSONValue.ParseJSONValue('{"a":[1,{"b":null}],"c":"d","e":true,"f":false,"g":1.5}') as TJSONObject;
  C := O.Clone as TJSONObject;
  try
    (C.GetValue('a') as TJSONArray).Add(2);
    C.AddPair('h', 'i');
    (C.FindValue('a[1]') as TJSONObject).AddPair('x', 0);
    WriteLn(O.ToString);
    WriteLn(C.ToString);
    WriteLn(C.GetValue('e').ClassName, ' ', C.GetValue('g').ClassName, ' ', C.GetValue('a') <> O.GetValue('a'));
  finally
    C.Free;
    O.Free;
  end;
end;

procedure Malformed;
const
  Docs: array[0..32] of string = ('', '   ', '{', '[1,2', '[1,]', '{"a" 1}', '{"a":1,}', '{a:1}', '{"a":1 "b":2}',
    '[1 2]', 'tru', 'nul', '01', '-', '1.', '1e', '.5', '+1', '"abc', '"a\x"', '"\u12G4"', '"a'#10'b"', '[1]x',
    '{"a":{"b":[1,2,{"c":tru}]}}', '{'#13#10'  "list": ['#13#10'    1,'#13#10'    2,,'#13#10'  ]'#13#10'}', '{''a'':1}',
    '[NaN]', '[Infinity]', '{"a":1}}', '{"odd key":[0,{"":x}]}', '"\u12', '[-]', '{"a":1,"b"}');
var
  Doc: string;
  V: TJSONValue;
  Nils: Integer;
begin
  WriteLn('-- malformed');
  Nils := 0;
  for Doc in Docs do
  begin
    if TJSONValue.ParseJSONValue(Doc) = nil then
      Inc(Nils);
    try
      V := TJSONValue.ParseJSONValue(Doc, False, True);
      WriteLn('parsed: ', V.ToString);
      V.Free;
    except
      on E: EJSONParseException do
        WriteLn(E.Message, ' | ', E.Path, ' ', E.Offset, ' ', E.Line, ' ', E.Position);
    end;
  end;
  WriteLn(Nils, ' nil');
  try
    TJSONValue.ParseJSONValue(StringOfChar('[', 513) + StringOfChar(']', 513), False, True);
  except
    on E: EJSONParseException do
      WriteLn(Copy(E.Message, 1, 18), ' ', E.Line, ' ', E.Position);
  end;
  WriteLn(EJSONParseException.ClassParent.ClassName, ' ', EJSONPathException.ClassParent.ClassName, ' ', EJSONException.ClassParent.ClassName);
end;

begin
  Build;
  Escapes;
  Parse;
  Query;
  Numbers;
  EnumerateAndChange;
  Ownership;
  Cloned;
  Malformed;
end.

(* Output:
-- built
{"string":"text","integer":42,"int64":9007199254740993,"double":2.5,"true":true,"false":false,"null":null,"object":{"x":"1","y":-7},"array":["first",2,"three",4,5000000000,0.125,true,false,{},[],null],"empty":""}
10 11 2
{
  "string": "text",
  "integer": 42,
  "int64": 9007199254740993,
  "double": 2.5,
  "true": true,
  "false": false,
  "null": null,
  "object": {
    "x": "1",
    "y": -7
  },
  "array": [
    "first",
    2,
    "three",
    4,
    5000000000,
    0.125,
    true,
    false,
    {
    },
    [
    ],
    null
  ],
  "empty": ""
}
{
    "x": "1",
    "y": -7
}
{
} {
 "x": "1",
 "y": -7
}
1.5E-7 1E20 -0.75
12.50 -9223372036854775807
-- escapes
"q\"b\\s/t\tn\nr\rb\bf\fc\u0001x\u001Fe\u00E9\u20AC\uD83D\uDE00."
FALSE
TRUE FALSE
26 TRUE
null TRUE TRUE "x" FALSE TRUE
EConvertError: '-2.75' is not a valid integer value | EConvertError: '-2.75' is not a valid integer value | -2.75 -2.75
"a \"name\"":"a\\value" a "name" a\value
-- parsed
TJSONObject {"a":[1,-2.5e3,0,-0,1E+2,3.25E-2],"b":{},"c":[],"d":"\"\\/\b\f\n\r\tA\u00E9\uD83D\uDE00","e":true,"f":false,"g":null}
TJSONNumber TJSONObject TJSONArray TJSONString TJSONTrue TJSONFalse TJSONNull
TRUE TRUE TRUE
-2.5e3 -2500.0 EConvertError: '1E+2' is not a valid integer value 100
12 TRUE
again: TRUE TRUE
formatted: TRUE
TJSONNumber 42 42 | nil | TJSONString "s" s | TJSONTrue true true | TJSONFalse false false | TJSONNull null null | TJSONArray []  | TJSONObject {}  | TJSONArray [[[]]]  | TJSONObject {"":{"":""}}  | TJSONNumber 42 42 | nil | nil | TJSONArray [1]  |
{"k":["\u00E9\u20AC",1]}
512 deep: 1024
TJSONBool TRUE
-- queried
Ann 42 1.75 FALSE
b Paris 48.85
1 12345678901234 17 3
42 false TRUE 1.75
1.7500 42 17 42
2 3 TJSONString
TJSONNumber null 12
none -1 42 was null -1
TRUE 75001 FALSE 0 TRUE FALSE
FALSE 0.0 TRUE 2
TRUE Ann 84 a
2.35 TRUE TRUE TRUE TRUE
42 TRUE name 42 TRUE
"age":42 "b" a
TRUE FALSE false null []
EJSONException: Value 'missing' not found
EJSONException: Value 'name.first' not found
EJSONException: Value 'tags[2]' not found
EJSONException: TJSONString ('Ann') is not a valid Integer value or conversion is not supported
EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid Integer value or conversion is not supported
EInvalidCast: Invalid class typecast
EArgumentOutOfRangeException: List index out of bounds (-1).  TList<System.JSON.TJSONValue> range is 0..1
[]
EJSONPathException: Invalid index for array: x
EJSONPathException: Empty name not allowed in dot notation, use ['']
EJSONPathException: Path ended with an open string
EJSONPathException: Path ended with an open bracket
EJSONPathException: Unexpected character while parsing indexer: x
-- numbers
TJSONValue TJSONValue TJSONBool
frac: EConvertError: '-2.75' is not a valid integer value | EConvertError: '-2.75' is not a valid integer value
whole: EConvertError: '3.0' is not a valid integer value | EConvertError: '3.0' is not a valid integer value
exp: EConvertError: '1E+2' is not a valid integer value | EConvertError: '1E+2' is not a valid integer value
int: 2147483647 | 2147483647
over: EConvertError: '2147483648' is not a valid integer value | 2147483648
big: EConvertError: '9223372036854775808' is not a valid integer value | EConvertError: '9223372036854775808' is not a valid integer value
zero: EConvertError: '-0.0' is not a valid integer value | EConvertError: '-0.0' is not a valid integer value
frac: EJSONException: TJSONNumber (-2.75) is not a valid Integer value or conversion is not supported | EJSONException: TJSONNumber (-2.75) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONNumber (-2.75) is not a valid Byte value or conversion is not supported | EJSONException: TJSONNumber (-2.75) is not a valid UInt64 value or conversion is not supported | -2.75 | True | [-2.75] | -1 | False 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
whole: 3 | 3 | 3 | 3 | 3 | True | [3.0] | 3 | True 3 | EInvalidCast: Invalid class typecast | TJSONNumber |
exp: 100 | 100 | 100 | 100 | 100 | True | [1E+2] | 100 | True 100 | EInvalidCast: Invalid class typecast | TJSONNumber |
tenth: EJSONException: TJSONNumber (25e-1) is not a valid Integer value or conversion is not supported | EJSONException: TJSONNumber (25e-1) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONNumber (25e-1) is not a valid Byte value or conversion is not supported | EJSONException: TJSONNumber (25e-1) is not a valid UInt64 value or conversion is not supported | 2.5 | True | [25e-1] | -1 | False 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
int: 2147483647 | 2147483647 | EJSONException: TJSONNumber (2147483647) is not a valid Byte value or conversion is not supported | 2147483647 | 2147483647 | True | [2147483647] | 2147483647 | True 2147483647 | EInvalidCast: Invalid class typecast | TJSONNumber |
over: EJSONException: TJSONNumber (2147483648) is not a valid Integer value or conversion is not supported | 2147483648 | EJSONException: TJSONNumber (2147483648) is not a valid Byte value or conversion is not supported | 2147483648 | 2147483648 | True | [2147483648] | -1 | False 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
under: EJSONException: TJSONNumber (-2147483649) is not a valid Integer value or conversion is not supported | -2147483649 | EJSONException: TJSONNumber (-2147483649) is not a valid Byte value or conversion is not supported | EJSONException: TJSONNumber (-2147483649) is not a valid UInt64 value or conversion is not supported | -2147483649 | True | [-2147483649] | -1 | False 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
big: EJSONException: TJSONNumber (9223372036854775808) is not a valid Integer value or conversion is not supported | EJSONException: TJSONNumber (9223372036854775808) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONNumber (9223372036854775808) is not a valid Byte value or conversion is not supported | 9223372036854775808 | 9.22337203685478E18 | True | [9223372036854775808] | -1 | False 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
huge: EJSONException: TJSONNumber (1e20) is not a valid Integer value or conversion is not supported | EJSONException: TJSONNumber (1e20) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONNumber (1e20) is not a valid Byte value or conversion is not supported | EJSONException: TJSONNumber (1e20) is not a valid UInt64 value or conversion is not supported | 1E20 | True | [1e20] | -1 | False 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
neg: -1 | -1 | EJSONException: TJSONNumber (-1) is not a valid Byte value or conversion is not supported | EJSONException: TJSONNumber (-1) is not a valid UInt64 value or conversion is not supported | -1 | True | [-1] | -1 | True -1 | EInvalidCast: Invalid class typecast | TJSONNumber |
byte: 255 | 255 | 255 | 255 | 255 | True | [255] | 255 | True 255 | EInvalidCast: Invalid class typecast | TJSONNumber |
zero: 0 | 0 | 0 | 0 | 0 | False | [-0.0] | 0 | True 0 | EInvalidCast: Invalid class typecast | TJSONNumber |
s: 17 | 17 | 17 | 17 | 17 | True | [17] | 17 | True 17 | TJSONString | EInvalidCast: Invalid class typecast |
sexp: 100 | 100 | 100 | 100 | 100 | True | [1e2] | 100 | True 100 | TJSONString | EInvalidCast: Invalid class typecast |
sfrac: EJSONException: TJSONString ('2.5') is not a valid Integer value or conversion is not supported | EJSONException: TJSONString ('2.5') is not a valid Int64 value or conversion is not supported | EJSONException: TJSONString ('2.5') is not a valid Byte value or conversion is not supported | EJSONException: TJSONString ('2.5') is not a valid UInt64 value or conversion is not supported | 2.5 | True | [2.5] | -1 | False 0 | TJSONString | EInvalidCast: Invalid class typecast |
shex: 31 | 31 | 31 | 31 | EJSONException: TJSONString ('$1F') is not a valid Double value or conversion is not supported | EJSONException: TJSONString ('$1F') is not a valid Boolean value or conversion is not supported | [$1F] | 31 | True 31 | TJSONString | EInvalidCast: Invalid class typecast |
sx: 482 | 482 | EJSONException: TJSONString ('x1e2') is not a valid Byte value or conversion is not supported | 482 | EJSONException: TJSONString ('x1e2') is not a valid Double value or conversion is not supported | EJSONException: TJSONString ('x1e2') is not a valid Boolean value or conversion is not supported | [x1e2] | 482 | True 482 | TJSONString | EInvalidCast: Invalid class typecast |
spad: EJSONException: TJSONString ('17 ') is not a valid Integer value or conversion is not supported | EJSONException: TJSONString ('17 ') is not a valid Int64 value or conversion is not supported | EJSONException: TJSONString ('17 ') is not a valid Byte value or conversion is not supported | EJSONException: TJSONString ('17 ') is not a valid UInt64 value or conversion is not supported | 17 | True | [17 ] | -1 | False 0 | TJSONString | EInvalidCast: Invalid class typecast |
strue: EJSONException: TJSONString ('TRUE') is not a valid Integer value or conversion is not supported | EJSONException: TJSONString ('TRUE') is not a valid Int64 value or conversion is not supported | EJSONException: TJSONString ('TRUE') is not a valid Byte value or conversion is not supported | EJSONException: TJSONString ('TRUE') is not a valid UInt64 value or conversion is not supported | EJSONException: TJSONString ('TRUE') is not a valid Double value or conversion is not supported | True | [TRUE] | -1 | False 0 | TJSONString | EInvalidCast: Invalid class typecast |
t: 1 | 1 | 1 | 1 | 1 | True | [true] | 1 | True 1 | EInvalidCast: Invalid class typecast | EInvalidCast: Invalid class typecast |
f: 0 | 0 | 0 | 0 | 0 | False | [false] | 0 | True 0 | EInvalidCast: Invalid class typecast | EInvalidCast: Invalid class typecast |
n: EJSONException: TJSONNull ((TJSONNull @ ADDR)) is not a valid Integer value or conversion is not supported | EJSONException: TJSONNull ((TJSONNull @ ADDR)) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONNull ((TJSONNull @ ADDR)) is not a valid Byte value or conversion is not supported | EJSONException: TJSONNull ((TJSONNull @ ADDR)) is not a valid UInt64 value or conversion is not supported | EJSONException: TJSONNull ((TJSONNull @ ADDR)) is not a valid Double value or conversion is not supported | EJSONException: TJSONNull ((TJSONNull @ ADDR)) is not a valid Boolean value or conversion is not supported | [] | -1 | False 0 | EInvalidCast: Invalid class typecast | EInvalidCast: Invalid class typecast |
o: EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid Integer value or conversion is not supported | EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid Byte value or conversion is not supported | EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid UInt64 value or conversion is not supported | EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid Double value or conversion is not supported | EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid Boolean value or conversion is not supported | EJSONException: TJSONObject ((TJSONObject @ ADDR)) is not a valid string value or conversion is not supported | -1 | False 0 | EInvalidCast: Invalid class typecast | EInvalidCast: Invalid class typecast |
a: EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid Integer value or conversion is not supported | EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid Int64 value or conversion is not supported | EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid Byte value or conversion is not supported | EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid UInt64 value or conversion is not supported | EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid Double value or conversion is not supported | EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid Boolean value or conversion is not supported | EJSONException: TJSONArray ((TJSONArray @ ADDR)) is not a valid string value or conversion is not supported | -1 | False 0 | EInvalidCast: Invalid class typecast | EInvalidCast: Invalid class typecast |
-- enumerated and changed
a=1 b=[true,"x",null,{"c":2}] d="e" a="again"
TJSONTrue TJSONString TJSONNull TJSONObject
4 1 1
"a":1 3 again TRUE
"x" 3 [true,null,{"c":2}]
{"b":[true,null,{"c":2}],"dd":5,"a":"again"}
{"dd":5,"a":"again","e":[1]} 3
-- owned
["kept","owned by the array"] FALSE TRUE
freed owned by the array
kept
freed replaced
{"k":"kept","n":"owned by the object","p":"owned by the pair"}
freed owned by the object
freed owned by the pair
freed kept
-- cloned
{"a":[1,{"b":null}],"c":"d","e":true,"f":false,"g":1.5}
{"a":[1,{"b":null,"x":0},2],"c":"d","e":true,"f":false,"g":1.5,"h":"i"}
TJSONTrue TJSONNumber TRUE
-- malformed
The input value is not a valid JSON. Path '', line 1, position 1 (offset 0) |  0 1 1
The input value is not a valid JSON. Path '', line 1, position 4 (offset 3) |  3 1 4
The input value is not a valid JSON. Path '', line 1, position 2 (offset 1) |  1 1 2
The input value is not a valid JSON. Path '[1]', line 1, position 5 (offset 4) | [1] 4 1 5
The input value is not a valid JSON. Path '[0]', line 1, position 4 (offset 3) | [0] 3 1 4
The input value is not a valid JSON. Path 'a', line 1, position 6 (offset 5) | a 5 1 6
The input value is not a valid JSON. Path 'a', line 1, position 8 (offset 7) | a 7 1 8
The input value is not a valid JSON. Path '<null>', line 1, position 2 (offset 1) | <null> 1 1 2
The input value is not a valid JSON. Path 'a', line 1, position 8 (offset 7) | a 7 1 8
The input value is not a valid JSON. Path '[0]', line 1, position 4 (offset 3) | [0] 3 1 4
The input value is not a valid JSON. Path '', line 1, position 1 (offset 0) |  0 1 1
The input value is not a valid JSON. Path '', line 1, position 1 (offset 0) |  0 1 1
The input value is not a valid JSON. Path '', line 1, position 2 (offset 1) |  1 1 2
The input value is not a valid JSON. Path '', line 1, position 2 (offset 1) |  1 1 2
The input value is not a valid JSON. Path '', line 1, position 3 (offset 2) |  2 1 3
The input value is not a valid JSON. Path '', line 1, position 3 (offset 2) |  2 1 3
The input value is not a valid JSON. Path '', line 1, position 1 (offset 0) |  0 1 1
The input value is not a valid JSON. Path '', line 1, position 1 (offset 0) |  0 1 1
The input value is not a valid JSON. Path '', line 1, position 5 (offset 4) |  4 1 5
The input value is not a valid JSON. Path '', line 1, position 4 (offset 3) |  3 1 4
The input value is not a valid JSON. Path '', line 1, position 6 (offset 5) |  5 1 6
parsed: "a\nb"
The input value is not a valid JSON. Path '[0]', line 1, position 4 (offset 3) | [0] 3 1 4
The input value is not a valid JSON. Path 'a.b[2].c', line 1, position 21 (offset 20) | a.b[2].c 20 1 21
The input value is not a valid JSON. Path 'list[1]', line 4, position 7 (offset 30) | list[1] 30 4 7
The input value is not a valid JSON. Path '<null>', line 1, position 2 (offset 1) | <null> 1 1 2
The input value is not a valid JSON. Path '', line 1, position 2 (offset 1) |  1 1 2
The input value is not a valid JSON. Path '', line 1, position 2 (offset 1) |  1 1 2
The input value is not a valid JSON. Path 'a', line 1, position 8 (offset 7) | a 7 1 8
The input value is not a valid JSON. Path 'odd key[1].', line 1, position 19 (offset 18) | odd key[1]. 18 1 19
The input value is not a valid JSON. Path '', line 1, position 4 (offset 3) |  3 1 4
The input value is not a valid JSON. Path '[0]', line 1, position 3 (offset 2) | [0] 2 1 3
The input value is not a valid JSON. Path 'b', line 1, position 11 (offset 10) | b 10 1 11
32 nil
The nesting level  1 514
EJSONException EJSONException Exception
*)
