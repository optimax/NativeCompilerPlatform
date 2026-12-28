program InlineAbsoluteNested;
{ absolute after an inline variable's type, in a compound statement nested in another statement, as dcc64 37.0 reports
  it (TO-DO-PAS "Native Pascal: The Parser's Recovery as dcc64's"): E2066, a statement (absolute I) after another, the
  inline variable, without a semicolon, as after any statement. }
{$APPTYPE CONSOLE}

var
  I: Integer;

procedure Q;
begin
  if True then
  begin
    var X: Integer absolute I;
    WriteLn(X);
  end;
end;

begin
  while False do
  begin
    var Y: Integer absolute I;
  end;
  Q;
end.
