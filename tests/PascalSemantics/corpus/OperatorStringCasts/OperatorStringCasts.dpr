program OperatorStringCasts;

// A record's class operator that gives a string, an AnsiString, a WideString or a UTF8String, cast to another string type
// and given to one, warned of as that string given to the type, as dcc64 37.0 warns of it (TO-DO-PAS "Native Pascal: A
// Record's Implicit String Result Given to a Byte String or a Short String Lowered", its probes): AnsiString(R) W1058
// 'string' to 'AnsiString', UTF8String(RA) W1057 twice through 'string', ShortString(RA) nothing; TS5(R) a ShortString,
// W1057 'ShortString' to 'string' given to a string.

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
  TR = record
    class operator Implicit(const R: TR): string;
  end;
  TRA = record
    class operator Implicit(const R: TRA): AnsiString;
  end;
  TRW = record
    class operator Implicit(const R: TRW): WideString;
  end;
  TRE = record
    class operator Explicit(const R: TRE): string;
  end;
  TRU = record
    class operator Implicit(const R: TRU): UTF8String;
  end;

class operator TR.Implicit(const R: TR): string; begin Result := 'r'; end;
class operator TRA.Implicit(const R: TRA): AnsiString; begin Result := 'a'; end;
class operator TRW.Implicit(const R: TRW): WideString; begin Result := 'w'; end;
class operator TRE.Explicit(const R: TRE): string; begin Result := 'e'; end;
class operator TRU.Implicit(const R: TRU): UTF8String; begin Result := 'u'; end;

procedure P(const S: string); begin Write(S, ' '); end;

var
  R: TR; RA: TRA; RW: TRW; RE: TRE; RU: TRU;
  A: AnsiString; S: string; S5: TS5; SS: ShortString;
begin
  P(string(AnsiString(R)));
  P(string(UTF8String(R)));
  P(string(RawByteString(R)));
  P(string(TA1251(R)));
  P(string(ShortString(R)));
  P(string(TS5(R)));
  P(string(WideString(R)));
  P(string(RA));
  P(string(WideString(RA)));
  P(string(UTF8String(RA)));
  P(string(TA1251(RA)));
  P(string(ShortString(RA)));
  P(string(AnsiString(RW)));
  P(string(ShortString(RW)));
  P(string(AnsiString(RE)));
  P(string(ShortString(RE)));
  P(string(AnsiString(RU)));
  P(string(RU));
  P(string(ShortString(RU)));
  P(RA);
  P(RU);
  A := AnsiString(R);
  A := UTF8String(R);
  S := AnsiString(R);
  A := RU;
  S := TS5(R);
  S5 := TS5(R);
  SS := TS5(R);
  WriteLn(Length(TS5(R)), S5, SS);
end.
