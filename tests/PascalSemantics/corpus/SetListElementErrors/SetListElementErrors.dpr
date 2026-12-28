program SetListElementErrors;

{ A set beside a bracketed list whose elements are not all constants, and two such lists (TO-DO-PAS "Native Pascal: A
  Set Beside a Bracketed List of Incompatible Elements"), as dcc64 37.0 reports them: + - * and the comparisons of
  incompatible element types E2010, naming the left operand's and the right's, a set's by its element type (a
  character type's AnsiChar), a list's of an integer type Integer (CS + [I], CS + [W] and [SR] = CS of a subrange
  'Integer'), on either side, after a join too (ES - [SE] + [I]); a list of elements incompatible with each other is
  the list's E2010 alone. Compatible elements are legal. Each error on dcc64's line. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSub = Red..Green;
  TCS = set of AnsiChar;
  TWS = set of Char;
  TES = set of TColor;
  TBS = set of Byte;
  TSubS = set of TSub;
  TSmall = 1..10;
  TSS = set of TSmall;
  TLow = 'a'..'z';
  TLS = set of TLow;

var
  CS: TCS;
  WS: TWS;
  ES: TES;
  BS: TBS;
  SUS: TSubS;
  SS: TSS;
  LS: TLS;
  I, J: Integer;
  C: Char;
  AC: AnsiChar;
  WC: WideChar;
  LC: TLow;
  E: TColor;
  SE: TSub;
  BO: Boolean;
  B: Boolean;
  W: Word;
  B8: Byte;
  SI: ShortInt;
  CA: Cardinal;
  SR: TSmall;

begin
  CS := CS + [I];
  ES := ES + [I];
  ES := [Red] + [I];
  CS := CS - [I];
  CS := CS * [I];
  CS := [I] + CS;
  BS := BS + [C];
  BS := BS + [AC];
  BS := BS + [E];
  ES := ES + [C];
  CS := CS + [E];
  CS := CS + [BO];
  CS := CS + [I..J];
  CS := CS + [I, J];
  B := CS = [I];
  B := CS <= [I];
  B := [I] = CS;
  B := ES <> [I];
  B := ES >= [I];
  CS := [C] + [I];
  ES := [E] + [I];
  CS := CS + [W];
  CS := CS + [B8];
  CS := CS + [SI];
  CS := CS + [CA];
  CS := CS + [SR];
  CS := CS + [I + 1];
  CS := CS + [Ord(C)];
  CS := CS + [SE];
  ES := ES + [WC];
  ES := ES + [LC];
  SS := SS + [C];
  SS := SS + [SE];
  SUS := SUS + [I];
  LS := LS + [I];
  LS := LS + [Red, SE];
  B := [SR] = CS;
  CS := CS + [B8..I];
  CS := [B8] + [C];
  ES := [SE] + [C];
  CS := [C, LC] + [I];
  ES := ES - [SE] + [I];
  ES := ES + [I] + [C];
  CS := CS + ['a', I];
  ES := ES + [E, I];
  BS := BS + [I];
  CS := CS + [C];
  CS := CS + [AC];
  WS := WS + [C];
  ES := ES + [E];
  SS := SS + [I];
  SS := SS + [W];
  BS := BS + [W];
  SUS := SUS + [E];
  B := ES = [E, SE];
  B := BS <= [I, J];
  ES := [E] + [SE];
end.
