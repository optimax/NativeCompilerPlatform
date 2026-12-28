program ForInStringLengthStatements;

{$APPTYPE CONSOLE}

{ A for-in loop's inline variable of string[N] (for var M: string[3] in A do) whose statement starts with a word that
  starts a statement but no expression (TO-DO-PAS "Native Pascal: A Property's Index Parameter of string[N] Read On as
  dcc64", its probes), each on dcc64 37.0's line: E2032, then that statement read in the last bound's place of the for
  loop dcc64 reads, a while, a case, a for, a repeat, a try, a raise and a with
  statement, "'DO' expected" at the token after it, and the statements after it skipped up to the block's end (X := 'a'
  no error); an error in that statement reported alone; on one line. }

uses
  System.SysUtils;

var
  A: array of string;
  X, I: Integer;

procedure WithWhile;
begin
  for var M: string[3] in A do
    while X < 3 do
      X := X + 1;
  X := 3;
end;

procedure WithCase;
begin
  for var M: string[3] in A do
    case X of
      1: X := 4;
    end;
  X := 'a';
end;

procedure WithFor;
var
  J: Integer;
begin
  for var M: string[3] in A do
    for J := 1 to 3 do
      X := J;
  X := 6;
end;

procedure WithRepeat;
begin
  for var M: string[3] in A do
    repeat
      X := X + 1;
    until X > 3;
  X := 7;
end;

procedure WithTry;
begin
  for var M: string[3] in A do
    try
      X := 1;
    finally
      X := 2;
    end;
  X := 8;
end;

procedure WithRaise;
begin
  for var M: string[3] in A do
    raise Exception.Create('x');
  X := 9;
end;

procedure WithWith;
var
  E: Exception;
begin
  E := nil;
  for var M: string[3] in A do
    with E do
      X := 1;
  X := 10;
end;

procedure WithErrorInside;
begin
  for var M: string[3] in A do
    while X < 3 do
      X := 'b';
  X := 'c';
end;

procedure OneLine;
begin
  for var M: string[3] in A do while X < 3 do X := X + 1;
  X := 11;
end;

begin
end.
