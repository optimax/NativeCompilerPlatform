program AnonymousAfterError;

{$APPTYPE CONSOLE}

{ An anonymous method given where its type does not fit is E2010 naming the type and 'Procedure', an anonymous function's
  too, only where no error came before it in its unit, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: No E2010 for an
  Anonymous Method After an Error", its probes), on dcc64's line: the first, a function given to a reference to type of
  another signature, is reported; after it none, neither in the same routine (a procedure given to a plain procedural type,
  an argument) nor in later ones, nor after another routine's E2010, nor where its own body has an error (E2003 alone). }

uses System.SysUtils;

type
  TIntFunc = reference to function(X: Integer): Integer;
  TPlain = procedure;

procedure Take(F: TIntFunc); begin end;
procedure TakeQ(Q: TPlain); begin end;

procedure First;
var
  F: TIntFunc;
  Q: TPlain;
begin
  F := function(X: string): Integer begin Result := 0; end;
  Q := procedure begin end;
  Take(function(X: string): Integer begin Result := 0; end);
end;

procedure Then2;
var
  I: Integer;
begin
  I := 'a';
end;

procedure After;
var
  F: TIntFunc;
begin
  F := function(X: string): Integer begin Result := 0; end;
  TakeQ(procedure begin end); Take(function(X: string): Integer begin Result := 0; end);
  Take(function(X: string): Integer begin Result := Gone; end);
end;

begin
end.
