program StaticArraysCompared;

{ A static array an operand of an operator, as dcc64 37.0 refuses it: beside another static array, an open array or an
  array of const, compared E2015 and joined with + E2008, of one type or not; beside an object, and with another
  operator, E2015; beside any other value, + and the comparisons E2008, a Variant on the left after W1058; a long string
  beside it E2010, the string named first. An array of characters from 0 compared with an integer E2015, as a character
  pointer; one from 1 E2008; one beside an open array as any static array. (TO-DO-PAS "Native Pascal: Two Static Arrays
  Compared and Added, E2015 and E2008 as dcc64", its probes.) }

{$APPTYPE CONSOLE}

type
  TA = array[0..1] of Integer;
  TB = array[0..1] of Integer;
  TE = (Red, Green);
  IFoo = interface end;
  TFoo = class
    L: array[0..1] of Integer;
    function M(const OA: array of Integer; const AC: array of const): Boolean;
  end;
  TFooClass = class of TFoo;

const
  CA: array[0..1] of Integer = (1, 2);

var
  A, B: array[0..1] of Integer; C: array[0..1] of Integer; NA, NA2: TA; NB: TB; A2: array[0..2] of Integer;
  AB: array[0..1] of Byte; D: array of Integer; I: Integer; Bo: Boolean; E: TE; Intf: IFoo; O: TFoo; CR: TFooClass;
  SS: ShortString; S: string; PC: PChar; P: Pointer; St: set of Byte; V: Variant; OV: OleVariant; X: Double; F: file;
  Ch: array[0..1] of Char; C1: array[1..2] of Char; AA: array[0..1] of AnsiChar;

function TFoo.M(const OA: array of Integer; const AC: array of const): Boolean;
begin
  Result := L = OA;
  Result := L + OA = L;
  Result := L = AC;
  Result := L + AC = L;
  Result := L - OA = L;
end;

procedure Arrays;
begin
  Bo := A = B;
  Bo := A <> C;
  Bo := A < C;
  Bo := NA = NB;
  Bo := NA >= A;
  Bo := A = A2;
  Bo := A = AB;
  A := A + B;
  A := A + C;
  NA := NA + NA2;
  A := A + A2;
  A := A - C;
  A := A * C;
  I := A div C;
end;

procedure Values;
var L: array[0..1] of Integer;
begin
  Bo := L = I;
  Bo := 1 = L;
  I := L + 1;
  I := 1 + L;
  I := L - 1;
  I := L shl 1;
  Bo := L = nil;
  Bo := L = P;
  Bo := L = PC;
  Bo := L = X;
  Bo := L = Bo;
  Bo := L = E;
  Bo := L = St;
  Bo := L = Intf;
  Bo := L = CR;
  Bo := L = SS;
  Bo := L = F;
  Bo := L = D;
  Bo := L = O;
  Bo := L = V;
  Bo := L - V = L;
  Bo := V = L;
  Bo := OV + L = L;
  Bo := L = S;
  Bo := S + L = L;
  Bo := CA = 1;
end;

procedure Characters(const OC: array of Char);
begin
  Bo := Ch = I;
  Bo := 1 < AA;
  Bo := C1 = I;
  Bo := C1 + I = C1;
  Bo := Ch = X;
  Bo := Ch = V;
  Bo := V = Ch;
  Bo := Ch = O;
  Bo := Ch = OC;
  Bo := Ch + OC = Ch;
  Bo := AA = OC;
end;

begin
  Arrays;
  Values;
  Characters([]);
  Bo := A = B;
  A := A + 1;
end.
