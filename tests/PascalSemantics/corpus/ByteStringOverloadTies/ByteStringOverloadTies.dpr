program ByteStringOverloadTies;

{ Bytes that are no long string given to overloads of a UTF8String and a RawByteString (TO-DO-PAS "Native Pascal: A
  Byte String Given to UTF8String and RawByteString Overloads"), as dcc64 37.0 ranks them: a short string, a string[N],
  an AnsiChar and a PAnsiChar take neither before the other, E2251; of overloads of an AnsiString and a RawByteString
  neither too, while of an AnsiString and a UTF8String they take the UTF8String. A UTF8String and a RawByteString take
  their own, a string constant neither. }

{$APPTYPE CONSOLE}

type
  TS10 = string[10];

procedure UR(const S: UTF8String); overload; begin WriteLn('UR UTF8String') end;
procedure UR(const S: RawByteString); overload; begin WriteLn('UR RawByteString') end;
procedure AU(const S: AnsiString); overload; begin WriteLn('AU AnsiString') end;
procedure AU(const S: UTF8String); overload; begin WriteLn('AU UTF8String') end;
procedure AR(const S: AnsiString); overload; begin WriteLn('AR AnsiString') end;
procedure AR(const S: RawByteString); overload; begin WriteLn('AR RawByteString') end;

var
  SS: ShortString;
  S10: TS10;
  AC: AnsiChar;
  PA: PAnsiChar;
  U8: UTF8String;
  RB: RawByteString;
begin
  SS := 'a';
  S10 := 'b';
  AC := 'c';
  PA := 'd';
  UR(SS);
  UR(S10);
  UR(AC);
  UR(PA);
  UR(U8);
  UR(RB);
  UR('abc');
  AU(SS);
  AU(S10);
  AU(AC);
  AU(PA);
  AR(SS);
  AR(S10);
  AR(AC);
  AR(PA);
end.
