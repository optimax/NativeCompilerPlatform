program LowHighArguments;

{ Low and High named and checked as dcc64 37.0 names and checks them (TO-DO-PAS "Native Pascal: Low and High Typed and
  Checked as dcc64's"): of an open array and an array of const 'Int64', Low of a dynamic array 'Integer' and High of one
  'Int64', of a dynamic array type 'Integer', of a static array, a string, a short string and an integer type or value
  of 4 bytes or fewer 'Integer', of an Int64 'Int64', of an enumeration or a character type by their types; High of a
  long string's type E2198; of a Variant, a pointer, an object, a set, a real, a record, a real type, a class and nil
  E2008. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record X: Integer; end;
  TA = array of Integer;
  TS = array[3..7] of Byte;
  TSmall = 1..10;
  TColor = (Red, Green, Blue);
  TSet = set of Byte;
  TObj = class end;

var
  R: TRec;
  DA: TA;
  SA: TS;
  S: string;
  SS: string[20];
  AS1: AnsiString;
  WS: WideString;
  V: Variant;
  P: Pointer;
  O: TObj;
  St: TSet;
  D: Double;
  B: Byte;
  I64: Int64;
  E: TColor;
  Ch: Char;

procedure Opens(const OA: array of Integer; const AC: array of const);
var
  Q: TRec;
begin
  Q := Low(OA);
  Q := High(OA);
  Q := Low(AC);
  Q := High(AC);
end;

begin
  R := Low(DA);
  R := High(DA);
  R := Low(TA);
  R := High(TA);
  R := Low(SA);
  R := High(SA);
  R := Low(TS);
  R := High(TS);
  R := Low(S);
  R := High(S);
  R := Low(SS);
  R := High(SS);
  R := Low(AS1);
  R := High(AS1);
  R := Low(WS);
  R := High(WS);
  R := Low(string);
  R := High(string);
  R := Low(ShortString);
  R := High(ShortString);
  R := Low(B);
  R := High(B);
  R := Low(I64);
  R := High(I64);
  R := Low(E);
  R := High(E);
  R := Low(Ch);
  R := High(Ch);
  R := Low(TSmall);
  R := High(TSmall);
  R := High(V);
  R := Low(V);
  R := High(P);
  R := High(O);
  R := High(St);
  R := High(D);
  R := High(R);
  R := High(Double);
  R := High(TObj);
  R := High(nil);
end.
