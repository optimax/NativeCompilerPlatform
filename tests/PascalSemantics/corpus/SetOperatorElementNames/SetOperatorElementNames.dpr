program SetOperatorElementNames;

{$APPTYPE CONSOLE}

{ Two sets of other elements beside an operator are E2010 naming their elements, as dcc64 37.0 names them (TO-DO-PAS
  "Native Pascal: E2010 Naming the Elements of Sets Beside an Operator", its probes), each on dcc64's line: a set of Byte
  beside a typed constant, a bracketed list, a variable or a true constant of a set of AnsiChar ('Byte' and 'AnsiChar'),
  in each order, of enumerations, of a subrange and of Char ('Char' and 'Byte'), beside each operator; a bracketed list of
  integers 'Integer'; in's operand and its set. An assignment names the two set types ('TByteSet' and 'TCharSet', 'Set'). }

type
  TByteSet = set of Byte;
  TCharSet = set of AnsiChar;
  TEnum = (eA, eB);
  TEnumSet = set of TEnum;
  TEnum2 = (fA, fB);
  TEnum2Set = set of TEnum2;
  TSmall = set of 0..10;
  TWideSet = set of Char;

const
  CS: TCharSet = ['a'];
  CB: TByteSet = [1];
  KCS = ['a', 'b'];
  KBS = [1, 2];
  KES = [eA];

var
  S: TByteSet; C: TCharSet; E: TEnumSet; F: TEnum2Set; Sm: TSmall; AnonB: set of Byte; AnonC: set of AnsiChar;
  B: Boolean; W: TWideSet;
begin
  B := S = CS;
  B := S = ['a'];
  S := S + ['a'];
  S := S + CS;
  S := S - C;
  S := S * C;
  B := S <> C;
  B := S <= C;
  B := S >= C;
  B := C = S;
  B := C = [1];
  C := C + [1];
  B := E = F;
  E := E + F;
  E := E + [fA];
  B := E = [fA];
  B := S = E;
  B := C = E;
  B := AnonB = AnonC;
  AnonB := AnonB + AnonC;
  B := S = KCS;
  B := C = KBS;
  B := S = KES;
  B := E = KBS;
  B := Sm = C;
  B := Sm = E;
  B := S = [eA];
  B := E = [1];
  B := E = ['a'];
  B := 1 in C;
  B := 'a' in S;
  B := eA in S;
  B := fA in E;
  B := W = C;
  B := W = S;
  S := C;
  E := F;
  S := ['a'];
end.
