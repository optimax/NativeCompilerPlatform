program PCharShortStringOverloads;

{ A PChar given to overloads of a ShortString parameter (TO-DO-PAS "Native Pascal: A PChar Given to a ShortString
  Parameter"), as dcc64 37.0 chooses: no overload of a ShortString or a string[N] takes it, E2250 beside a Char's, an
  Integer's or a Variant's, of one declared overload alone too, while a routine that is not overloaded takes it, as an
  assignment does; beside a string's or a WideString's it takes that one. A PAnsiChar is taken. }

{$APPTYPE CONSOLE}

type
  TS10 = string[10];

procedure SC(const S: ShortString); overload; begin end;
procedure SC(C: Char); overload; begin end;
procedure SI(const S: ShortString); overload; begin end;
procedure SI(I: Integer); overload; begin end;
procedure S10(const S: TS10); overload; begin end;
procedure S10(I: Integer); overload; begin end;
procedure SV(S: ShortString); overload; begin end;
procedure SV(const V: Variant); overload; begin end;
procedure S2(const S: ShortString); overload; begin end;
procedure S1(const S: ShortString); begin end;
procedure SU(const S: ShortString); overload; begin end;
procedure SU(const S: string); overload; begin end;
procedure SW(const S: ShortString); overload; begin end;
procedure SW(const S: WideString); overload; begin end;

var
  PC: PChar;
  PA: PAnsiChar;
  SS: ShortString;
begin
  PC := nil;
  PA := nil;
  SC(PC);
  SI(PC);
  S10(PC);
  SV(PC);
  S2(PC);
  S1(PC);
  SU(PC);
  SW(PC);
  SS := PC;
  SC(PA);
  SI(PA);
  S2(PA);
  WriteLn(SS);
end.
