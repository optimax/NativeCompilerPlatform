program NewBareErrorCount;

{ New named without its parentheses before statements, as dcc64 37.0 counts its errors toward its limit (TO-DO-PAS
  "Native Pascal: A Bare New Before a Statement Starting With a Parenthesis, inherited, try or goto, as dcc64", its
  probes): five at the "'(' expected" at the semicolon, three at the E2467 or the "Identifier expected" at the statement
  after it, two at the "Identifier expected" at an end after it, E2226 at the 101st, here after the "'(' expected" of
  Many's fifth New, 66 counted before Many. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; P: PInteger;

procedure Fifty;
begin
  I := 'a'; I := 'a'; I := 'a'; I := 'a'; I := 'a'; I := 'a'; I := 'a'; I := 'a'; I := 'a'; I := 'a';
end;
procedure Forty;
begin
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
  I := 'a';
end;
procedure Ended;
begin
  New;
end;
procedure Many;
label L;
begin
  New;
  I := 1;
  New;
  if I = 1 then ;
  New;
  goto L;
  New;
  WriteLn(1);
  New;
  I := 2;
  New;
  I := 3;
  L:
end;

begin
  Fifty; Forty; Ended; Many;
end.
