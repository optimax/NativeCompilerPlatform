program SystemFileProceduresWithoutParentheses;

{ System's file procedures and others that need arguments named without parentheses as statements (TO-DO-PAS "Native Pascal: System Procedures Named Without Their Parentheses"):
  dcc64 37.0's E2029 "'(' expected" at the token after the name; at the end after the semicolon a second E2029
  after those of two arguments or more; Initialize and Finalize H2243 there too; UniqueString E2250; Move, an
  ordinary procedure to dcc64, E2035. }

{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;

var
  R: TRec;
  I: Integer;

procedure StatementInitialize;
begin
  Initialize;
end;

procedure StatementFinalize;
begin
  Finalize;
end;

procedure StatementAssign;
begin
  Assign;
end;

procedure StatementAssignFile;
begin
  AssignFile;
end;

procedure StatementReset;
begin
  Reset;
end;

procedure StatementRewrite;
begin
  Rewrite;
end;

procedure StatementAppend;
begin
  Append;
end;

procedure StatementClose;
begin
  Close;
end;

procedure StatementCloseFile;
begin
  CloseFile;
end;

procedure StatementErase;
begin
  Erase;
end;

procedure StatementRename;
begin
  Rename;
end;

procedure StatementSeek;
begin
  Seek;
end;

procedure StatementBlockRead;
begin
  BlockRead;
end;

procedure StatementBlockWrite;
begin
  BlockWrite;
end;

procedure StatementSetString;
begin
  SetString;
end;

procedure StatementUniqueString;
begin
  UniqueString;
end;

procedure StatementMove;
begin
  Move;
end;

begin
  I := 1;
  Writeln(I, R.A);
end.
