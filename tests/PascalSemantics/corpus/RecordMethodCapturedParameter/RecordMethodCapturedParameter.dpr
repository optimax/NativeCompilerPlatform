program RecordMethodCapturedParameter;
{ A record's method named on a var parameter's field, through a with statement, given to a reference to procedure in a
  nested routine (TO-DO-PAS "Native Pascal: E2555 for a Record's Own Method Given to a Reference to Function in Its
  Methods"): the method takes the record by reference, the caller's variable, so that dcc64 37.0 reports E2555 for the
  parameter at the outermost routine's end; an outer routine's local it takes. Written for these checks; dcc64 37.0's
  lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TInner = record
    B: Integer;
    procedure Show;
  end;

  TRec = record
    Inner: TInner;
  end;

procedure Take(P: TRefProc);
begin
  P();
end;

procedure TInner.Show;
begin
  WriteLn(B);
end;

procedure Outer;
var
  X: TRec;

  procedure OfLocal;
  begin
    Take(X.Inner.Show);
  end;

  procedure OfParameter(var R: TRec);
  begin
    with R do
      Take(Inner.Show);
  end;

begin
  OfLocal;
  OfParameter(X);
end;

begin
  Outer;
end.
