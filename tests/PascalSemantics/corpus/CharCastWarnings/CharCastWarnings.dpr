program CharCastWarnings;

{ A character as the left operand of + or a comparison beside a value of another kind (TO-DO-PAS "Native Pascal: W1058
  Before E2008 of a Char Compared With a Number"), as dcc64 37.0 reports it: a Char, a WideChar or a subrange of one
  that is no constant (a typed constant, a call, a typecast are none) beside a value that is no string, character,
  PChar, variant, object or record is W1058 ('string' to 'ShortString') before the operator's E2008 (beside an integer,
  a real, a Boolean, an enumeration, a set, a pointer, an interface, a class reference, a dynamic array, an array of
  Char, nil, a procedure or a procedural value, their constants and a function's call too), or alone beside a PAnsiChar
  or an array of AnsiChar, which it compares; beside an operand in error after that one's errors, as a long string is
  (S = I + Ch). Not beside an object or a record (E2015), for - and *, for an AnsiChar, a constant, a character on the
  right, a short string, a PChar or a variant. Each on dcc64's line. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSet = set of Byte;
  TArr = array of Integer;
  TLow = 'a'..'z';
  TRec = record X: Integer; end;
  IFoo = interface end;
  TCls = class end;
  TClsRef = class of TCls;
  TProc = procedure;
  TFunc = function: Integer;
  PInt = ^Integer;

const
  KC = 'k';
  TC: Char = 't';

var
  Ch: Char;
  AC: AnsiChar;
  WC: WideChar;
  LC: TLow;
  C, I: Integer;
  R: Double;
  BO: Boolean;
  E: TColor;
  ST: TSet;
  P: Pointer;
  PI: PInt;
  N: IFoo;
  DA: TArr;
  CR: TClsRef;
  O: TCls;
  RC: TRec;
  PR: TProc;
  FU: TFunc;
  CA: array[0..2] of Char;
  AA: array[0..2] of AnsiChar;
  AA1: array[1..3] of AnsiChar;
  PA: PAnsiChar;
  PC: PChar;
  V: Variant;
  B: Boolean;
  S, S2: string;

function GetCh: Char;
begin
  Result := 'g';
end;

function GetP: TProc;
begin
  Result := nil;
end;

procedure Q;
begin
end;

begin
  B := Ch = C + 0;
  B := Ch = 1.5;
  B := Ch = I;
  B := Ch = 1;
  B := Ch = R;
  B := Ch = BO;
  B := Ch = E;
  B := Ch = ST;
  B := Ch = P;
  B := Ch = PI;
  B := Ch = N;
  B := Ch = DA;
  B := Ch = CR;
  B := Ch <> I;
  B := Ch < I;
  B := Ch >= 1.5;
  S := Ch + I;
  S := Ch + 1;
  S := Ch + 1.5;
  S := Ch + E;
  S := Ch + DA;
  B := Ch = nil;
  B := Ch < nil;
  B := Ch = PR;
  S := Ch + PR;
  B := Ch = Q;
  B := Ch = FU;
  B := Ch = GetP;
  B := Ch = CA;
  S := Ch + CA;
  B := Ch = True;
  B := Ch = Red;
  B := WC = I;
  B := LC = I;
  B := TC = I;
  B := GetCh = I;
  B := Char(I) = I;
  B := (Ch) = I;
  B := Ch = PA;
  B := Ch = AA;
  B := Ch < AA1;
  B := Ch = Missing;
  S := Ch + Gone;
  B := Ch = (I + Ch);
  S := Ch + (I + Ch);
  B := Ch < (I + Ch);
  B := Ch = Ch + I;
  B := S = I + Ch;
  S2 := S + (I + Ch);
  B := Ch = O;
  B := Ch = RC;
  S := Ch - I;
  S := Ch * 2;
  S := Ch - (I + Ch);
  B := Ch in ST;
  B := AC = I;
  B := AC = 1.5;
  S := AC + I;
  B := KC = I;
  B := 'a' = I;
  B := Char(65) = I;
  B := I = Ch;
  B := 1.5 = Ch;
  S := I + Ch;
  B := Lost = Ch;
  B := Ch + Ch = I;
  B := Ch = PC;
  B := Ch = 'ab';
  B := Ch = V;
end.
