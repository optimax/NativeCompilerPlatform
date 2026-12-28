program ClassRoutineOfValueName;

{$APPTYPE CONSOLE}

// A class operator's, a constructor's or a destructor's implementation, a class one's too, named after a constant, a
// variable or an enumeration's value (class operator C.Add), as dcc64 37.0 reports it: E2037 for the name, where a
// procedure's or a function's, a class one's too, is E2004.

type
  TE = (EA, EB);

const
  C = 1;

var
  V: Integer;

class operator C.Add(X, Y: Integer): Integer; begin end;
class procedure V.M; begin end;
class function EA.N: Integer; begin end;
class operator V.Implicit(X: Integer): Integer; begin end;
constructor C.Create; begin end;
destructor C.Destroy; begin end;
constructor EA.Create(X: Integer); begin end;
class operator EB.Add(X, Y: Integer): Integer; begin end;
class destructor V.Done; begin end;
class constructor V.Make; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
