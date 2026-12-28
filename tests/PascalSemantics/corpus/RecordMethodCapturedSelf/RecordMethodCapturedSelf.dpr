program RecordMethodCapturedSelf;
{ A record's own method given to a reference to function in its methods (TO-DO-PAS "Native Pascal: E2555 for a Record's
  Own Method Given to a Reference to Function in Its Methods"): the method takes the record it is named on by reference, so
  that dcc64 37.0 reports E2555 for Self at the method's end, the first such once, and the errors after it; a class's method,
  a record's static method, a method pointer of object, and a record's method named on a local, a value or const parameter
  or a global it takes. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TRefProc = reference to procedure;
  TRefFunc = reference to function(N: Integer): string;
  TProcM = procedure of object;

  TRec = record
    A: Integer;
    procedure Show;
    function Twice(N: Integer): string;
    class procedure Note; static;
    function GetPointer: TProcM;
    function GetStatic: TRefProc;
    function GetShow: TRefProc;
    function GetTwice: TRefFunc;
  end;

  TObj = class
    A: Integer;
    procedure Show;
    function GetShow: TRefProc;
  end;

var
  GR: TRec;
  I: Integer;

procedure TRec.Show;
begin
  WriteLn(A);
end;

function TRec.Twice(N: Integer): string;
begin
  Result := '';
end;

class procedure TRec.Note;
begin
end;

function TRec.GetPointer: TProcM;
begin
  Result := Show;
end;

function TRec.GetStatic: TRefProc;
begin
  Result := Note;
end;

procedure TObj.Show;
begin
  WriteLn(A);
end;

function TObj.GetShow: TRefProc;
begin
  Result := Show;
end;

function OfLocal: TRefProc;
var
  R: TRec;
begin
  R.A := 1;
  Result := R.Show;
end;

function OfValue(R: TRec; const C: TRec): TRefProc;
begin
  Result := R.Show;
  Result := C.Show;
  Result := GR.Show;
end;

function TRec.GetShow: TRefProc;
begin
  Result := Show;
end;

function TRec.GetTwice: TRefFunc;
begin
  Result := Self.Twice;
end;

begin
  I := 'a';
end.
