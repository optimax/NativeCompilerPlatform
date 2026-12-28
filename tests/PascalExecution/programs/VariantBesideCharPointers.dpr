program VariantBesideCharPointers;
{ A Variant or an OleVariant beside a character pointer in + and the comparisons, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: A Variant Beside a Character Pointer Lowered, as dcc64"): the variant converted to a short string, its
  text's first 255 bytes in the ANSI code page (a character beyond it narrowed), compared with a PAnsiChar's bytes as
  bytes, either first (nil ''), and joined with a PAnsiChar's bytes or a PChar's characters converted to the ANSI code page
  into an AnsiString, either first, then joined on as an AnsiString is; a number's and a Boolean's text; Null's
  EVariantTypeCastError, Unassigned's ''; in a routine, a unit's method and the main block, a temporary string's pointer
  read before its string goes. A Variant compared with a PChar is not here: dcc64's result of it varies with memory it
  should not read (the Language Reference's section 3.2, item 5). dcc64's output, the same at -O0 and -O2. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants, VariantBesideCharPointersUnit;

procedure T(const S: ShortString); overload;
begin
  WriteLn('ShortString ', Length(S));
end;

procedure T(const S: AnsiString); overload;
var
  I: Integer;
begin
  Write('AnsiString ', Length(S), ' cp', StringCodePage(S), ' [');
  if Length(S) > 24 then Write(Copy(S, 1, 4), '..', Copy(S, Length(S) - 3, 4))
  else
    for I := 1 to Length(S) do
      if Ord(S[I]) < 128 then Write(S[I]) else Write('#', Ord(S[I]));
  WriteLn(']');
end;

procedure T(const S: UnicodeString); overload;
begin
  WriteLn('string ', Length(S));
end;

procedure T(const V: Variant); overload;
begin
  WriteLn('Variant');
end;

procedure Compare(const V: Variant; PA: PAnsiChar; PC: PChar);
begin
  WriteLn('VA ', V = PA, ' ', V <> PA, ' ', V < PA, ' ', V > PA, ' ', V <= PA, ' ', V >= PA);
  WriteLn('AV ', PA = V, ' ', PA <> V, ' ', PA < V, ' ', PA > V, ' ', PA <= V, ' ', PA >= V);
  T(V + PA);
  T(PA + V);
  T(V + PC);
  T(PC + V);
end;

{ A PAnsiChar or an open array of AnsiChar of more than 255 characters beside a Variant: its first 255, a PChar's all. }
procedure Long(const A: AnsiString; const W: string);
var
  V: Variant;
  PA: PAnsiChar;
  PC: PChar;
  I: Integer;
  Buf: array[0..299] of AnsiChar;
  procedure Opened(const AA: array of AnsiChar);
  begin
    T(V + AA);
    T(AA + V);
    WriteLn(V = AA, ' ', AA <> V, ' ', V < AA);
    T(Concat(V, AA));
    T(Concat(AA, V));
  end;
begin
  PA := PAnsiChar(A);
  PC := PChar(W);
  I := 1;
  V := 'vv';
  T(V + PA);
  T(PA + V);
  T(V + PC);
  T(PC + V);
  T(Concat(V, PA));
  T(Concat(PA, V));
  T(Concat(V, PC));
  T(Concat(PC, V));
  T(Concat(PA, I, V));
  T(Concat(V, PA, PA));
  T(V + PA + PA);
  for I := 0 to 299 do Buf[I] := A[I + 1];
  I := 1;
  Opened(Buf);
  V := AnsiString(StringOfChar('a', 255));
  WriteLn(V = PA, ' ', PA = V, ' ', V < PA, ' ', PA > V);
  Opened(Buf);
  V := 3;
  T(Concat(V, I, PA));
end;

var
  V: Variant;
  OV: OleVariant;
  PA: PAnsiChar;
  PC: PChar;
  S: string;
  Joiner: TCharJoiner;
begin
  Compare('abc', 'abc', 'abc');
  Compare('abc', 'abd', 'abd');
  Compare('abd', 'abc', 'abc');
  Compare('a', 'B', 'B');
  Compare('B', 'a', 'a');
  Compare('', '', '');
  Compare('x', nil, nil);
  Compare('', nil, nil);
  Compare(12, '12', '12');
  Compare(12, '9', '9');
  Compare(1.5, '1.5', '1.5');
  Compare(True, 'True', 'True');
  Compare(#$E9, #$E9, #$E9);
  Compare(#$E9, 'f', 'f');
  Compare(#$0101, 'a', #$0101);
  Compare(#$0101, '?', 'a');
  Compare('a'#$0101, 'a', 'a'#$0101);
  Compare(#$20AC, 'x', #$20AC);
  S := StringOfChar('v', 300);
  V := S;
  PA := 'pq';
  PC := 'rs';
  T(V + PA);
  T(PA + V);
  T(V + PC);
  T(PC + V);
  WriteLn(V = PA, ' ', V > PA, ' ', PA < V);
  WriteLn(V = PAnsiChar(AnsiString(StringOfChar('v', 255))), ' ', V = PAnsiChar(AnsiString(S)),
    ' ', PAnsiChar(AnsiString(StringOfChar('v', 255))) = V);
  Long(AnsiString(StringOfChar('a', 299)) + 'z', StringOfChar('w', 299) + 'y');
  V := 'ab';
  T(V + PA + 'x');
  T(V + PA + PA);
  T(PA + V + PA);
  T(V + PC + PC);
  T(V + PA + S);
  T(V + PAnsiChar(AnsiString(S)));
  OV := 'ole';
  T(OV + PA);
  T(PA + OV);
  T(OV + PC);
  WriteLn(OV = PA, ' ', PA <> OV, ' ', OV > PA);
  V := Null;
  try
    T(V + PA);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  try
    WriteLn(PA = V);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  V := Unassigned;
  T(V + PA);
  T(PC + V);
  WriteLn(V = PA, ' ', V < PA);
  Joiner := TCharJoiner.Create;
  Joiner.Tag := 'tag';
  WriteLn(Joiner.Join('xy', 'zw'));
  WriteLn(Joiner.Join('tag', 'tag'));
  WriteLn(TCharJoiner.Order(3, '3'), ' ', TCharJoiner.Order(3, '4'), ' ', TCharJoiner.Order(5, '4'));
  Joiner.Free;
end.
(* Output:
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 6 cp1252 [abcabc]
AnsiString 6 cp1252 [abcabc]
AnsiString 6 cp1252 [abcabc]
AnsiString 6 cp1252 [abcabc]
VA FALSE TRUE TRUE FALSE TRUE FALSE
AV FALSE TRUE FALSE TRUE FALSE TRUE
AnsiString 6 cp1252 [abcabd]
AnsiString 6 cp1252 [abdabc]
AnsiString 6 cp1252 [abcabd]
AnsiString 6 cp1252 [abdabc]
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 6 cp1252 [abdabc]
AnsiString 6 cp1252 [abcabd]
AnsiString 6 cp1252 [abdabc]
AnsiString 6 cp1252 [abcabd]
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 2 cp1252 [aB]
AnsiString 2 cp1252 [Ba]
AnsiString 2 cp1252 [aB]
AnsiString 2 cp1252 [Ba]
VA FALSE TRUE TRUE FALSE TRUE FALSE
AV FALSE TRUE FALSE TRUE FALSE TRUE
AnsiString 2 cp1252 [Ba]
AnsiString 2 cp1252 [aB]
AnsiString 2 cp1252 [Ba]
AnsiString 2 cp1252 [aB]
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 0 cp1252 []
AnsiString 0 cp1252 []
AnsiString 0 cp1252 []
AnsiString 0 cp1252 []
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 1 cp1252 [x]
AnsiString 1 cp1252 [x]
AnsiString 1 cp1252 [x]
AnsiString 1 cp1252 [x]
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 0 cp1252 []
AnsiString 0 cp1252 []
AnsiString 0 cp1252 []
AnsiString 0 cp1252 []
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 4 cp1252 [1212]
AnsiString 4 cp1252 [1212]
AnsiString 4 cp1252 [1212]
AnsiString 4 cp1252 [1212]
VA FALSE TRUE TRUE FALSE TRUE FALSE
AV FALSE TRUE FALSE TRUE FALSE TRUE
AnsiString 3 cp1252 [129]
AnsiString 3 cp1252 [912]
AnsiString 3 cp1252 [129]
AnsiString 3 cp1252 [912]
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 6 cp1252 [1.51.5]
AnsiString 6 cp1252 [1.51.5]
AnsiString 6 cp1252 [1.51.5]
AnsiString 6 cp1252 [1.51.5]
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 8 cp1252 [TrueTrue]
AnsiString 8 cp1252 [TrueTrue]
AnsiString 8 cp1252 [TrueTrue]
AnsiString 8 cp1252 [TrueTrue]
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 2 cp1252 [#233#233]
AnsiString 2 cp1252 [#233#233]
AnsiString 2 cp1252 [#233#233]
AnsiString 2 cp1252 [#233#233]
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 2 cp1252 [#233f]
AnsiString 2 cp1252 [f#233]
AnsiString 2 cp1252 [#233f]
AnsiString 2 cp1252 [f#233]
VA TRUE FALSE FALSE FALSE TRUE TRUE
AV TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString 2 cp1252 [aa]
AnsiString 2 cp1252 [aa]
AnsiString 2 cp1252 [aa]
AnsiString 2 cp1252 [aa]
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 2 cp1252 [a?]
AnsiString 2 cp1252 [?a]
AnsiString 2 cp1252 [aa]
AnsiString 2 cp1252 [aa]
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 3 cp1252 [aaa]
AnsiString 3 cp1252 [aaa]
AnsiString 4 cp1252 [aaaa]
AnsiString 4 cp1252 [aaaa]
VA FALSE TRUE FALSE TRUE FALSE TRUE
AV FALSE TRUE TRUE FALSE TRUE FALSE
AnsiString 2 cp1252 [#128x]
AnsiString 2 cp1252 [x#128]
AnsiString 2 cp1252 [#128#128]
AnsiString 2 cp1252 [#128#128]
AnsiString 257 cp1252 [vvvv..vvpq]
AnsiString 257 cp1252 [pqvv..vvvv]
AnsiString 257 cp1252 [vvvv..vvrs]
AnsiString 257 cp1252 [rsvv..vvvv]
FALSE TRUE TRUE
TRUE TRUE TRUE
AnsiString 257 cp1252 [vvaa..aaaa]
AnsiString 257 cp1252 [aaaa..aavv]
AnsiString 302 cp1252 [vvww..wwwy]
AnsiString 302 cp1252 [wwww..wyvv]
AnsiString 257 cp1252 [vvaa..aaaa]
AnsiString 257 cp1252 [aaaa..aavv]
AnsiString 302 cp1252 [vvww..wwwy]
AnsiString 302 cp1252 [wwww..wyvv]
AnsiString 257 cp1252 [aaaa..aavv]
AnsiString 557 cp1252 [vvaa..aaaz]
AnsiString 557 cp1252 [vvaa..aaaz]
AnsiString 257 cp1252 [vvaa..aaaa]
AnsiString 257 cp1252 [aaaa..aavv]
FALSE TRUE FALSE
AnsiString 257 cp1252 [vvaa..aaaa]
AnsiString 257 cp1252 [aaaa..aavv]
TRUE TRUE FALSE FALSE
AnsiString 510 cp1252 [aaaa..aaaa]
AnsiString 510 cp1252 [aaaa..aaaa]
TRUE FALSE FALSE
AnsiString 510 cp1252 [aaaa..aaaa]
AnsiString 510 cp1252 [aaaa..aaaa]
AnsiString 256 cp1252 [4aaa..aaaa]
AnsiString 5 cp1252 [abpqx]
AnsiString 6 cp1252 [abpqpq]
AnsiString 6 cp1252 [pqabpq]
string 6
string 304
AnsiString 257 cp1252 [abvv..vvvv]
AnsiString 5 cp1252 [olepq]
AnsiString 5 cp1252 [pqole]
AnsiString 5 cp1252 [olers]
FALSE TRUE FALSE
EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
EVariantTypeCastError: Could not convert variant of type (Null) into type (String)
AnsiString 2 cp1252 [pq]
AnsiString 2 cp1252 [rs]
FALSE TRUE
tagxy|zwtag
tagtag|tagtag=
0 -1 1
*)
