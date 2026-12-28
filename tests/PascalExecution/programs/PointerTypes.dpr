program PointerTypes;
{ System's pointer types (TO-DO-PAS "Native Pascal: System's Remaining Pointer Types"), as Delphi's System declares
  them: a value written through each and read back, from the variable and through the pointer. PInt8, PUInt8, PInt16,
  PUInt16, PInt32, PByteBool, PExtended80, PClass and PText, which dcc64 37.0's System does not declare (TO-DO-PAS "Native
  Pascal: Pointer Arithmetic as dcc64 Allows It"), are the program's own. Its expected output is dcc64's. }
uses
  System.SysUtils;

type
  TShape = class
  end;
  PInt8 = ^Int8;
  PUInt8 = ^UInt8;
  PInt16 = ^Int16;
  PUInt16 = ^UInt16;
  PInt32 = ^Int32;
  PByteBool = ^ByteBool;
  PExtended80 = ^TExtended80Rec;
  PClass = ^TClass;
  PText = ^Text;

var
  L: Longint; PL: PLongint;
  LW: LongWord; PLW: PLongWord;
  I8: Int8; PI8: PInt8;
  U8: UInt8; PU8: PUInt8;
  I16: Int16; PI16: PInt16;
  U16: UInt16; PU16: PUInt16;
  I32: Int32; PI32: PInt32;
  U32: UInt32; PU32: PUInt32;
  FI: FixedInt; PFI: PFixedInt;
  FU: FixedUInt; PFU: PFixedUInt;
  BB: ByteBool; PBB: PByteBool;
  WB: WordBool; PWB: PWordBool;
  LB: LongBool; PLB: PLongBool;
  U2: UCS2Char; PU2: PUCS2Char;
  A: AnsiString; PA: PAnsiString;
  R: RawByteString; PR: PRawByteString;
  U: UTF8String; PU: PUTF8String;
  W: WideString; PW: PWideString;
  D: TDateTime; PD: PDateTime;
  C: Comp; PC: PComp;
  E: TExtended80Rec; PE: PExtended80;
  Intf: IInterface; PIntf: PInterface;
  Cls: TClass; PCls: PClass;
  M: TMethod; PM: PMethod;
  T: Text; PT: PText;
  Buf: TTextBuf; PB: PTextBuf;
  Name, Line: string;

begin
  PL := @L;
  PL^ := -5;
  PLW := @LW;
  PLW^ := 4000000000;
  WriteLn('Longint, LongWord: ', L, ' ', PL^, ' ', LW, ' ', PLW^);
  PI8 := @I8;
  PI8^ := -128;
  PU8 := @U8;
  PU8^ := 255;
  PI16 := @I16;
  PI16^ := -32768;
  PU16 := @U16;
  PU16^ := 65535;
  PI32 := @I32;
  PI32^ := -2147483648;
  PU32 := @U32;
  PU32^ := 4294967295;
  WriteLn('sized: ', I8, ' ', PU8^, ' ', I16, ' ', PU16^, ' ', I32, ' ', PU32^);
  PFI := @FI;
  PFI^ := -7;
  PFU := @FU;
  PFU^ := 7;
  WriteLn('fixed: ', FI, ' ', PFU^, ' ', SizeOf(PFI^), ' ', SizeOf(PFU^));
  PBB := @BB;
  PBB^ := True;
  PWB := @WB;
  PWB^ := True;
  PLB := @LB;
  PLB^ := False;
  WriteLn('Booleans: ', BB, ' ', PWB^, ' ', LB, ' ', SizeOf(PBB^), ' ', SizeOf(PWB^), ' ', SizeOf(PLB^));
  PU2 := @U2;
  PU2^ := 'Z';
  WriteLn('UCS2Char: ', U2, ' ', Ord(PU2^));
  PA := @A;
  PA^ := 'ansi';
  PR := @R;
  PR^ := 'raw';
  PU := @U;
  PU^ := 'utf-8 ' + UTF8String('caf' + #$E9);
  PW := @W;
  PW^ := 'wide';
  WriteLn('strings: ', A, ' ', Length(PA^), ' ', R, ' ', Length(PR^), ' ', Length(U), ' ', string(PU^) = 'utf-8 caf' + #$E9, ' ', W, ' ', Length(PW^));
  PD := @D;
  PD^ := 45000.5;
  PC := @C;
  PC^ := 123456789012;
  WriteLn('TDateTime, Comp: ', D:0:1, ' ', PD^ = D, ' ', C = 123456789012, ' ', PC^ = C);
  PE := @E;
  PE^.Frac := UInt64($8000000000000000);
  PE^.Exp := $3FFF;
  WriteLn('Extended80: ', E.Words[4], ' ', E.Bytes[7], ' ', SizeOf(Extended80));
  PIntf := @Intf;
  PIntf^ := TInterfacedObject.Create;
  Write('IInterface: ', Intf <> nil, ' ');
  PIntf^ := nil;
  WriteLn(Intf = nil);
  PCls := @Cls;
  PCls^ := TShape;
  WriteLn('TClass: ', Cls.ClassName, ' ', PCls^.ClassName);
  PM := @M;
  PM^.Code := nil;
  PM^.Data := PM;
  WriteLn('TMethod: ', M.Data = Pointer(PM), ' ', M.Code = nil, ' ', SizeOf(TMethod));
  PB := @Buf;
  PB^[0] := 'x';
  Buf[1] := 'y';
  WriteLn('TTextBuf: ', Buf[0], PB^[1], ' ', SizeOf(TTextBuf));
  Name := ParamStr(0) + '.text';
  PT := @T;
  AssignFile(PT^, Name);
  Rewrite(PT^);
  WriteLn(PT^, 'written through a PText');
  CloseFile(PT^);
  Reset(T);
  ReadLn(T, Line);
  CloseFile(T);
  DeleteFile(Name);
  WriteLn('Text: ', Line);
end.
(* Output:
Longint, LongWord: -5 -5 4000000000 4000000000
sized: -128 255 -32768 65535 -2147483648 4294967295
fixed: -7 7 4 4
Booleans: TRUE TRUE FALSE 1 2 4
UCS2Char: Z 90
strings: ansi 4 raw 3 11 TRUE wide 4
TDateTime, Comp: 45000.5 TRUE TRUE TRUE
Extended80: 16383 128 10
IInterface: TRUE TRUE
TClass: TShape TShape
TMethod: TRUE TRUE 16
TTextBuf: xy 128
Text: written through a PText
*)
