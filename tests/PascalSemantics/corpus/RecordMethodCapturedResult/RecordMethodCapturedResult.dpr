program RecordMethodCapturedResult;
{ A record's method named on a function's Result given to a reference to procedure (TO-DO-PAS "Native Pascal: E2555 for
  a Record's Own Method Given to a Reference to Function in Its Methods"): dcc64 37.0 reports E2555 for Result at the
  function's end. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

var
  G: TRefProc;

procedure TRec.Show;
begin
  WriteLn(A);
end;

function Make: TRec;
begin
  Result.A := 1;
  G := Result.Show;
end;

begin
  Make;
end.
