program RecordMethodCapturedMainBlockAfterError;
{ A record's method named on an anonymous method's own var parameter given to a reference to procedure in the program's
  block, an error after it (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method's Own Parameter in a Program's Block
  or a Unit's Initialization, as dcc64", its probes): dcc64 37.0 reports no E2555 at the block's end after an error.
  Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefVar = reference to procedure(var R: TRec);

var
  G: TRefProc;
  V: TRefVar;
  J: Integer;

procedure TRec.Show;
begin
  WriteLn(A);
end;

begin
  V := procedure(var R: TRec)
    begin
      G := R.Show;
    end;
  J := 'x';
end.
