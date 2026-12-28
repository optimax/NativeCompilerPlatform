program StringVariantLists;
{ Bracketed lists of strings that mix '' with character constants, and AnsiString('x') and WideString('x') in lists of
  variants, as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: Constant Lists That npas Refuses"): assigned to a
  TArray<string>, an array of string, an array of WideString and of AnsiString, a typed constant and an initialized
  variable of them, given to an open array and to a TArray<string> parameter, a dynamic array type's Create; each variant's
  kind (varString for an AnsiString, varOleStr for a WideString, varUString for a string, varByte for 1, varCurrency for
  2.5) and value. In the main block and in a routine. The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TStrs = TArray<string>;

const
  KC = 'k';
  KE = '';
  CA: TArray<string> = ['', 'a', 'bc'];
  CB: array of string = ['p', ''];

var
  GA: TArray<string> = ['', 'g'];
  GW: TArray<WideString> = ['', 'w'];
  GN: TArray<AnsiString> = ['', 'n'];

procedure ShowA(const A: array of string);
var
  S: string;
begin
  for S in A do
    Write('[', S, ']');
  WriteLn(Length(A));
end;

procedure ShowT(const A: TArray<string>);
begin
  ShowA(A);
end;

procedure ShowV(const V: array of Variant);
var
  I: Integer;
begin
  for I := 0 to High(V) do
    Write(VarType(V[I]), ' ', V[I], ';');
  WriteLn;
end;

procedure ShowVT(const V: TArray<Variant>);
begin
  ShowV(V);
end;

procedure Local;
var
  A: TStrs;
  V: TArray<Variant>;
  N: TArray<AnsiString>;
  S: AnsiString;
begin
  A := ['a', '', 'b'];
  ShowA(A);
  A := TStrs.Create('', 'q');
  ShowA(A);
  V := [AnsiString('lx'), WideString('ly')];
  ShowV(V);
  N := ['', 'an'];
  for S in N do
    Write('[', S, ']');
  WriteLn(Length(N));
end;

var
  A: TArray<string>;
  B: array of string;
  V: array of Variant;
  W: WideString;
  N: AnsiString;

begin
  A := ['', 'a', 'bc'];
  ShowA(A);
  A := ['a', ''];
  ShowA(A);
  A := [KC, KE, 'x'];
  ShowA(A);
  A := [#65, '', 'c'];
  ShowA(A);
  B := ['', 'z'];
  ShowA(B);
  V := [AnsiString('x'), 1];
  ShowV(V);
  V := [WideString('y'), 'z', 2.5];
  ShowV(V);
  V := [AnsiString('x'), WideString('w')];
  ShowV(V);
  ShowA(CA);
  ShowA(CB);
  ShowA(GA);
  for W in GW do
    Write('[', W, ']');
  WriteLn(Length(GW));
  for N in GN do
    Write('[', N, ']');
  WriteLn(Length(GN));
  ShowA(['', 'x']);
  ShowT(['', 'y']);
  ShowV([AnsiString('a'), WideString('b'), 'c', 1]);
  ShowVT([AnsiString('t'), WideString('u')]);
  Local;
end.

(* Output:
[][a][bc]3
[a][]2
[k][][x]3
[A][][c]3
[][z]2
256 x;17 1;
8 y;258 z;6 2.5;
256 x;8 w;
[][a][bc]3
[p][]2
[][g]2
[][w]2
[][n]2
[][x]2
[][y]2
256 a;8 b;258 c;17 1;
256 t;8 u;
[a][][b]3
[][q]2
256 lx;8 ly;
[][an]2
*)
