program CutInArguments;

{ A name no scope declares and a dot after it in a call's argument, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal:
  E2029 and the Statements dcc64 Skips After a Name Reported Undeclared"): the call ends there and is checked with the
  arguments up to there, E2029 at the name after the dot where nothing is wrong with them, then the statements after it
  skipped as dcc64 skips them. Written for these checks. }

var
  I: Integer;
  B: Boolean;
  O: TObject;
  Pr: procedure(A, Z: Integer);

procedure Pair(A, Z: Integer); begin end;
procedure One(A: Integer); begin end;
procedure D(A: Integer; Z: Integer = 0); begin end;
procedure Ov(A, Z: Integer); overload; begin end;
procedure Ov(A, Z, W: Integer); overload; begin end;
function Two(A, Z: Integer): Integer; begin Result := 0; end;

{ In a statement: skipped up to end, which ends the routine. }
procedure TooFew;
begin
  Lost := 0;
  Pair(Lost.Y, 2);
  I := 'a';
end;

procedure Enough;
begin
  Lost := 0;
  One(Lost.Y);
  I := 'a';
end;

procedure Written;
begin
  Lost := 0;
  WriteLn(1, Lost.Y);
  I := 'a';
end;

procedure Defaulted;
begin
  Lost := 0;
  D(Lost.Y);
  I := 'a';
end;

procedure Overloaded;
begin
  Lost := 0;
  Ov(Lost.Y);
  I := 'a';
end;

procedure Parameterless;
begin
  Lost := 0;
  O.Free(Lost.Y);
  I := 'a';
end;

procedure Procedural;
begin
  Lost := 0;
  Pr(Lost.Y);
  I := 'a';
end;

procedure FunctionValue;
begin
  Lost := 0;
  I := (Two(Lost.Y, 1));
  I := 'a';
end;

procedure Parenthesized;
begin
  Lost := 0;
  I := (Lost.Y);
  I := 'a';
end;

procedure FirstUse;
begin
  Pair('a', Gone.Y);
  I := 'a';
end;

{ In a statement's header: the header's statement reads on after it as after a cut in the header itself. }
procedure InIf;
begin
  Lost := 0;
  if (Two(Lost.Y, 1) = 0) then
    I := 'a';
  I := 'b';
  if B then
    I := 'c';
end;

procedure InWhile;
begin
  Lost := 0;
  while Abs(Lost.Y) = 0 do
    I := 'a';
  I := 'b';
end;

procedure InCase;
begin
  Lost := 0;
  case Two(Lost.Y, 1) of
    1: I := 'a';
  end;
  I := 'b';
end;

{ A word that stops the skip: the routine's end missing there, the word's statement read as the program's block. }
procedure AtWord;
begin
  Lost := 0;
  One(Lost.Y);
  I := 'a';
  begin
    I := 'b';
  end;
  I := 'c';
end;

begin
  I := 'm';
end.
