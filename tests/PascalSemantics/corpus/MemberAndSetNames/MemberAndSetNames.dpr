program MemberAndSetNames;

{ in's left operand and two sets named in E2010 as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: Operator Operands
  Named in E2010 as Values"): in's operand, beside a set or a bracketed list, constant or not, an integer of 8 bytes
  'Integer' (a variable, a typecast, a constant, an operation), another as a value (an operation of a Cardinal, an
  integer constant, Ord and Length of a short string 'Integer'; a variable and a typecast by their types); two sets of
  incompatible elements, beside +, -, * and the comparisons, by their element types (a set of characters' 'AnsiChar', a
  set constructor's of integers 'Integer', of a subrange of no name its host's). A long string beside a set names the
  set's type. Written for these checks. }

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
  if C + 0 in CS then;
  if NU div 2 in CS then;
  if 1.5 in CS then;
  if I64 in CS then;
  if U64 in CS then;
  if NU in CS then;
  if KU in CS then;
  if 5000000000 in CS then;
  if I64 + 1 in CS then;
  if C in CS then;
  if B in CS then;
  if W in CS then;
  if SI in CS then;
  if NI in CS then;
  if High(Int64) in CS then;
  if Int64(5) in CS then;
  if UInt64(5) in CS then;
  if Cardinal(5) in CS then;
  if 4294967295 in CS then;
  if KB in CS then;
  if 5 in CS then;
  if Length(SS) in CS then;
  if Ord(Ch) in CS then;
  if Ord(Ch) + 0 in CS then;
  if Red in CS then;
  if True in CS then;
  if 5 in ES then;
  if NI in ES then;
  if Red in BS then;
  if Ch in ES then;
  if I64 in [Ch, 'a'] then;
  if NU div 2 in [Ch] then;
  if C + 0 in [Ch] then;
  if KU in ['a'] then;
  if 5000000000 in ['a'] then;
  if C + 0 in ['a'] then;
  if CS + BS = CS then;
  if ES + BS = ES then;
  if ES = CS then;
  if SubS + CS = CS then;
  if CS + [1, 2] = CS then;
  if CS * BS = CS then;
  if CS - BS = CS then;
  if CS <= BS then;
  if [Red] + CS = CS then;
  if BoS + BS = BS then;
  if SubS + ES = ES then;
  if LS + ES = ES then;
  if AnS + ES = ES then;
  if AnS + CS = CS then;
  if CS = [Red] then;
  if BS >= [Red] then;
  if [Red] + ['a'] = [] then;
  if S in CS then;
  if CS + S = CS then;
end.
