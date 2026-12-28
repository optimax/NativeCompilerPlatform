program SetListOperations;
{ + - * and comparisons of a set and a bracketed list whose elements are not all constants, and of two such lists (TO-DO-PAS
  "Native Pascal: A Set Beside a Bracketed List of Incompatible Elements"): of compatible elements, an operation is of
  the set's type, which an overload is chosen by (Show(ES + [E]) the set of TColor's, where npas found two equally
  good), and the elements are joined, taken out and compared as dcc64 37.0 does, a Char's narrowed to an AnsiChar. }
{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSub = Red..Green;
  TES = set of TColor;
  TCS = set of AnsiChar;
  TBS = set of Byte;

var
  ES: TES;
  CS: TCS;
  BS: TBS;
  E: TColor;
  SE: TSub;
  C: Char;
  AC: AnsiChar;
  I: Integer;

procedure ShowE(const S: TES);
var
  X: TColor;
begin
  for X in S do Write(Ord(X), ' ');
  WriteLn;
end;

procedure ShowB(const S: TBS);
var
  X: Byte;
begin
  for X in S do Write(X, ' ');
  WriteLn;
end;

procedure Show(const S: TES); overload;
begin
  WriteLn('TES');
end;

procedure Show(const S: TBS); overload;
begin
  WriteLn('TBS');
end;

begin
  E := Blue;
  SE := Green;
  ES := [Red] + [E];
  ShowE(ES);
  ES := ES - [SE] + [E];
  ShowE(ES);
  ShowE(ES + [SE]);
  ShowE([SE] + ES);
  I := 7;
  BS := [1] + [I];
  ShowB(BS);
  ShowB(BS + [I + 1]);
  ShowB(BS * [I]);
  WriteLn(BS = BS + [I], ' ', BS <= [I, 1], ' ', [I] <= BS, ' ', ES >= [E]);
  Show(ES + [E]);
  Show(BS + [I]);
  C := 'x';
  AC := 'y';
  CS := ['a'] + [C] + [AC];
  WriteLn('x' in CS, ' ', 'y' in CS, ' ', 'z' in CS);
  CS := CS - [C];
  WriteLn('x' in CS, ' ', 'y' in CS);
end.

(* Output:
0 2 
0 2 
0 1 2 
0 1 2 
1 7 
1 7 8 
7 
TRUE TRUE TRUE TRUE
TES
TBS
TRUE TRUE FALSE
FALSE TRUE
*)
