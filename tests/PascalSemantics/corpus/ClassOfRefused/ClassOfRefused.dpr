program ClassOfRefused;
{ Class references where dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: class of Where dcc64 Refuses It or Binds Its
  Name"): a hint after the class, "';' expected", the hint read as the next declaration's name, whose '=' dcc64 then
  wants at the token after it; a class reference or a pointer type as a parameter's or a result's type, "Identifier
  expected", the tokens up to the semicolon or the list's end skipped, the parameters after it read; and the name after a
  dot that follows a type's name, which dcc64 takes for the declaration's semicolon, declared as the next declaration's,
  so that a variable of it is no error. }
{$APPTYPE CONSOLE}

type
  TOuter = class
  type
    TInner = class end;
  end;

type
  TDeprecated = class of TObject deprecated;
  TExperimental = class of TObject experimental;

type
  TNested = class of TOuter.TInner;

procedure TakesClass(X: class of TObject; Y: Integer);
begin
  WriteLn(Y);
end;

procedure TakesPointer(const P: ^Integer);
begin
end;

function GivesClass: class of TObject;
begin
end;

type
  TProc = procedure(X: class of TObject);

var
  V: TInner;

begin
  WriteLn(1);
end.
