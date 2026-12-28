program RecordMethodCapturedHelper;
{ A helper's method of a type that is no class given to a reference to procedure in the helper's methods (TO-DO-PAS
  "Native Pascal: E2555 for a Record's Own Method Given to a Reference to Function in Its Methods"): it takes the value it
  is named on by reference, so that dcc64 37.0 reports E2555 for Self at the method's end; a class helper's method it
  takes. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;

  TObj = class
    A: Integer;
    procedure Show;
  end;

  TObjHelper = class helper for TObj
    function GetShow: TRefProc;
  end;

  TIntHelper = record helper for Integer
    procedure Show;
    procedure Run;
  end;

var
  G: TRefProc;

procedure TObj.Show;
begin
  WriteLn(A);
end;

function TObjHelper.GetShow: TRefProc;
begin
  Result := Show;
end;

procedure TIntHelper.Show;
begin
  WriteLn(Self);
end;

procedure TIntHelper.Run;
begin
  G := Show;
end;

begin
end.
