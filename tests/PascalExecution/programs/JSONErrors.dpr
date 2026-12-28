program JSONErrors;
{ ParseJSONValue's errors and TJSONNumber.Create of a text not a number (TO-DO-PAS "Native Pascal: ParseJSONValue's
  Errors and TJSONNumber.Create of a Text Not a Number, as dcc64"): for each document the path, offset, line and
  position of its error, its message checked against the one message of every error (or of nesting deeper than 512),
  and nil where it is not asked to raise. Paths of names and indexes, <null>, the parts of closed arrays and objects;
  control characters in strings, \u escapes cut short or not hexadecimal; lines ended by CR, LF or both; characters
  beyond ASCII, 2 bytes of UTF-8 and 4, where marks, names, digits or values were to come; UTF-8's preamble; nesting;
  the bytes' overload's offsets; TJSONNumber.Create's texts, and StrToFloat's text ending at #0. The output is dcc64
  37.0's. A text that ends after a comma in an object or after an array's opening bracket is left out: dcc64 37.0
  reads the byte after its end (the Language Reference's section 16, item 492). }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.JSON;

const
  BS = #92;
  NB = #$00A0;
  EA = #$00E9;
  Pair = #$D83D#$DE00;

function Shown(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    if (S[I] < ' ') or (S[I] > #126) then
      Result := Result + '#' + IntToStr(Ord(S[I]))
    else
      Result := Result + S[I];
  if Length(Result) > 60 then
    Result := Copy(Result, 1, 30) + '...(' + IntToStr(Length(S)) + ')';
end;

procedure Try1(const Doc: string);
var
  V: TJSONValue;
  Kind, Where: string;
begin
  V := TJSONValue.ParseJSONValue(Doc);
  if V <> nil then
  begin
    WriteLn('<', Shown(Doc), '> parsed ', V.ClassName, ' ', Shown(V.ToJSON));
    V.Free;
    Exit;
  end;
  try
    V := TJSONValue.ParseJSONValue(Doc, False, True);
    WriteLn('<', Shown(Doc), '> nil, then parsed ', V.ClassName);
    V.Free;
  except
    on E: EJSONParseException do
    begin
      Where := Format('Path ''%s'', line %d, position %d (offset %d)', [E.Path, E.Line, E.Position, E.Offset]);
      if E.Message = 'The input value is not a valid JSON. ' + Where then
        Kind := 'invalid'
      else if E.Message = 'The nesting level of JSON arrays / objects is greater than 512. ' + Where then
        Kind := 'nesting'
      else
        Kind := 'message ' + E.Message;
      WriteLn('<', Shown(Doc), '> ', Kind, ' | ', Shown(E.Path), ' ', E.Offset, ' ', E.Line, ' ', E.Position);
    end;
  end;
end;

procedure Paths;
begin
  WriteLn('-- paths');
  Try1('{"a":1,"b"}');
  Try1('{"a"');
  Try1('{"a":');
  Try1('{"a":[1,2');
  Try1('{,}');
  Try1('{"a":1,,"b":2}');
  Try1('{"a"::1}');
  Try1('{1:2}');
  Try1('{"a":}');
  Try1('{"a":1]');
  Try1('[1}');
  Try1('{"a":{"b":1}');
  Try1('{"a":{"b":1}}x');
  Try1('{"a":1} x');
  Try1('[,]');
  Try1('[1,,2]');
  Try1('[]x');
  Try1('[1]]');
  Try1('{"a b":[0,[1,[2,x]]]}');
  Try1('{"a.b":x}');
  Try1('{"a''b":x}');
  Try1('{"a' + BS + '"b":x}');
  Try1('{"a":1,x}');
  Try1('{"a":[1,2],"b":{"c":[1,]}}');
  Try1('[1,[2,[3,x]]]');
  Try1('{"a":{"b":{}},x}');
  Try1('[{"a":1} x]');
  Try1('{"":{"":x}}');
  Try1('{"a":"b" , "c" : x }');
  Try1('[[1],x]');
  Try1('[[1],2,x]');
  Try1('{"a":{}}x');
  Try1('[{}]x');
  Try1('[[]]x');
  Try1('{"a":{"b":1},"c":2}x');
  Try1('[{"a":1},{x}]');
  Try1('{"a":{x}}');
  Try1('[{');
  Try1('{"a":{');
  Try1('{"a":{}');
  Try1('[[[1]],x]');
  Try1('[1,{"a":1,"b":2}]x');
  Try1('[{"a":[1,2]},x]');
  Try1('[{"a":[]},x]');
  Try1('{"a":[{"b":1,x}]}');
  Try1('{"a":[{"b":1}, 2, {"c":[x]}]}');
  Try1('{"a":{"b":1},}');
  Try1('{"a":[1],}');
  Try1('[[1,2],[3,]]');
  Try1('{ x}');
  Try1('{ ');
  Try1('[ x');
  Try1('{"a":true x}');
  Try1('{"a":null,"b":nul}');
  Try1('[true,fals]');
  Try1('[true,false');
  Try1('[1,tru]');
  Try1('[1,[tru]]');
  Try1('{"a":[1,{"b":[2,tru]}]}');
  Try1('{"ab');
  Try1('{"a":1,"bc');
  Try1('{"a":1,"bc"');
  Try1('{"a":{"b');
  Try1('[{"b');
  Try1('{"x":{"a":1,"bc');
  Try1('{"x":[{"a":1},{"b' + BS + 'x":1}]}');
  Try1('{"":1}');
end;

procedure Values;
begin
  WriteLn('-- values');
  Try1('truex');
  Try1('true x');
  Try1(' true');
  Try1('true ');
  Try1('1 ');
  Try1('"a" ');
  Try1('falsy');
  Try1('-01');
  Try1('00');
  Try1('1e+');
  Try1('1E5');
  Try1('-0');
  Try1('123abc');
  Try1('[1x]');
  Try1('1.2.3');
  Try1('0x10');
  Try1('-Infinity');
  Try1('1e400');
  Try1('''a''');
  Try1('"a""b"');
end;

procedure Strings;
begin
  WriteLn('-- strings');
  Try1('"a' + #9 + 'b"');
  Try1('"a' + #0 + 'b"');
  Try1('"a' + #31 + 'b"');
  Try1('"a' + #127 + 'b"');
  Try1('"a' + #13 + 'b"');
  Try1('"' + #0);
  Try1('"a' + #0 + 'b"x');
  Try1('"' + BS + 'u0041"');
  Try1('"' + BS + 'uD83D' + BS + 'uDE00"');
  Try1('"' + BS + 'uDE00' + BS + 'uD83D"');
  Try1('"' + BS + 'u004G"');
  Try1('"' + BS + 'u00"');
  Try1('"' + BS + 'u"');
  Try1('"' + BS + 'u123"');
  Try1('"' + BS + 'uGGGG"');
  Try1('"' + BS + 'u 123"');
  Try1('"' + BS + 'U0041"');
  Try1('"' + BS + 'u12G4" x');
  Try1('["' + BS + 'u12G4"]');
  Try1('{"' + BS + 'u12G4":1}');
  Try1('[1,"' + BS + 'u12"]');
  Try1('{"a":"' + BS + 'u1"}');
  Try1('"' + BS + 'u1G"');
  Try1('"' + BS + 'u1G2"');
  Try1('"' + BS + 'u12G');
  Try1('"' + BS + 'u12' + BS + '"');
  Try1('"' + BS + 'u1"23"');
  Try1('"' + BS + 'u123"4"');
  Try1('"' + BS + 'u1234');
  Try1('"' + BS + 'u1234"');
  Try1('"' + BS + 'u12' + #10 + '4"');
  Try1('"' + BS + 'u12' + EA + '4"');
  Try1('"' + BS + 'u12' + EA + '"');
  Try1('"' + BS + 'u1' + EA + EA);
  Try1('"' + BS + 'u1' + EA + '"');
  Try1('"' + BS + 'u' + EA + '12"');
  Try1('{"a":1,"b' + BS + 'u12":1}');
  Try1('"' + BS + 'b' + BS + 'f' + BS + 'n' + BS + 'r' + BS + 't' + BS + '"' + BS + BS + BS + '/"');
  Try1('"' + BS + #10 + '"');
  Try1('"' + BS + '''"');
  Try1('"' + BS);
  Try1('"a' + BS + '"');
  Try1('"' + #$D800 + '"');
  Try1('"' + #$DC00 + #$D800 + '"');
  Try1('"' + EA + Pair + '"');
end;

procedure Lines;
begin
  WriteLn('-- lines');
  Try1('{' + #10 + '"a":' + #10 + 'x}');
  Try1('[' + #13#10 + '1,' + #13#10 + 'x]');
  Try1('[' + #13 + '1,' + #13 + 'x]');
  Try1('[1,' + #10#13 + 'x]');
  Try1('[1,' + #13#13 + 'x]');
  Try1('[1,' + #10#10 + 'x]');
  Try1('[1,' + #13#10#13#10 + 'x]');
  Try1('[1,' + #10#13#10 + 'x]');
  Try1('[1,' + #13#13#10 + 'x]');
  Try1('[1,' + #10#13#13 + 'x]');
  Try1('["a' + #13#10 + 'b",x]');
  Try1('["a' + #10#13 + 'b",x]');
  Try1('["' + #10#13#10 + '",x]');
  Try1('[1,' + #13 + '"ab' + #13 + '",x]');
  Try1('[1,' + #10);
  Try1(#10);
  Try1(#13#10 + '1');
  Try1('1' + #13#10);
  Try1('[1]' + #13#10);
  Try1('[1]' + #13#10 + 'x');
  Try1('[' + #9 + '1,' + #11 + '2]');
  Try1('[' + #12 + '1]');
  Try1('[1' + #0 + ']');
end;

procedure Beyond(const C: string);
begin
  Try1(C + '1');
  Try1(' ' + C + '1');
  Try1('1' + C);
  Try1('1' + C + 'x');
  Try1('1' + C + C);
  Try1('1.5' + C);
  Try1('-1' + C);
  Try1('1 ' + C);
  Try1('"a"' + C);
  Try1('true' + C);
  Try1('[1]' + C);
  Try1('{}' + C);
  Try1('[' + C + ']');
  Try1('[ ' + C + ']');
  Try1('[1' + C + ']');
  Try1('[1 ' + C + ']');
  Try1('["a"' + C + ']');
  Try1('[[]' + C + ']');
  Try1('[1' + C + ',2]');
  Try1('[1,' + C + ']');
  Try1('{' + C + '}');
  Try1('{"a"' + C + ':1}');
  Try1('{"a":' + C + '1}');
  Try1('{"a":1' + C + '}');
  Try1('{"a":"b"' + C + '}');
  Try1('{"a":1,' + C + '}');
  Try1('-' + C);
  Try1('1.' + C);
  Try1('1e' + C);
  Try1('1e+' + C);
  Try1('t' + C);
  Try1('"' + BS + C + '"');
  Try1('"' + BS + 'u1' + C + '2345"');
  Try1('[-' + C + ']');
  Try1('["' + C + '",x]');
  Try1('{"' + C + '":x}');
end;

procedure Others;
begin
  WriteLn('-- beyond ASCII');
  Beyond(NB);
  Beyond(Pair);
  Try1('[' + #$2028 + '1]');
  Try1('[' + #$D800 + ']');
  Try1('["' + #$D800 + 'a",x]');
  Try1('[1' + #$D800 + ']');
  Try1('1' + #$D800);
  WriteLn('-- preamble');
  Try1(#$FEFF + '1');
  Try1(#$FEFF + 'x');
  Try1(#$FEFF + '[1,x]');
  Try1(#$FEFF + #10 + 'x');
  Try1(' ' + #$FEFF + '1');
  Try1('[' + #$FEFF + '1]');
  Try1(#$FEFF#$FEFF + '1');
  Try1(#$FEFF);
  WriteLn('-- nesting');
  Try1(StringOfChar('[', 512) + StringOfChar(']', 512));
  Try1(StringOfChar('[', 513) + StringOfChar(']', 513));
  Try1(StringOfChar('[', 512) + '{');
  Try1(StringOfChar('[', 511) + '{"a":{}}' + StringOfChar(']', 511));
  Try1(StringOfChar('[', 511) + '{"a":1}' + StringOfChar(']', 511));
  Try1(StringOfChar('[', 512) + '1' + StringOfChar(']', 511) + ',x]');
  Try1('{"x":' + StringOfChar('[', 512));
  Try1('[' + #10 + StringOfChar('[', 512));
end;

procedure Bytes1(const S: string; Offset: Integer; IsUTF8: Boolean);
var
  V: TJSONValue;
begin
  V := TJSONValue.ParseJSONValue(TEncoding.UTF8.GetBytes(S), Offset, IsUTF8);
  if V = nil then
    WriteLn('bytes <', Shown(S), '> ', Offset, ' ', IsUTF8, ' nil')
  else
  begin
    WriteLn('bytes <', Shown(S), '> ', Offset, ' ', IsUTF8, ' parsed ', V.ToJSON);
    V.Free;
  end;
end;

procedure Bytes;
var
  U: Boolean;
begin
  WriteLn('-- bytes');
  for U := False to True do
  begin
    Bytes1('[1]', 3, U);
    Bytes1('[1]', 4, U);
    Bytes1('[1]', 100, U);
    Bytes1('[1]', -1, U);
    Bytes1('', 0, U);
    Bytes1(' 1', 1, U);
    Bytes1('[1] ', 0, U);
    Bytes1('[1]x', 0, U);
  end;
  Bytes1('{"' + EA + '":1}', 0, True);
end;

procedure Number1(const S: string);
var
  N: TJSONNumber;
begin
  try
    N := TJSONNumber.Create(S);
    try
      WriteLn('number <', Shown(S), '> made: <', Shown(N.Value), '>');
    finally
      N.Free;
    end;
  except
    on E: Exception do
      WriteLn('number <', Shown(S), '> ', E.ClassName, ': ', Shown(E.Message));
  end;
end;

procedure Float1(const S: string);
var
  E: Extended;
  D: Double;
  Text: string;
begin
  try
    Text := FloatToStr(StrToFloat(S));
  except
    on X: Exception do
      Text := X.ClassName + ': ' + Shown(X.Message);
  end;
  WriteLn('StrToFloat <', Shown(S), '> ', Text);
  WriteLn('  ', TryStrToFloat(S, E), ' ', TryStrToFloat(S, D), ' ', FloatToStr(StrToFloatDef(S, 7)));
end;

procedure Numbers;
var
  V, C: TJSONValue;
  N: TJSONNumber;
begin
  WriteLn('-- numbers');
  Number1('');
  Number1(' ');
  Number1(#9);
  Number1(#0 + ' ');
  Number1('abc');
  Number1('1x');
  Number1(' 1 ');
  Number1(#9 + '1');
  Number1('1' + #9);
  Number1('1e5');
  Number1('0x10');
  Number1('$10');
  Number1('nan');
  Number1('-INF');
  Number1('Infinity');
  Number1('-NaN');
  Number1('1,5');
  Number1('-');
  Number1('+1');
  Number1('.5');
  Number1('1.');
  Number1('.');
  Number1('1.e5');
  Number1('1e');
  Number1('1e308');
  Number1('1e309');
  Number1('1e-400');
  Number1('1d5');
  Number1('1 000');
  Number1(NB + '1');
  Number1('1' + #0 + 'x');
  Number1(' ' + #0 + '1');
  FormatSettings.DecimalSeparator := ',';
  Number1('1.5');
  Number1('1,5');
  FormatSettings.DecimalSeparator := '.';
  N := TJSONNumber.Create(1.0 / 0.0);
  WriteLn('infinity ', N.ToJSON);
  N.Free;
  V := TJSONValue.ParseJSONValue('[1e400,-0,1E5]', False, True);
  try
    C := TJSONValue(V.Clone);
    WriteLn('clone ', C.ToJSON);
    C.Free;
  except
    on E: Exception do
      WriteLn('clone ', E.ClassName, ': ', E.Message);
  end;
  V.Free;
  Float1('1' + #0);
  Float1('1' + #0 + 'x');
  Float1(#0 + '1');
  Float1('1.5' + #0 + 'e5');
  Float1('1 ' + #0 + 'x');
  Float1('nan' + #0);
  Float1('1e' + #0);
  Float1(#0);
end;

begin
  try
    Paths;
    Values;
    Strings;
    Lines;
    Others;
    Bytes;
    Numbers;
  except
    on E: Exception do
      WriteLn('unhandled ', E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
-- paths
<{"a":1,"b"}> invalid | b 10 1 11
<{"a"> invalid | a 4 1 5
<{"a":> invalid | a 5 1 6
<{"a":[1,2> invalid | a[1] 9 1 10
<{,}> invalid | <null> 1 1 2
<{"a":1,,"b":2}> invalid | <null> 7 1 8
<{"a"::1}> invalid | a 5 1 6
<{1:2}> invalid | <null> 1 1 2
<{"a":}> invalid | a 5 1 6
<{"a":1]> invalid | a 6 1 7
<[1}> invalid | [0] 2 1 3
<{"a":{"b":1}> invalid | a.b 12 1 13
<{"a":{"b":1}}x> invalid | a.b 13 1 14
<{"a":1} x> invalid | a 8 1 9
<[,]> invalid |  1 1 2
<[1,,2]> invalid | [0] 3 1 4
<[]x> invalid |  2 1 3
<[1]]> invalid | [0] 3 1 4
<{"a b":[0,[1,[2,x]]]}> invalid | a b[1][1][0] 16 1 17
<{"a.b":x}> invalid | a.b 7 1 8
<{"a'b":x}> invalid | a'b 7 1 8
<{"a\"b":x}> invalid | a"b 8 1 9
<{"a":1,x}> invalid | <null> 7 1 8
<{"a":[1,2],"b":{"c":[1,]}}> invalid | b.c[0] 23 1 24
<[1,[2,[3,x]]]> invalid | [1][1][0] 9 1 10
<{"a":{"b":{}},x}> invalid | <null> 14 1 15
<[{"a":1} x]> invalid | [0].a 9 1 10
<{"":{"":x}}> invalid |  8 1 9
<{"a":"b" , "c" : x }> invalid | c 17 1 18
<[[1],x]> invalid | [0][0] 5 1 6
<[[1],2,x]> invalid | [1] 7 1 8
<{"a":{}}x> invalid | a 8 1 9
<[{}]x> invalid | [0] 4 1 5
<[[]]x> invalid | [0] 4 1 5
<{"a":{"b":1},"c":2}x> invalid | c 19 1 20
<[{"a":1},{x}]> invalid | [1].<null> 10 1 11
<{"a":{x}}> invalid | a.<null> 6 1 7
<[{> invalid | [0] 2 1 3
<{"a":{> invalid | a 6 1 7
<{"a":{}> invalid | a 7 1 8
<[[[1]],x]> invalid | [0][0][0] 7 1 8
<[1,{"a":1,"b":2}]x> invalid | [1].b 17 1 18
<[{"a":[1,2]},x]> invalid | [0].a[1] 13 1 14
<[{"a":[]},x]> invalid | [0].a 10 1 11
<{"a":[{"b":1,x}]}> invalid | a[0].<null> 13 1 14
<{"a":[{"b":1}, 2, {"c":[x]}]}> invalid | a[2].c 24 1 25
<{"a":{"b":1},}> invalid | a.b 13 1 14
<{"a":[1],}> invalid | a[0] 9 1 10
<[[1,2],[3,]]> invalid | [1][0] 10 1 11
<{ x}> invalid | <null> 2 1 3
<{ > invalid |  2 1 3
<[ x> invalid |  2 1 3
<{"a":true x}> invalid | a 10 1 11
<{"a":null,"b":nul}> invalid | b 14 1 15
<[true,fals]> invalid | [0] 6 1 7
<[true,false> invalid | [1] 11 1 12
<[1,tru]> invalid | [0] 3 1 4
<[1,[tru]]> invalid | [1] 4 1 5
<{"a":[1,{"b":[2,tru]}]}> invalid | a[1].b[0] 16 1 17
<{"ab> invalid |  4 1 5
<{"a":1,"bc> invalid |  10 1 11
<{"a":1,"bc"> invalid | bc 11 1 12
<{"a":{"b> invalid | a. 8 1 9
<[{"b> invalid | [0]. 4 1 5
<{"x":{"a":1,"bc> invalid | x. 15 1 16
<{"x":[{"a":1},{"b\x":1}]}> invalid | x[1]. 18 1 19
<{"":1}> parsed TJSONObject {"":1}
-- values
<truex> invalid |  4 1 5
<true x> invalid |  4 1 5
< true> parsed TJSONTrue true
<true > invalid |  4 1 5
<1 > invalid |  1 1 2
<"a" > invalid |  3 1 4
<falsy> invalid |  0 1 1
<-01> invalid |  2 1 3
<00> invalid |  1 1 2
<1e+> invalid |  3 1 4
<1E5> parsed TJSONNumber 1E5
<-0> parsed TJSONNumber -0
<123abc> invalid |  3 1 4
<[1x]> invalid | [0] 2 1 3
<1.2.3> invalid |  3 1 4
<0x10> invalid |  1 1 2
<-Infinity> invalid |  1 1 2
<1e400> parsed TJSONNumber 1e400
<'a'> invalid |  0 1 1
<"a""b"> invalid |  3 1 4
-- strings
<"a#9b"> parsed TJSONString "a\tb"
<"a#0b"> parsed TJSONString "a\u0000b"
<"a#31b"> parsed TJSONString "a\u001Fb"
<"a#127b"> parsed TJSONString "a#127b"
<"a#13b"> parsed TJSONString "a\rb"
<"#0> invalid |  2 1 3
<"a#0b"x> invalid |  5 1 6
<"\u0041"> parsed TJSONString "A"
<"\uD83D\uDE00"> parsed TJSONString "\uD83D\uDE00"
<"\uDE00\uD83D"> parsed TJSONString "\uDE00\uD83D"
<"\u004G"> invalid |  6 1 7
<"\u00"> invalid |  3 1 4
<"\u"> invalid |  3 1 4
<"\u123"> invalid |  3 1 4
<"\uGGGG"> invalid |  3 1 4
<"\u 123"> invalid |  3 1 4
<"\U0041"> invalid |  2 1 3
<"\u12G4" x> invalid |  5 1 6
<["\u12G4"]> invalid | [0] 6 1 7
<{"\u12G4":1}> invalid |  6 1 7
<[1,"\u12"]> invalid | [1] 6 1 7
<{"a":"\u1"}> invalid | a 8 1 9
<"\u1G"> invalid |  3 1 4
<"\u1G2"> invalid |  3 1 4
<"\u12G> invalid |  3 1 4
<"\u12\"> invalid |  3 1 4
<"\u1"23"> invalid |  4 1 5
<"\u123"4"> invalid |  6 1 7
<"\u1234> invalid |  3 1 4
<"\u1234"> parsed TJSONString "\u1234"
<"\u12#104"> invalid |  5 1 6
<"\u12#2334"> invalid |  5 1 6
<"\u12#233"> invalid |  5 1 6
<"\u1#233#233> invalid |  4 1 5
<"\u1#233"> invalid |  3 1 4
<"\u#23312"> invalid |  3 1 4
<{"a":1,"b\u12":1}> invalid |  13 1 14
<"\b\f\n\r\t\"\\\/"> parsed TJSONString "\b\f\n\r\t\"\\/"
<"\#10"> invalid |  2 1 3
<"\'"> invalid |  2 1 3
<"\> invalid |  2 1 3
<"a\"> invalid |  4 1 5
<"#55296"> parsed TJSONString "\uFFFD"
<"#56320#55296"> parsed TJSONString "\uFFFD\uFFFD"
<"#233#55357#56832"> parsed TJSONString "\u00E9\uD83D\uDE00"
-- lines
<{#10"a":#10x}> invalid | a 7 3 1
<[#13#101,#13#10x]> invalid | [0] 7 3 1
<[#131,#13x]> invalid | [0] 5 3 1
<[1,#10#13x]> invalid | [0] 5 2 1
<[1,#13#13x]> invalid | [0] 5 3 1
<[1,#10#10x]> invalid | [0] 5 3 1
<[1,#13#10#13#10x]> invalid | [0] 7 3 1
<[1,#10#13#10x]> invalid | [0] 6 3 1
<[1,#13#13#10x]> invalid | [0] 6 3 1
<[1,#10#13#13x]> invalid | [0] 6 3 1
<["a#13#10b",x]> invalid | [0] 8 2 4
<["a#10#13b",x]> invalid | [0] 8 2 4
<["#10#13#10",x]> invalid | [0] 7 3 3
<[1,#13"ab#13",x]> invalid | [1] 10 3 3
<[1,#10> invalid | [0] 4 2 1
<#10> invalid |  1 2 1
<#13#101> parsed TJSONNumber 1
<1#13#10> invalid |  1 1 2
<[1]#13#10> parsed TJSONArray [1]
<[1]#13#10x> invalid | [0] 5 2 1
<[#91,#112]> invalid | [0] 4 1 5
<[#121]> invalid |  1 1 2
<[1#0]> invalid | [0] 2 1 3
-- beyond ASCII
<#1601> invalid |  0 1 1
< #1601> invalid |  1 1 2
<1#160> parsed TJSONNumber 1
<1#160x> invalid |  3 1 3
<1#160#160> invalid |  3 1 3
<1.5#160> parsed TJSONNumber 1.5
<-1#160> parsed TJSONNumber -1
<1 #160> invalid |  1 1 2
<"a"#160> invalid |  3 1 4
<true#160> invalid |  4 1 5
<[1]#160> invalid | [0] 3 1 4
<{}#160> invalid |  2 1 3
<[#160]> invalid |  3 1 3
<[ #160]> invalid |  4 1 4
<[1#160]> invalid | [0] 4 1 4
<[1 #160]> invalid | [0] 5 1 5
<["a"#160]> invalid | [0] 6 1 6
<[[]#160]> invalid | [0] 5 1 5
<[1#160,2]> invalid | [0] 4 1 4
<[1,#160]> invalid | [0] 3 1 4
<{#160}> invalid | <null> 3 1 3
<{"a"#160:1}> invalid | a 6 1 6
<{"a":#1601}> invalid | a 5 1 6
<{"a":1#160}> invalid | a 8 1 8
<{"a":"b"#160}> invalid | a 10 1 10
<{"a":1,#160}> invalid | <null> 9 1 9
<-#160> invalid |  3 1 3
<1.#160> invalid |  4 1 4
<1e#160> invalid |  4 1 4
<1e+#160> invalid |  5 1 5
<t#160> invalid |  0 1 1
<"\#160"> invalid |  2 1 3
<"\u1#1602345"> invalid |  4 1 5
<[-#160]> invalid | [0] 4 1 4
<["#160",x]> invalid | [0] 6 1 6
<{"#160":x}> invalid | #160 6 1 6
<#55357#568321> invalid |  0 1 1
< #55357#568321> invalid |  1 1 2
<1#55357#56832> parsed TJSONNumber 1
<1#55357#56832x> invalid |  5 1 3
<1#55357#56832#55357#56832> invalid |  5 1 3
<1.5#55357#56832> parsed TJSONNumber 1.5
<-1#55357#56832> parsed TJSONNumber -1
<1 #55357#56832> invalid |  1 1 2
<"a"#55357#56832> invalid |  3 1 4
<true#55357#56832> invalid |  4 1 5
<[1]#55357#56832> invalid | [0] 3 1 4
<{}#55357#56832> invalid |  2 1 3
<[#55357#56832]> invalid |  5 1 3
<[ #55357#56832]> invalid |  6 1 4
<[1#55357#56832]> invalid | [0] 6 1 4
<[1 #55357#56832]> invalid | [0] 7 1 5
<["a"#55357#56832]> invalid | [0] 8 1 6
<[[]#55357#56832]> invalid | [0] 7 1 5
<[1#55357#56832,2]> invalid | [0] 6 1 4
<[1,#55357#56832]> invalid | [0] 3 1 4
<{#55357#56832}> invalid | <null> 5 1 3
<{"a"#55357#56832:1}> invalid | a 8 1 6
<{"a":#55357#568321}> invalid | a 5 1 6
<{"a":1#55357#56832}> invalid | a 10 1 8
<{"a":"b"#55357#56832}> invalid | a 12 1 10
<{"a":1,#55357#56832}> invalid | <null> 11 1 9
<-#55357#56832> invalid |  5 1 3
<1.#55357#56832> invalid |  6 1 4
<1e#55357#56832> invalid |  6 1 4
<1e+#55357#56832> invalid |  7 1 5
<t#55357#56832> invalid |  0 1 1
<"\#55357#56832"> invalid |  2 1 3
<"\u1#55357#568322345"> invalid |  4 1 5
<[-#55357#56832]> invalid | [0] 6 1 4
<["#55357#56832",x]> invalid | [0] 8 1 6
<{"#55357#56832":x}> invalid | #55357#56832 8 1 6
<[#82321]> invalid |  4 1 3
<[#55296]> invalid |  4 1 3
<["#55296a",x]> invalid | [0] 8 1 7
<[1#55296]> invalid | [0] 5 1 4
<1#55296> parsed TJSONNumber 1
-- preamble
<#652791> parsed TJSONNumber 1
<#65279x> invalid |  3 1 2
<#65279[1,x]> invalid | [0] 6 1 5
<#65279#10x> invalid |  4 2 1
< #652791> invalid |  1 1 2
<[#652791]> invalid |  4 1 3
<#65279#652791> invalid |  3 1 2
<#65279> invalid |  3 1 2
-- nesting
<[[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1024)> parsed TJSONArray [[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1024)
<[[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1026)> nesting |  513 1 514
<[[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(513)> nesting |  512 1 513
<[[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1030)> nesting |  516 1 517
<[[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1029)> parsed TJSONArray [[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1029)
<[[[[[[[[[[[[[[[[[[[[[[[[[[[[[[...(1027)> invalid | [0][0][0][0][0][0][0][0][0][0]...(1536) 1025 1 1026
<{"x":[[[[[[[[[[[[[[[[[[[[[[[[[...(517)> nesting |  517 1 518
<[#10[[[[[[[[[[[[[[[[[[[[[[[[[[...(514)> nesting |  514 2 513
-- bytes
bytes <[1]> 3 FALSE nil
bytes <[1]> 4 FALSE nil
bytes <[1]> 100 FALSE nil
bytes <[1]> -1 FALSE nil
bytes <> 0 FALSE nil
bytes < 1> 1 FALSE parsed 1
bytes <[1] > 0 FALSE parsed [1]
bytes <[1]x> 0 FALSE nil
bytes <[1]> 3 TRUE nil
bytes <[1]> 4 TRUE nil
bytes <[1]> 100 TRUE nil
bytes <[1]> -1 TRUE nil
bytes <> 0 TRUE nil
bytes < 1> 1 TRUE parsed 1
bytes <[1] > 0 TRUE parsed [1]
bytes <[1]x> 0 TRUE nil
bytes <{"#233":1}> 0 TRUE parsed {"\u00E9":1}
-- numbers
number <> made: <>
number < > made: < >
number <#9> made: <#9>
number <#0 > made: <#0 >
number <abc> EConvertError: 'abc' is not a valid floating point value
number <1x> EConvertError: '1x' is not a valid floating point value
number < 1 > made: < 1 >
number <#91> EConvertError: '#91' is not a valid floating point value
number <1#9> EConvertError: '1#9' is not a valid floating point value
number <1e5> made: <1e5>
number <0x10> EConvertError: '0x10' is not a valid floating point value
number <$10> EConvertError: '$10' is not a valid floating point value
number <nan> made: <nan>
number <-INF> made: <-INF>
number <Infinity> EConvertError: 'Infinity' is not a valid floating point value
number <-NaN> EConvertError: '-NaN' is not a valid floating point value
number <1,5> EConvertError: '1,5' is not a valid floating point value
number <-> EConvertError: '-' is not a valid floating point value
number <+1> made: <+1>
number <.5> made: <.5>
number <1.> made: <1.>
number <.> EConvertError: '.' is not a valid floating point value
number <1.e5> made: <1.e5>
number <1e> EConvertError: '1e' is not a valid floating point value
number <1e308> made: <1e308>
number <1e309> EConvertError: '1e309' is not a valid floating point value
number <1e-400> made: <1e-400>
number <1d5> EConvertError: '1d5' is not a valid floating point value
number <1 000> EConvertError: '1 000' is not a valid floating point value
number <#1601> EConvertError: '#1601' is not a valid floating point value
number <1#0x> made: <1#0x>
number < #01> EConvertError: ' #01' is not a valid floating point value
number <1.5> made: <1.5>
number <1,5> EConvertError: '1,5' is not a valid floating point value
infinity INF
clone EConvertError: '1e400' is not a valid floating point value
StrToFloat <1#0> 1
  TRUE TRUE 1
StrToFloat <1#0x> 1
  TRUE TRUE 1
StrToFloat <#01> EConvertError: '#01' is not a valid floating point value
  FALSE FALSE 7
StrToFloat <1.5#0e5> 1.5
  TRUE TRUE 1.5
StrToFloat <1 #0x> 1
  TRUE TRUE 1
StrToFloat <nan#0> NAN
  TRUE TRUE NAN
StrToFloat <1e#0> EConvertError: '1e#0' is not a valid floating point value
  FALSE FALSE 7
StrToFloat <#0> EConvertError: '#0' is not a valid floating point value
  FALSE FALSE 7
*)
