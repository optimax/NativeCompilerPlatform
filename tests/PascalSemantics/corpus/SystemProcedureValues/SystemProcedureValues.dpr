program SystemProcedureValues;

// System's procedures that the compiler implements itself, named alone or called, where a value is wanted: no value, as
// a procedure's call, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: System Procedures Given to a Record as
// Values"): E2010 naming it 'procedure, untyped pointer or untyped parameter', a record's too, E2012 as a condition, E2001
// as a case's selector, E2008 or E2015 beside an operator, E2054 written, E2089 cast, E2018 a with statement's object,
// E2197 to a var parameter, E2250 among overloads; Exit's value in the main block E2025; Break and Continue outside a loop
// E2097, with parentheses in one E2066.

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
  end;
  TColor = (Red, Green);
  TInts = array of Integer;
  TProc = procedure;
  PInt = ^Integer;

procedure TakeRec(const R: TRec);
begin
end;

procedure TakeInt(I: Integer);
begin
end;

procedure TakeVar(var I: Integer);
begin
end;

procedure TakeOver(I: Integer); overload;
begin
end;

procedure TakeOver(const S: string); overload;
begin
end;

function F: Integer;
begin
  Result := Halt;
  Exit(WriteLn);
  Result := Exit(1);
end;

var
  R: TRec;
  I: Integer;
  S: string;
  B: Boolean;
  V: Variant;
  P: Pointer;
  C: TColor;
  A: TInts;
  Q: TProc;
  SS: ShortString;
  PN: PInt;
  T: TextFile;
  Bytes: set of Byte;
begin
  R := WriteLn;
  R := Halt;
  R := Write;
  R := ReadLn;
  R := Exit;
  R := RunError;
  TakeRec(WriteLn);
  TakeRec(Halt);
  I := WriteLn;
  S := ReadLn;
  B := Read;
  V := Halt;
  P := RunError;
  C := Exit;
  A := Write;
  SS := Halt;
  Q := Halt;
  TakeInt(WriteLn);
  TakeVar(WriteLn);
  TakeOver(Halt);
  if Halt then ;
  while WriteLn do ;
  case Halt of 1: ; end;
  I := Halt + 1;
  B := Halt = Halt;
  B := not Halt;
  I := -WriteLn;
  WriteLn(Halt);
  I := Ord(Halt);
  I := Length(WriteLn);
  I := Integer(Halt);
  for I := Halt to 2 do ;
  R := (Halt);
  I := (WriteLn);
  with Halt do ;
  B := Assigned(Halt);
  I := High(Halt);
  B := Halt in [1];
  I := Halt(1);
  I := WriteLn('x');
  R := Exit(1);
  I := Exit();
  I := Inc(I);
  R := Dec(I);
  B := Include(Bytes, 1);
  I := New(PN);
  R := SetLength(S, 1);
  I := FillChar(R, 4, 0);
  I := Move(R, R, 4);
  B := Assert(True);
  I := UniqueString(S);
  I := RunError(1);
  I := ReadLn(T);
  I := Write(T, I);
  R := Break;
  TakeRec(Break);
  R := Break();
  Continue();
  (Break);
  if Continue then ;
  repeat
    B := Break;
  until Continue;
  while Break do ;
  for I := Continue to 2 do ;
  while I = 0 do
  begin
    I := Break;
    R := Continue;
    TakeRec(Break);
    if Continue then ;
    I := Break();
    R := Continue();
    (Continue);
    Break();
    Break(1);
    I := (Break);
  end;
  Continue(2);
end.
