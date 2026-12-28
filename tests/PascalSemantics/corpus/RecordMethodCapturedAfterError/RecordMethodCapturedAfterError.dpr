program RecordMethodCapturedAfterError;
{ A record's own method given to a reference to procedure in its methods after an error (TO-DO-PAS "Native Pascal: E2555
  for a Record's Own Method Given to a Reference to Function in Its Methods"): dcc64 37.0 reports no E2555 at the method's
  end where an error came before it, in the unit or in the method itself, after the value too. Written for these checks;
  dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
    function GetShow: TRefProc;
    function GetSelfShow: TRefProc;
  end;

var
  I: Integer;

procedure TRec.Show;
begin
  WriteLn(A);
end;

function TRec.GetShow: TRefProc;
begin
  Result := Show;
  I := 'a';
end;

function TRec.GetSelfShow: TRefProc;
begin
  Result := Self.Show;
end;

begin
end.
