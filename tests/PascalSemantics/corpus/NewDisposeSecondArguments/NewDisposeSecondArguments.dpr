program NewDisposeSecondArguments;

{ New's and Dispose's second argument where it calls no constructor or destructor, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: Str's E2066 and New's or Dispose's Second Argument, as dcc64", its probes): one that starts with no
  name E2029 "Identifier expected", for Dispose "')' expected"; given with a pointer to no record or object type E2467,
  for Dispose to no object type E2019; after each the rest of the block skipped. The corpus's NewDisposeFirstArguments
  and NewDisposeNames have the others. }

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

procedure NewNumber;
begin
  New(P, 1);
  I := 'a';
end;

procedure DisposeNumber;
begin
  Dispose(P, 1);
  I := 'a';
end;

procedure NewOthers;
begin
  New(P, 'x');
  New(P, (I));
end;

procedure NewNegative; begin New(P, -1); I := 'a'; end;
procedure NewNil; begin New(P, nil); I := 'a'; end;
procedure NewAddress; begin New(P, @NewNil); I := 'a'; end;
procedure DisposeSet; begin Dispose(P, [1]); I := 'a'; end;
procedure DisposeParenthesized; begin Dispose(P, (I)); I := 'a'; end;
procedure NewThird; begin New(P, 1, 2); I := 'a'; end;
procedure NewObjectNumber; begin New(PO, 1); I := 'a'; end;
procedure DisposeObjectNumber; begin Dispose(PO, 1); I := 'a'; end;

procedure NewNoRecord;
begin
  New(P, I);
  I := 'a';
end;

procedure NewNoRecordExpression;
begin
  New(P, I + 1);
  I := 'a';
end;

procedure NewNoRecordThird;
begin
  New(P, I, 2);
  I := 'a';
end;

procedure NewPointerType;
begin
  New(PInteger, I);
  I := 'a';
end;

procedure NewOfNil;
begin
  New(nil, I);
  I := 'a';
end;

procedure DisposeNoObject;
begin
  Dispose(P, I);
  I := 'a';
end;

procedure DisposeRecord;
begin
  Dispose(PR, X);
  I := 'a';
end;

begin
  NewNumber; DisposeNumber; NewOthers; NewNegative; NewNil; NewAddress; DisposeSet; DisposeParenthesized; NewThird;
  NewObjectNumber; DisposeObjectNumber; NewNoRecord; NewNoRecordExpression; NewNoRecordThird; NewPointerType; NewOfNil;
  DisposeNoObject; DisposeRecord;
end.
