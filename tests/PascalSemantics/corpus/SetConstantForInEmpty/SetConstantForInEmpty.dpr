program SetConstantForInEmpty;

{ A for-in loop over a set constant that no declaration gives its type and that holds no element, as dcc64 37.0 takes
  it (TO-DO-PAS "Native Pascal: A Set Constant Without a Declared Type, as dcc64", its probes): H2135 at the loop, which
  is deleted, its variable's H2164 where nothing else uses it, a global's too; the constant named, qualified, in
  parentheses, joined with a list, an empty difference or intersection, of an enumeration, of characters, a string
  variable, nested loops and a while loop inside, which is hinted no more. Nothing for a bracketed list itself ([] and
  [] + [], a dynamic array's elements to dcc64) nor for a typed constant; under HINTS OFF the loop is deleted all the
  same. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TBytes = set of Byte;

const
  SE = [];
  SD = [1, 2] - [1, 2];
  SC = ['a'] * ['b'];
  SN = [Red] - [Red];
  ST: TBytes = [];

var
  G: Integer;

procedure Named;
var
  I: Integer;
begin
  for I in SE do
    WriteLn(I);
end;

procedure Qualified;
var
  I, J, K: Integer;
begin
  for I in SetConstantForInEmpty.SE do
    WriteLn(I);
  for J in (SE) do
    WriteLn(J);
  for K in SE + [] do
    WriteLn(K);
end;

procedure Operations;
var
  I: Integer;
  C: AnsiChar;
  E: TColor;
begin
  for I in SD do
    WriteLn(I);
  for C in SC do
    WriteLn(C);
  for E in SN do
    WriteLn(Ord(E));
end;

procedure Others;
var
  W: Char;
  S: string;
begin
  for W in SE do
    WriteLn(W);
  for S in SE do
    WriteLn(S);
end;

procedure Nested;
var
  I, J: Integer;
begin
  for I in SE do
    for J in SE do
      while False do
        WriteLn(I, J);
end;

procedure UsedAfter;
var
  I: Integer;
begin
  I := 0;
  for I in SE do
    WriteLn(I);
  WriteLn(I);
end;

procedure Lists;
var
  I, J, K: Integer;
begin
  for I in [] do
    WriteLn(I);
  for J in [] + [] do
    WriteLn(J);
  for K in ST do
    WriteLn(K);
end;

procedure HintsOff;
var
  I: Integer;
begin
  {$HINTS OFF}
  for I in SE do
    WriteLn(I);
  {$HINTS ON}
end;

begin
  Named;
  Qualified;
  Operations;
  Others;
  Nested;
  UsedAfter;
  Lists;
  HintsOff;
  for G in SE do
    WriteLn(G);
end.
