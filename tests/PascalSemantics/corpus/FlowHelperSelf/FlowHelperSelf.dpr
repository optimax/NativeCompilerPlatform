program FlowHelperSelf;

{ A variable given to a helper's method or property as its Self, by reference: nothing hinted of it after, as of a var
  argument, SysUtils' helpers' too; a class or static method of the helper takes no Self and reads nothing.
  (TO-DO-PAS "Native Pascal: H2077, H2164 and W1037 for Every Variable, as dcc64", its probes of dcc64 37.0.) }

{$APPTYPE CONSOLE}

uses
  SysUtils;

procedure BySystemHelper;
var N: Integer;
begin
  N := 42;
  WriteLn(N.ToString);
  N := StrToInt('5');
end;

type
  THelper = record helper for Integer
    function Twice: Integer;
    class function Zero: Integer; static;
    property Doubled: Integer read Twice;
  end;

function THelper.Twice: Integer; begin Result := Self * 2; end;
class function THelper.Zero: Integer; begin Result := 0; end;

procedure ByMethod;
var N: Integer;
begin
  N := 1;
  N := 2;
  WriteLn(N.Twice);
  N := 3;
end;

procedure ByProperty;
var N: Integer;
begin
  N := 1;
  WriteLn(N.Doubled);
  N := 3;
end;

procedure Parenthesized;
var N: Integer;
begin
  N := 1;
  WriteLn((N).Twice);
  N := 3;
end;

procedure ByStatic;
var N: Integer;
begin
  N := 1;
  WriteLn(N.Zero);
  N := 3;
end;

procedure NoSelf;
var N: Integer;
begin
  N := 1;
  WriteLn(N);
  N := 3;
end;

begin
  BySystemHelper;
  ByMethod;
  ByProperty;
  Parenthesized;
  ByStatic;
  NoSelf;
end.
