program NewBareParenthesisGoto;

{ New named without its parentheses, then a statement that starts with a parenthesis or goto, as dcc64 37.0 reads them
  (TO-DO-PAS "Native Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as
  dcc64", its probes): "'(' expected" at the semicolon, then "Identifier expected" at the statement's first token, the
  statement then read as one, its errors after it reported by the rule for errors close together. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; P: PInteger;

procedure Assigned1; begin New;
  (I) := 1;I:='a'; end;
procedure AssignedFar; begin New;
  (I)          := 1; end;
procedure PointerFar; begin New;
  (P)          := nil; end;
procedure Value; begin New;
  (I);I:='a'; end;
procedure ValueFar; begin New;
  (I)          ; end;
procedure Sum; begin New;
  (I + 1)          ; end;
procedure Later; begin New;
  (I) := 1;          I := 'a'; end;
procedure OfGoto;
label L;
begin New;
  goto L;I:='a';
  L: end;
procedure GotoApart;
label L;
begin New;
  goto
  L; end;

begin
  Assigned1; AssignedFar; PointerFar; Value; ValueFar; Sum; Later; OfGoto; GotoApart;
end.
