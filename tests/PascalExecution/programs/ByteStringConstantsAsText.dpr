program ByteStringConstantsAsText;

{ A byte string constant given where UTF-16 text is wanted, as dcc64 37.0 converts it (TO-DO-PAS "Native Pascal: An
  AnsiString Constant Given to a Variant Parameter"): AnsiString('a'), UTF8String('a'), RawByteString('a') and an
  AnsiString(1252)'s, to a Variant a varString (256), to an OleVariant a varOleStr (8), to a string and a WideString
  their characters, through their bytes in their code page. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

uses
  Variants;

type
  TA1252 = type AnsiString(1252);

const
  KA = AnsiString('abc');
  KU = UTF8String('xy');

procedure TV(const V: Variant); begin WriteLn('Variant ', VarType(V), ' ', string(V)) end;
procedure TOle(const V: OleVariant); begin WriteLn('OleVariant ', VarType(V), ' ', string(V)) end;
procedure TS(const S: string); begin WriteLn('string ', S, ' ', Length(S)) end;
procedure TW(const S: WideString); begin WriteLn('WideString ', S, ' ', Length(S)) end;
procedure TCode(const S: string); begin WriteLn('code ', Ord(S[1]), ' ', Length(S)) end;

var
  V: Variant;
  S: string;
begin
  TV(AnsiString('a'));
  TV(UTF8String('b'));
  TV(RawByteString('c'));
  TV(TA1252('d'));
  TV(KA);
  TV(KU);
  TV(AnsiString(''));
  TOle(AnsiString('e'));
  TOle(UTF8String('f'));
  TOle(KA);
  TS(AnsiString('gh'));
  TS(UTF8String('ij'));
  TS(KA);
  TW(AnsiString('kl'));
  TW(KU);
  V := AnsiString('mn');
  WriteLn(VarType(V), ' ', string(V));
  S := KA;
  WriteLn(S);
  TCode(AnsiString(#233));
  TCode(AnsiString(#$20AC));
  TCode(TA1252(#$20AC));
end.

(* Output:
Variant 256 a
Variant 256 b
Variant 256 c
Variant 256 d
Variant 256 abc
Variant 256 xy
Variant 256 
OleVariant 8 e
OleVariant 8 f
OleVariant 8 abc
string gh 2
string ij 2
string abc 3
WideString kl 2
WideString xy 2
256 mn
abc
code 233 1
code 8364 1
code 8364 1
*)
