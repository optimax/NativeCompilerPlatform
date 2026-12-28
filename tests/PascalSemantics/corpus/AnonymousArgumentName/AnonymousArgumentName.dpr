program AnonymousArgumentName;

{$APPTYPE CONSOLE}

{ An anonymous method given to a parameter that does not take it, the first error of its unit, is E2010 naming the
  parameter's type and 'Procedure', an anonymous function's too, as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: No E2010
  for an Anonymous Method After an Error", its probes), on dcc64's line; the later ones, after it, nothing. }

uses System.SysUtils;

type
  TIntFunc = reference to function(X: Integer): Integer;
  TPlain = procedure;

procedure Take(F: TIntFunc); begin end;
procedure TakeQ(Q: TPlain); begin end;
procedure TakeI(I: Integer); begin end;

begin
  Take(function(X: string): Integer begin Result := 0; end);
  TakeQ(procedure begin end);
  TakeI(procedure begin end);
end.
