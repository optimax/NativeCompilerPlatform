program RecordMethodCapturedMainBlockNested;
{ A record's method named on an anonymous function's Result given to a reference to procedure, the anonymous function in
  another anonymous method in the program's block (TO-DO-PAS "Native Pascal: E2555 for an Anonymous Method's Own
  Parameter in a Program's Block or a Unit's Initialization, as dcc64", its probes): dcc64 37.0 reports E2555 for Result
  at the block's end. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefFunc = reference to function: TRec;

var
  G, H: TRefProc;
  V: TRefFunc;

procedure TRec.Show;
begin
  WriteLn(A);
end;

begin
  H := procedure
    begin
      V := function: TRec
        begin
          G := Result.Show;
        end;
    end;
end.
