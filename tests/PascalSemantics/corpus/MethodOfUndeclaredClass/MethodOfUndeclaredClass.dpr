program MethodOfUndeclaredClass;

{$APPTYPE CONSOLE}

// A method's implementation of a class no scope declares, as dcc64 37.0 reads it: "';' expected but '.' found" at the
// dot, the routine then the name's before it, the rest of the heading skipped, its parameters and result type with it,
// its body bound as a routine's (Self and the parameters undeclared); a function's E2023 instead; E2004 for a later one
// of the name; forward after it skipped, the declarations after it the routine's body.

type
  TC = class
    procedure M;
  end;

procedure TC.M;
begin
end;

procedure TNope.M;
var
  I: Integer;
begin
  I := 'a';
  Self := nil;
end;

function TNope.F(X: Integer): Integer;
begin
  Result := 'b';
  X := 'c';
end;

function TAVeryLongUndeclaredName.F: Integer;
begin
  Result := 1;
end;

procedure TNope2.R(X: Integer); overload;
begin
  X := 'd';
end;

procedure TNope3.Inner.S;
begin
end;

procedure TNope4.SSSSSSSSSSSSSSS(X: Integer); stdcall;
begin
end;

procedure TNope5.Q(X: Integer;
  Y: Integer);
begin
  Y := 1;
end;

procedure Calls;
begin
  TNope2;
  TNope3;
end;

procedure TNope.Q; forward;

var
  J: Integer;

begin
  J := 'e';
  M;
end.
