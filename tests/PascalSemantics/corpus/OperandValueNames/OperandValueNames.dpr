program OperandValueNames;

{ A binary operator's operands named in E2010 as values, as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: Operator
  Operands Named in E2010 as Values"): beside a long string, of variables and of constants alike, an operation of a
  Cardinal or a UInt64 by the signed type of its size ('Integer', 'Int64'), a real literal and an operation of reals
  'Double', an integer constant by its size, Ord and Length of a short string 'Integer', Low and High as their values; a
  variable and a typecast by their types. in's operands and sets are MemberAndSetNames'. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green);
  TSub = 0..9;
  TLetter = 'a'..'z';
  TCSet = set of AnsiChar;
  TBSet = set of Byte;
  TESet = set of TColor;
  TSubSet = set of TSub;
  TBoolSet = set of Boolean;
  TLSet = set of TLetter;
  TAnonSet = set of 0..9;
  TCls = class end;

const
  KB = High(Byte);
  KU = High(UInt64);
  KCT = Cardinal(9);
  KS = 'abc';

var
  S: string;
  AS1: AnsiString;
  C: Cardinal;
  NU: NativeUInt;
  NI: NativeInt;
  I: Integer;
  I64: Int64;
  U64: UInt64;
  B: Byte;
  W: Word;
  SI: SmallInt;
  D: Double;
  E: Extended;
  SG: Single;
  Cu: Currency;
  Ch: Char;
  SS: ShortString;
  CS: TCSet;
  BS: TBSet;
  ES: TESet;
  SubS: TSubSet;
  BoS: TBoolSet;
  LS: TLSet;
  AnS: TAnonSet;
  Intf: IInterface;
begin
  if C + 0 = S then;
  if S = C + 0 then;
  if NU div 2 = S then;
  if 1.5 = S then;
  if S = 1.5 then;
  if S + 1.5 = S then;
  if KB = S then;
  if 4294967295 = S then;
  if 5000000000 = S then;
  if KU = S then;
  if KCT = S then;
  if Byte(5) = S then;
  if Ord(Ch) = S then;
  if Length(SS) = S then;
  if High(I64) = S then;
  if I64 = S then;
  if NI = S then;
  if NU = S then;
  if D + D = S then;
  if D = S then;
  if E = S then;
  if SG = S then;
  if SG + SG = S then;
  if Cu = S then;
  if I / 2 = S then;
  if Sqrt(D) = S then;
  if I + I = S then;
  if B + B = S then;
  if U64 + 1 = S then;
  if -C = S then;
  if not C = S then;
  if C = AS1 then;
  if C + 0 = AS1 then;
  if C + 0 < S then;
  if S < C + 0 then;
  if S + (C + 0) = S then;
  if (C + 0) + S = S then;
  if S - (C + 0) = S then;
  if (C + 0) * S = S then;
  if S = TCls then;
  if C + 0 = TCls then;
  if S = Intf then;
  if AS1 + 1.5 = AS1 then;
  if 'abc' = KU then;
  if 'abc' = 1.5 then;
  if 'abc' + 1.5 = 'abc' then;
  if KU = 'abc' then;
  if 4294967295 = 'abc' then;
  if 5000000000 - 'abc' = 0 then;
  if High(Int64) = 'abc' then;
  if KB + KB = 'abc' then;
  if Byte(5) = 'abc' then;
  if KS = KU then;
  if KS + 1.5 = KS then;
end.
