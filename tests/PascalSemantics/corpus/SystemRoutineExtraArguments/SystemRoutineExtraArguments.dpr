program SystemRoutineExtraArguments;

{ A System routine dcc64 37.0 compiles itself given an argument beyond its last, as it reports it (TO-DO-PAS "Native
  Pascal: A System Routine's Extra Argument as dcc64 Reports It", its probes): E2029 "')' expected but ',' found" at
  the comma before it, the rest of the block skipped; SetLength's last its array's dimensions, a string's one. The
  corpus's SystemRoutineExtraArgumentsMore has the others. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; C: Char; B: Boolean; P: Pointer;
  D1: array of Integer; D2: array of array of Integer;

procedure PLength; begin I := Length(S, 1); I := 'a'; end;
procedure PSetLengthString; begin SetLength(S, 1, 2); I := 'a'; end;
procedure PSetLengthArray; begin SetLength(D1, 1, 2); I := 'a'; end;
procedure PSetLengthArrays; begin SetLength(D2, 1, 2); SetLength(D2, 1, 2, 3); I := 'a'; end;
procedure PCopy; begin S := Copy(S, 1, 2, 3); I := 'a'; end;
procedure PChr; begin C := Chr(65, 1); I := 'a'; end;
procedure POrd; begin I := Ord(C, I + 1); I := 'a'; end;
procedure PHigh; begin I := High(D1, 1); I := 'a'; end;
procedure PSizeOf; begin I := SizeOf(I, 1); I := 'a'; end;
procedure PAbs; begin I := Abs(I, 1) + 1; I := 'a'; end;
procedure PAssigned; begin B := Assigned(P, 1); I := 'a'; end;
procedure PHalt; begin Halt(1, I); I := 'a'; end;
procedure PVal; begin Val(S, I, I, 1); I := 'a'; end;
procedure PDelete; begin Delete(S, 1, 1, 1); I := 'a'; end;
procedure PInsert; begin Insert(S, S, 1, I); I := 'a'; end;
procedure PFillChar; begin FillChar(I, 1, 1, 1); I := 'a'; end;
procedure PRound; begin I := Round(1.5, 2); I := 'a'; end;
procedure PGetMem; begin GetMem(P, 4, 1); I := 'a'; end;

begin
  I := Length(S, 1);
  I := 'z';
end.
