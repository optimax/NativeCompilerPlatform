program AssignedRefusedPlace;

{ Assigned given what it refuses, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2008's Place for Assigned Given
  a Value It Refuses, as dcc64", its probes): E2008 for a value it refuses (an integer, a string, a record, a function's
  value, a procedure's call, a name reported undeclared before) and E2036 for a routine's name, each where dcc64 has
  read the call, at the token after it, on that token's line where it is on a later line, wherever the call stands;
  an error of the next statement within 10 columns of that token left out; a refused atomic call's own E2008 first.
  Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  B: Boolean; I: Integer; O: TObject; S: string; R: record X: Integer; end;

procedure Q; begin end;
function FN: Integer; begin Result := 1; end;
procedure F(X: Boolean); begin end;

procedure Near; begin B := Assigned(1); I := 'a'; end;
procedure Apart; begin B := Assigned(1);           I := 'a'; end;
procedure OfInteger; begin B := Assigned(I); I := 'a'; end;
procedure OfString; begin B := Assigned(S); I := 'a'; end;
procedure OfRecord; begin B := Assigned(R); I := 'a'; end;
procedure Spaced; begin B := Assigned(1)  ; I := 'a'; end;
procedure Commented; begin B := Assigned(1){x}; I := 'a'; end;
procedure Farther; begin B := Assigned(1); I :=     'a'; end;
procedure Negated; begin B := not Assigned(1); I := 'a'; end;
procedure Operand; begin B := Assigned(1) and True; I := 'a'; end;
procedure Condition; begin if Assigned(1) then I := 'a'; end;
procedure Argument; begin WriteLn(Assigned(1)); I := 'a'; end;
procedure Parenthesized; begin B := (Assigned(1)); I := 'a'; end;
procedure Undeclared; begin B := Assigned(Lost); I := 'a'; end;
procedure UndeclaredAgain; begin B := Assigned(Lost2); B := Assigned(Lost2); I := 'a'; end;
procedure NextUndeclared; begin B := Assigned(1); I := Lost3; end;
procedure Twice; begin B := Assigned(1); B := Assigned(1); end;
procedure AfterAccepted; begin B := Assigned(O); B := Assigned(1); I := 'a'; end;
procedure Routine; begin B := Assigned(Q); I := 'a'; end;
procedure RoutineApart; begin B := Assigned(Q);  I := 'a'; end;
procedure Atomic; begin B := Assigned(AtomicExchange(O, nil)); I :='a'; end;
procedure NextLine; begin B := Assigned(1)
  ; I := 'a'; end;
procedure CloseNextLine; begin B := Assigned(1
  )
  ; end;
function InExit: Boolean; begin Exit(Assigned(1)
  ); end;
procedure InIf; begin if Assigned(1)
  then ; end;
procedure InWriteLn; begin WriteLn(Assigned(1)
  ); end;
procedure InParentheses; begin B := (Assigned(1)
  ); end;
procedure InNot; begin B := not Assigned(1)
  ; end;
procedure BeforeAnd; begin B := Assigned(1)
  and True; end;
procedure AfterAnd; begin B := True and Assigned(1)
  ; end;
procedure InWhile; begin while Assigned(1)
  do ; end;
procedure InCall; begin F(Assigned(1)
  ); end;
procedure InCase; begin case Assigned(1)
  of True: ; end; end;
procedure InUntil; begin repeat until Assigned(1)
  ; end;
procedure InOrd; begin I := Ord(Assigned(1)
  ); end;
procedure BeforeEquals; begin B := Assigned(1)
  = True; end;
procedure OfCharacter; begin B := Assigned('a')
  ; end;
procedure OfAtomic; begin B := Assigned(AtomicExchange(O, nil))
  ; end;
procedure OfRoutine; begin B := Assigned(Q)
  ; end;
procedure OfFunction; begin B := Assigned(FN)
  ; end;
procedure OfProcedureCall; begin B := Assigned(Q())
  ; end;
procedure OfFunctionCall; begin B := Assigned(FN())
  ; end;
procedure OfUndeclared; begin B := Assigned(Lost4); B := Assigned(Lost4)
  ; end;

begin
end.
