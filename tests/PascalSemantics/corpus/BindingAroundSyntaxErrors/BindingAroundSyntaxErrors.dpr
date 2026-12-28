program BindingAroundSyntaxErrors;
{ The binding's errors around a syntax error, as dcc64 37.0 reports them, binding as it parses (TO-DO-PAS "Native Pascal:
  The Parser's Recovery as dcc64's"): those before the first syntax error, and those of the declarations and blocks after
  it that have none, with the syntax errors in the order of their lines; a syntax error at most 10 columns after an error
  of the binding on its line is left out, as the binder leaves out its own (Missing2's expression). }
{$APPTYPE CONSOLE}

const
  Before = Missing1;

var
  I: Integer;

procedure Q;
begin
  I := 'a';
  I := Missing2 +;
end;

const
  After = Missing3;

var
  J: TMissing4;

function F: Integer;
begin
  Result := Missing5;
end;

begin
  I := Missing6;
end.
