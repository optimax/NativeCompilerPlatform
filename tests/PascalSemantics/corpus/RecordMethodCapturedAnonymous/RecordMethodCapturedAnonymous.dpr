program RecordMethodCapturedAnonymous;
{ A record's method named on an anonymous method's own var parameter, an element of an open array parameter's, given to a
  reference to procedure (TO-DO-PAS "Native Pascal: E2555 for a Record's Own Method Given to a Reference to Function in
  Its Methods"): dcc64 37.0 reports E2555 for the parameter at the end of the routine around the anonymous method, not at
  the name as for a variable around it. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefOpen = reference to procedure(const L: array of TRec);

var
  G: TRefProc;

procedure TRec.Show;
begin
  WriteLn(A);
end;

function Get: TRefOpen;
begin
  Result := procedure(const L: array of TRec)
    begin
      G := L[0].Show;
    end;
end;

begin
  Get;
end.
