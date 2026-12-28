program StringCodePageOfString;
{ StringCodePage of a string (TO-DO-PAS "Native Pascal: StringCodePage of a string"), as dcc64 37.0's program runs it:
  1200, UTF-16's, of a string, '' too, a constant, a literal, a character, a join and a WideString; a byte string's
  own code page, the system's for an AnsiString, a RawByteString, a ShortString and an empty UTF8String. }

{$APPTYPE CONSOLE}

type
  Cyrillic = type AnsiString(1251);

const
  K = 'abc';
  KE = '';

var
  S, SE: string;
  A, AE: AnsiString;
  R, RE: RawByteString;
  U, UE: UTF8String;
  C: Cyrillic;
  W: WideString;
  SS: ShortString;

procedure Show(const What: string; CodePage: Word);
begin
  if CodePage = DefaultSystemCodePage then
    WriteLn(What, ' the system''s')
  else
    WriteLn(What, ' ', CodePage);
end;

begin
  S := 'x';
  SE := '';
  A := 'x';
  AE := '';
  R := 'x';
  RE := '';
  U := 'x';
  UE := '';
  C := 'x';
  W := 'x';
  SS := 'x';
  Show('string', StringCodePage(S));
  Show('string empty', StringCodePage(SE));
  Show('literal', StringCodePage('abc'));
  Show('empty literal', StringCodePage(''));
  Show('constant', StringCodePage(K));
  Show('empty constant', StringCodePage(KE));
  Show('AnsiString', StringCodePage(A));
  Show('AnsiString empty', StringCodePage(AE));
  Show('RawByteString', StringCodePage(R));
  Show('RawByteString empty', StringCodePage(RE));
  Show('UTF8String', StringCodePage(U));
  Show('UTF8String empty', StringCodePage(UE));
  Show('AnsiString(1251)', StringCodePage(C));
  Show('join', StringCodePage(S + 'y'));
  Show('byte strings'' join', StringCodePage(A + U));
  Show('char', StringCodePage('a'));
  Show('AnsiString cast', StringCodePage(AnsiString('q')));
  Show('WideString', StringCodePage(W));
  Show('ShortString', StringCodePage(SS));
  SetCodePage(R, 437, False);
  Show('set', StringCodePage(R));
end.

(* Output:
string 1200
string empty 1200
literal 1200
empty literal 1200
constant 1200
empty constant 1200
AnsiString the system's
AnsiString empty the system's
RawByteString the system's
RawByteString empty the system's
UTF8String 65001
UTF8String empty the system's
AnsiString(1251) 1251
join 1200
byte strings' join 1200
char 1200
AnsiString cast the system's
WideString 1200
ShortString the system's
set 437
*)
