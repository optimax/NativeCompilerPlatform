program ShortStringOverloads;
{ A short string among overloads of string types, as dcc64 37.0 chooses (TO-DO-PAS "Native Pascal: A Short String Among
  Overloads of ShortString and string, and Nine String Overloads", its probes): a string[10], a ShortString, Copy of one
  and a join that dcc64 types a ShortString (two short strings, a short string and a constant, an AnsiChar or an array
  of AnsiChar, two AnsiChars, within 254 characters) take the ShortString overload before the string one, and before
  the others of nine string overloads; a join beyond 254 characters is an AnsiString; each string type its own of the
  nine. Written for these checks. }
{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TS10 = string[10];
  TS127 = string[127];
  TS128 = string[128];
  TA3 = array[0..2] of AnsiChar;

procedure Two(const S: ShortString); overload; begin Writeln('Two ShortString ', S); end;
procedure Two(const S: string); overload; begin Writeln('Two string ', S); end;

procedure Nine(const S: ShortString); overload; begin Writeln('Nine ShortString ', S); end;
procedure Nine(const S: AnsiString); overload; begin Writeln('Nine AnsiString ', S); end;
procedure Nine(const S: string); overload; begin Writeln('Nine string ', S); end;
procedure Nine(const S: WideString); overload; begin Writeln('Nine WideString ', S); end;
procedure Nine(const S: UTF8String); overload; begin Writeln('Nine UTF8String ', string(S)); end;
procedure Nine(const S: RawByteString); overload; begin Writeln('Nine RawByteString ', string(S)); end;
procedure Nine(P: PAnsiChar); overload; begin Writeln('Nine PAnsiChar ', string(P)); end;
procedure Nine(P: PWideChar); overload; begin Writeln('Nine PWideChar ', string(P)); end;
procedure Nine(const V: Variant); overload; begin Writeln('Nine Variant ', VarToStr(V)); end;

var
  S10: TS10;
  S127: TS127;
  S128: TS128;
  SS: ShortString;
  A: AnsiString;
  S: string;
  W: WideString;
  U8: UTF8String;
  R: RawByteString;
  AC, AC2: AnsiChar;
  A3: TA3;
  PA: PAnsiChar;
  PW: PWideChar;
  V: Variant;

begin
  S10 := 'ten'; S127 := 'a'; S128 := 'b'; SS := 'short'; A := 'ansi'; S := 'str'; W := 'wide'; U8 := 'utf8';
  R := 'raw'; AC := 'k'; AC2 := 'z'; A3 := 'mno'; PA := 'pa'; PW := 'pw'; V := 'var';
  Two(S10);
  Two(SS);
  Two(Copy(S10, 1, 2));
  Two(S10 + S10);
  Two(S10 + 'x');
  Two('x' + S10);
  Two(S10 + 'abc');
  Two(S10 + AC);
  Two(AC + AC2);
  Two(A3 + AC);
  Two(S10 + A3);
  Two(S127 + S127);
  Two(S127 + S128);
  Two(SS + 'x');
  Two(S);
  Nine(S10);
  Nine(SS);
  Nine(Copy(S10, 2, 2));
  Nine(S10 + S10);
  Nine(S10 + 'x');
  Nine(AC + AC2);
  Nine(A3 + AC);
  Nine(S127 + S128);
  Nine(SS + AC);
  Nine(A);
  Nine(S);
  Nine(W);
  Nine(U8);
  Nine(R);
  Nine(PA);
  Nine(PW);
  Nine(V);
end.

(* Output:
Two ShortString ten
Two ShortString short
Two ShortString te
Two ShortString tenten
Two ShortString tenx
Two ShortString xten
Two ShortString tenabc
Two ShortString tenk
Two ShortString kz
Two ShortString mnok
Two ShortString tenmno
Two ShortString aa
Two string ab
Two string shortx
Two string str
Nine ShortString ten
Nine ShortString short
Nine ShortString en
Nine ShortString tenten
Nine ShortString tenx
Nine ShortString kz
Nine ShortString mnok
Nine AnsiString ab
Nine AnsiString shortk
Nine AnsiString ansi
Nine string str
Nine WideString wide
Nine UTF8String utf8
Nine RawByteString raw
Nine PAnsiChar pa
Nine PWideChar pw
Nine Variant var
*)
