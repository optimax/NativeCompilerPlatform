program AnonymousNestedRoutinesInNested;
{ An anonymous method in a nested routine naming that nested routine itself, a sibling and a routine nested in it, which
  dcc64 37.0 refuses with E2555 at each name (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method Naming a Nested
  Routine"); the global routine around them and a method it may name. dcc64 reports E2555 only for the first anonymous
  method that has one, where no error came before it, which this program keeps to. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TFoo = class
    procedure Method;
  end;

procedure TFoo.Method;
begin
end;

procedure Outer(Foo: TFoo);
var
  P: TProc;

  procedure Sibling;
  begin
  end;

  procedure Middle;
  var
    Q: Pointer;

    function Deep: Integer;
    begin
      Result := 0;
    end;

  begin
    P := procedure
      var
        X: Integer;
      begin
        Middle;
        Sibling;
        X := Deep;
        Q := @Deep;
        Outer(Foo);
        Foo.Method;
      end;
  end;

begin
  Middle;
end;

begin
  Outer(nil);
end.
