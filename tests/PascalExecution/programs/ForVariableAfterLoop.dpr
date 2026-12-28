program ForVariableAfterLoop;
{ A for loop's variable after the loop holds the last value the loop ran with, its final bound, once the loop has run to
  its end: Native Pascal's rule, a deliberate difference from Delphi, which leaves the variable undefined there, and from
  dcc64 37.0, which leaves it one past the last value (the Language Reference's section 15, item 9; the user's answer (b)
  to TO-DO-PAS "Native Pascal: A for Loop's Variable Read After the Loop, as dcc64?"). Of to and downto, of an Integer,
  a Byte to 255, a Word down from 65535, a Char, an enumeration and a Boolean, a range of one value, the Integer's
  ends; a local, a global, a variable an anonymous method captures and reads after the loop, an inline loop variable so
  captured; a loop left by Break at the value it had there, as in Delphi. A loop that never runs leaves its variable as
  it was, of constant bounds and of variable ones, to and downto, a local and a global: the rule too, by the user's
  answer (b) to TO-DO-PAS "Native Pascal: W1037 Under the for Loop's Rule, and a Loop That Never Runs", where Delphi
  leaves it undefined. The output is npas's, by the rule. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TColor = (Red, Green, Blue);

var
  G: Integer;

procedure Ranges(A, B: Integer);
var
  I: Integer;
begin
  for I := A to B do ;
  Write('to ', I);
  for I := B downto A do ;
  WriteLn(', downto ', I);
end;

procedure Locals;
var
  I: Integer;
  B: Byte;
  W: Word;
  C: Char;
  E: TColor;
  F: Boolean;
begin
  for I := 1 to 3 do ;
  WriteLn('to ', I);
  for I := 3 downto 1 do ;
  WriteLn('downto ', I);
  for B := 0 to 255 do ;
  WriteLn('Byte ', B);
  for W := 65535 downto 65530 do ;
  WriteLn('Word ', W);
  for C := 'a' to 'c' do ;
  WriteLn('Char ', C);
  for E := Red to Blue do ;
  WriteLn('enumeration ', Ord(E));
  for F := False to True do ;
  WriteLn('Boolean ', F);
  for I := 1 to 10 do
    if I = 4 then
      Break;
  WriteLn('Break ', I);
  I := 7;
  for I := 3 to 2 do ;
  WriteLn('never to ', I);
  I := 8;
  for I := 2 downto 3 do ;
  WriteLn('never downto ', I);
  C := 'x';
  for C := 'c' to 'a' do ;
  WriteLn('never Char ', C);
end;

procedure Never(A, B: Integer);
var
  I: Integer;
begin
  I := 9;
  for I := B to A do ;
  Write('never to ', I);
  for I := A downto B do ;
  WriteLn(', downto ', I);
end;

procedure Captured;
var
  I: Integer;
  P: TProc;
begin
  P := procedure begin WriteLn('captured ', I); end;
  for I := 1 to 2 do ;
  P;
end;

procedure InlineCaptured;
var
  P: TProc;
begin
  for var J := 2 downto 1 do
    P := procedure begin WriteLn('inline captured ', J); end;
  P;
end;

begin
  Locals;
  Ranges(5, 5);
  Ranges(1, 4);
  Ranges(-2147483648, -2147483647);
  Ranges(2147483646, 2147483647);
  for G := 2 to 5 do ;
  WriteLn('global ', G);
  Never(1, 2);
  G := 6;
  for G := 1 to 0 do ;
  WriteLn('global never ', G);
  Captured;
  InlineCaptured;
end.

(* Output:
to 3
downto 1
Byte 255
Word 65530
Char c
enumeration 2
Boolean TRUE
Break 4
never to 7
never downto 8
never Char x
to 5, downto 5
to 4, downto 1
to -2147483647, downto -2147483648
to 2147483647, downto 2147483646
global 5
never to 9, downto 9
global never 6
captured 2
inline captured 1
*)
