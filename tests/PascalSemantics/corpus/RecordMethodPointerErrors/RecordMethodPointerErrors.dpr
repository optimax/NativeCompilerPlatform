program RecordMethodPointerErrors;

{$APPTYPE CONSOLE}

// A record's methods given where dcc64 37.0 refuses them as procedural values (TO-DO-PAS "Native Pascal: A Record's Method
// Taking Self as a Procedural Value"): a method named on its type, given to a plain procedural type, of other parameters,
// a function given to a procedure's method pointer, a static class method given to a method pointer, and @ of a record's
// method; a function's result's method and a record's method given to a reference to function, which dcc64 takes. dcc64's
// lines and messages. Written for these checks.

type
  TShow = function(N: Integer): string of object;
  TPlain = function(N: Integer): string;
  TRefShow = reference to function(N: Integer): string;
  TProcM = procedure of object;

  TRec = record
    A: Integer;
    function Show(N: Integer): string;
    function Other(const S: string): string;
    class function Twice(N: Integer): string; static;
  end;

function TRec.Show(N: Integer): string;
begin
  Result := '';
end;

function TRec.Other(const S: string): string;
begin
  Result := S;
end;

class function TRec.Twice(N: Integer): string;
begin
  Result := '';
end;

function Make: TRec;
begin
  Result.A := 1;
end;

var
  R: TRec;
  P: TShow;
  F: TPlain;
  G: TRefShow;
  B: TProcM;

begin
  P := TRec.Show;
  F := R.Show;
  P := R.Other;
  B := R.Show;
  P := R.Twice;
  G := R.Show;
  P := Make.Show;
  P := @R.Show;
  WriteLn(R.A);
end.
