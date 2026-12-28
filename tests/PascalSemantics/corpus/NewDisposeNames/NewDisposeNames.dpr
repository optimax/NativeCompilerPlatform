program NewDisposeNames;

{ New's and Dispose's second argument of a pointer to a record or object type, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: Str's E2066 and New's or Dispose's Second Argument, as dcc64", its probes): a name the type has no
  member of E2601 or E2602, after which dcc64 reads on, of a bare name, else as after until; a field E2079 and E2080, a
  record's too. }

{$APPTYPE CONSOLE}

type
  TObj = object
    X: Integer;
    constructor Init;
    destructor Done;
  end;
  PObj = ^TObj;
  TRec = record X: Integer; end;
  PRec = ^TRec;

constructor TObj.Init; begin end;
destructor TObj.Done; begin end;

var
  I: Integer; P: PInteger; PO: PObj; PR: PRec;

procedure Names;
begin
  New(PR, I);
  New(PO, I);
  Dispose(PO, I);
  New(PR, Missing);
  Dispose(PO, Missing); I := 'a';
  New(PR, X);
  New(PO, X);
  New(PO, Done);
  Dispose(PO, X);
  I := 'b';
end;

procedure NameCalled;
begin
  New(PO, Missing(1)); I := 'a';
end;

procedure NameQualified;
begin
  New(PO, Missing.X);
  I := 'a';
end;

procedure Taken;
begin
  New(PO, Init);
  Dispose(PO, Done);
  PO := New(PObj, Init);
end;

begin
  Names; NameCalled; NameQualified; Taken;
end.
