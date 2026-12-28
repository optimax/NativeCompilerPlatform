program RecordMethodCapturedMainBlock;
{ A record's method named on an anonymous method's own var parameter, and then on another's out parameter, given to a
  reference to procedure, the anonymous methods in the program's block (TO-DO-PAS "Native Pascal: E2555 for an Anonymous
  Method's Own Parameter in a Program's Block or a Unit's Initialization, as dcc64", its probes): dcc64 37.0 reports
  E2555 for the first parameter alone at the block's end. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefVar = reference to procedure(var R: TRec);
  TRefOut = reference to procedure(out Q: TRec);

var
  G: TRefProc;
  V: TRefVar;
  W: TRefOut;

procedure TRec.Show;
begin
  WriteLn(A);
end;

begin
  V := procedure(var R: TRec)
    begin
      G := R.Show;
    end;
  W := procedure(out Q: TRec)
    begin
      G := Q.Show;
    end;
  WriteLn(1);
end.
