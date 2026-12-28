program NarrowingWarningFlood;

{ W1062 through dcc64 37.0's flood control (TO-DO-PAS "Native Pascal: W1062 Flood Control After an Error"): before any
  error a UTF-16 constant given to a short string, or joined to an array of AnsiChar, is W1062 twice; once an error has
  been reported, a W1062 at most 10 columns after another warning on its line is left out, so that each such statement
  is one W1062, as for W1012; W1058 then W1062 for a byte string is W1058 alone. Statements and declarations further
  apart on a line each give theirs. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TR = record S: ShortString; end;

const
  KW = #300;
  C0: ShortString = #300;
  E1: Integer = 'a'; C1: ShortString = #300;
  C2: ShortString = #300;
  E2: Integer = 'a'; C3: ShortString = 'a' + KW;

var
  I: Integer;
  SS: ShortString;
  A: AnsiString;
  R: TR;
  Arr: array[1..2] of ShortString;
  A1: array[1..4] of AnsiChar;
  A254: array[1..254] of AnsiChar;

procedure TakeA(X: AnsiString); begin end;
procedure TakeSS(X: ShortString); begin end;
procedure P(X: ShortString = #300); begin end;

function F: ShortString;
begin
  I := 'a'; Result := #300;
end;

function G: ShortString;
begin
  I := 'a'; Exit(#300);
end;

begin
  I := 'a'; SS := #300;
  I := 'a'; A := #300;
  I := 'a'; A := 'x'#300;
  I := 'a'; TakeA(#300);
  I := 'a'; TakeSS(#300);
  I := 'a'; if A = #300 then ;
  I := 'a'; if SS = #300 then ;
  I := 'a'; A := A + #300;
  I := 'a'; SS := SS + #300;
  SS := #300; I := 'a';
  SS := #300;
  A := #300; A := #301;
  I := 'a'; A := #300; A := #301;
  SS := A1 + #300;
  SS := #$0410 + A1;
  SS := A1 + KW;
  SS := (A1 + 'x') + #301;
  A := A254 + #300;
  I := 'a'; SS := A1 + #300;
  I := 'a';     SS := A1 + #300;
  SS := A1 + #300; SS := A1 + #301;
  I := 'a'; R.S := #300;
  I := 'a'; Arr[1] := #300;
  I := 'a'; with R do S := #300;
  I := 'a'; SS := KW;
  I := 'a'; SS := 'ab' + KW + 'c';
  I := 'a'; A := A1 + KW;
  I := 'a'; if KW = SS then ;
  I := 'a'; case I of 1: SS := #300; end;
  I := 'a'; Writeln(SS = #300, SS = #301);
  I := 'a'; SS := #300 + #301;
end.
