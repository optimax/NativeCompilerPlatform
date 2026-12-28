program DeclarationFloodControl;
{ dcc64 37.0's flood control among declarations (TO-DO-PAS "Native Pascal: Diagnostics After an Error Among Declarations
  Left Out as dcc64's"): as in statements, an error at most 10 columns after the last one reported on its line is left
  out, measured where dcc64's reading has got to: a name no scope declares (E2003) and a name declared again (E2004) at
  the name; a typed constant's, an initialized variable's, a true constant's, a default parameter's value and a
  subrange's bounds at the token after the value. E1012 is left out too (L := 'a';Ch := 'z' is E2010 alone); a warning
  passes and starts the count anew (Three('a', 300, 'b') is E2010, W1012 and E2010). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TE = (eX, eX, eX);
  TE2 = (eY, eW, eR,   eY);
  TR = record A: TM5;  B: TM6; end;
  TR2 = record A: TM7;   B: TM8; end;
  TS = set of TM11; TS2 = set of TM12;
  TA2 = array['a'..1] of Integer;
  TCh = 'a'..'f';
  TSub = 'a'..5    ; TSub2 = TMf;

var
  V1, V2: TM1;  V3: TM2;
  V4, V5: TM3;   V6: TM4;
  V7, V8: TM13; V9: TM14;

const
  K1 = 'a' + 1; K2 = 'b' + 1;
  K3 = M9 + M10;
  C1: Integer = 'a'; C2: Integer = 'b';
  C3: Byte = 300; C4: Byte = 'x';
  C5: Byte = 'x'    ; C6: TMa = 1;
  K4 = 'a' + 1    ; K5: TMb = 1;
  C7: Integer = 'ab';
  C8: string = 5;

var
  V10: Integer = 'a'    ; V11: TMd;

procedure P1(A: TM15; B: TM16); begin end;
procedure P2(A: TM17;      B: TM18); begin end;
procedure P3(A: Integer = 'a'; B: Integer = 'b'); begin end;
procedure P4(A: Integer = 'a'    ; B: TMc); begin end;
procedure P5(A: Integer = 'ab'); begin end;

procedure Three(A: Integer; B: Byte; Z: Integer); begin end;

procedure Statements;
var
  L: Integer;
  Ch: TCh;
begin
  L := 'a';Ch := 'z';
  L := 'a';Ch := 'z'  ;
  Three('a',300,'b');
  Three('a',      'b');
end;

begin
end.
