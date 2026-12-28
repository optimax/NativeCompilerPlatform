program OpenCharsGivenToStringsErrors;
{ An open array of characters given to a string, as dcc64 37.0 warns of it and refuses it (TO-DO-PAS "Native Pascal: An
  Open Array of Characters Given to a String, as dcc64", its probes): an array of AnsiChar given to a UnicodeString or a
  WideString W1057 'AnsiChar' to its type, an array of Char given to an AnsiString or an AnsiString(N) W1058 'Char' to its
  type, to a UTF8String W1057; an array of Char given to a short string E2008, a parameter's too, to an untyped pointer
  E2010; cast to a pointer E2089, an array of AnsiChar too, where a pointer to its characters takes it; given to
  overloads of two byte strings, one a RawByteString, or of a UTF8String and an AnsiString, E2251 where neither is its
  own (an array of Char's to UTF8String and AnsiString), as dcc64 ranks them. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);

procedure TakeSS(const S: ShortString); begin WriteLn(S); end;
procedure UR(const S: UTF8String); overload; begin WriteLn(S); end;
procedure UR(const S: RawByteString); overload; begin WriteLn(S); end;
procedure AR(const S: AnsiString); overload; begin WriteLn(S); end;
procedure AR(const S: RawByteString); overload; begin WriteLn(S); end;
procedure UA(const S: UTF8String); overload; begin WriteLn(S); end;
procedure UA(const S: AnsiString); overload; begin WriteLn(S); end;

procedure Given(const A: array of Char; const AA: array of AnsiChar);
var
  S: string;
  AnS: AnsiString;
  WS: WideString;
  U8: UTF8String;
  T: TA1251;
  SS: ShortString;
  S5: string[5];
  PC: PChar;
  PA: PAnsiChar;
  P: Pointer;
begin
  S := AA;
  WS := AA;
  AnS := A;
  T := A;
  U8 := A;
  SS := A;
  S5 := A;
  TakeSS(A);
  PC := PChar(A);
  PA := PAnsiChar(AA);
  PC := PWideChar(A);
  P := Pointer(AA);
  P := A;
  UR(AA);
  UR(A);
  AR(AA);
  AR(A);
  UA(AA);
  UA(A);
  S := string(AA) + AnsiString(A) + ShortString(A) + ShortString(AA) + UTF8String(A);
  WriteLn(S, AnS, WS, U8, T, SS, S5, PC, PA, P <> nil);
end;

begin
  Given(['a'], ['b']);
end.
