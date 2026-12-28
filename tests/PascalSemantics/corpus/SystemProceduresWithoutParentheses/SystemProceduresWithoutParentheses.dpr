program SystemProceduresWithoutParentheses;

{ System procedures that need arguments named without parentheses as statements (TO-DO-PAS "Native Pascal: System Procedures Named Without Their Parentheses"):
  dcc64 37.0's E2029 "'(' expected" at the token after the name; at the end after the semicolon a second E2029
  after those of two arguments or more, Identifier expected after New, none after Inc, Dec, Include, Exclude,
  Assert, Dispose and FreeMem. }

{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;

var
  R: TRec;
  I: Integer;

procedure StatementInc;
begin
  Inc;
end;

procedure StatementDec;
begin
  Dec;
end;

procedure StatementInclude;
begin
  Include;
end;

procedure StatementExclude;
begin
  Exclude;
end;

procedure StatementAssert;
begin
  Assert;
end;

procedure StatementNew;
begin
  New;
end;

procedure StatementDispose;
begin
  Dispose;
end;

procedure StatementSetLength;
begin
  SetLength;
end;

procedure StatementInsert;
begin
  Insert;
end;

procedure StatementDelete;
begin
  Delete;
end;

procedure StatementFillChar;
begin
  FillChar;
end;

procedure StatementGetMem;
begin
  GetMem;
end;

procedure StatementFreeMem;
begin
  FreeMem;
end;

procedure StatementReallocMem;
begin
  ReallocMem;
end;

procedure StatementStr;
begin
  Str;
end;

procedure StatementVal;
begin
  Val;
end;

begin
  I := 1;
  Writeln(I, R.A);
end.
