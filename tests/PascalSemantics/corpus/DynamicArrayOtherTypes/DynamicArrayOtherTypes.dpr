program DynamicArrayOtherTypes;

{ Dynamic arrays compared with another dynamic array type and a typed pointer (TO-DO-PAS "Native Pascal: Dynamic Arrays
  Compared With Another Dynamic Array Type and a Typed Pointer"), as dcc64 37.0 reports them: = and <> of two dynamic
  arrays of other types, and + of them, E2010 naming the left operand's type and the right's, whatever their element
  types (two declared types, a distinct copy, a declared type and an anonymous or a generic one), E2008 for two
  anonymous ones declared apart, their names the same; one type, an alias's, two declared together, and a generic
  type's beside an anonymous one or another of the same element type compare and join. = and <> of a dynamic array and
  a typed pointer E2010 (PChar named PWideChar), of an untyped pointer or nil legal; the order of two dynamic arrays
  E2015, of one and a pointer E2008. Each error on dcc64's line. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.Generics.Collections;

type
  TArr = array of Integer;
  TArr2 = array of Integer;
  TArrT = type TArr;
  TArrS = array of string;
  TSame = TArr;
  PInt = ^Integer;
  PArr = ^TArr;

var
  DA, DB: TArr;
  DA2: TArr2;
  DT: TArrT;
  DS: TArrS;
  DM: TSame;
  AN: array of Integer;
  AN2: array of Integer;
  AT, AT2: array of Integer;
  G, H: TArray<Integer>;
  PI: PInt;
  PA: PArr;
  P: Pointer;
  PC: PChar;
  PAC: PAnsiChar;
  PB: PByte;
  I: Integer;
  B: Boolean;

begin
  B := DA = DA2;
  B := DA <> DA2;
  B := DA2 = DA;
  B := DA = DT;
  B := DA = DS;
  B := DA = AN;
  B := AN = DA;
  B := AN = AN2;
  B := G = DA;
  B := DA = PI;
  B := DA <> PI;
  B := PI = DA;
  B := DA = PA;
  B := DA = PC;
  B := PAC = DA;
  B := DA = PB;
  B := DA < DA2;
  B := DA < DB;
  B := DA < PI;
  DA := DA + DA2;
  DA := DA + DS;
  DA := DA + AN;
  DA := AN + DA;
  DA := DA + G;
  DA := AN + AN2;
  DA := DA + DA2 + DA;
  I := Length(DA + DA2);
  DA := DA - DA2;
  B := DA = DM;
  B := DA = DB;
  B := AT = AT2;
  B := G = H;
  B := G = AN;
  B := AN = G;
  B := DA = P;
  B := P = DA;
  B := DA = @I;
  B := DA = nil;
  DA := DA + DB;
  DA := DA + DM;
  G := G + AN;
  AT := AT + AT2;
end.
