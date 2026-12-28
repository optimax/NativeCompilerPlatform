program WideCaseSelectorErrors;

{ A case statement's selector of 8 bytes compared as an Integer, as dcc64 37.0 compares it (TO-DO-PAS "Native Pascal:
  NativeInt and NativeUInt Typed as dcc64 Types Them"): an Int64's, a UInt64's, a NativeInt's, a NativeUInt's and an
  8-byte subrange's named 'Integer' in E2010, a label beyond an Integer W1012 and cut to its 32 bits, each bound of a
  range, so that labels of one Integer are E2030 and a range cut below its low bound E2011; a Cardinal's and a 4-byte
  subrange's named by their types, an operation's of a Cardinal 'Integer', Ord's 'Integer'; a real label E2010 of any
  integer selector. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBigC = 0..4000000000;
  TNeg = -5000000000..5;
  TPos = 0..5000000000;

const
  BIG = 5000000000;

var
  N: NativeInt;
  NU: NativeUInt;
  I64: Int64;
  U64: UInt64;
  I: Integer;
  C: Cardinal;
  IP: IntPtr;
  UP: UIntPtr;
  B: Byte;
  W: Word;
  SC: TBigC;
  SN: TNeg;
  SP: TPos;
  Ch: Char;

begin
  case N of 'a': ; end;
  case NU of 'a': ; end;
  case I64 of 'a': ; end;
  case U64 of 'a': ; end;
  case I of 'a': ; end;
  case C of 'a': ; end;
  case IP of 'a': ; end;
  case UP of 'a': ; end;
  case SN of 'a': ; end;
  case SC of 'a': ; end;
  case B of 'a': ; end;
  case N of 'abc': ; end;
  case NU of 'abc': ; end;
  case N + 1 of 'a': ; end;
  case NU div 2 of 'a': ; end;
  case C + 0 of 'a': ; end;
  case C div 2 of 'a': ; end;
  case Ord(Ch) of 'a': ; end;
  case I of 1.5: ; end;
  case I64 of 1.5: ; end;
  case NU of 1.5: ; end;
  case SN of 100: ; end;
  case SP of -1: ; end;
  case NU of -1: ; end;
  case U64 of -2147483648: ; end;
  case I64 of 0..5000000000: ; end;
  case I64 of 4294967296..4294967300: ; end;
  case I64 of 2147483647..2147483648: ; end;
  case I64 of -2147483649: ; end;
  case I64 of 1: ; 4294967297: ; end;
  case I64 of 1, 2, 3: ; 4294967298: ; end;
  case NU of 0..9: ; High(UInt64): ; end;
  case I64 of 'a'..'b': ; end;
  case I64 of -4294967296..5: ; end;
  case U64 of 9223372036854775808: ; end;
  case I64 of 1.5..2.5: ; end;
  case I of 5000000000..5000000001: ; end;
  case C of 5000000000..5000000001: ; end;
end.
