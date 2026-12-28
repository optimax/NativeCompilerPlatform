program EmptyParenthesesOfSystemRoutines;

{ System routines called with empty parentheses (TO-DO-PAS "Native Pascal: Halt() and RunError() With Empty Parentheses"):
  Halt(), RunError() and the other routines dcc64 37.0 compiles itself, procedures and functions, Eof() and Eoln() too,
  are its E2029 "Expression expected but ')' found", Initialize() H2243 after it; UniqueString(), Sin() and Pos(),
  overloads of its System's source, E2250; Move() and ParamStr() E2035; Break() E2066; Exit(), Pi() and ParamCount()
  taken. }

{$APPTYPE CONSOLE}

var
  I: Integer;
  S: string;
  B: Boolean;
  X: Double;
  P: Pointer;
  A: TArray<Integer>;
  F: TextFile;
  PI1: PInteger;

procedure Stop;
begin
  Halt();
end;

procedure Fail;
begin
  RunError();
end;

procedure Leave;
begin
  Exit();
end;

begin
  Inc();
  SetLength();
  Assert();
  Close();
  New();
  Initialize();
  UniqueString();
  Move();
  for I := 1 to 2 do
    Break();
  I := Length();
  I := Ord();
  I := High();
  I := SizeOf();
  S := Copy();
  I := Default();
  P := TypeInfo();
  B := Eof();
  B := Eoln();
  X := Sin();
  I := Pos();
  S := ParamStr();
  X := Pi();
  I := ParamCount();
  Writeln(I, S, B, X, Length(A), P <> nil, PI1 <> nil);
  Stop;
  Fail;
  Leave;
  Close(F);
end.
