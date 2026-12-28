program FlowAfterExit;

{ The data flow's hints and warnings of the statements after an Exit, as dcc64 37.0 gives them (TO-DO-PAS "Native
  Pascal: The Data Flow's Hints Where Section 16, Item 48 Still Leaves Them", its probes): the statements after an Exit
  in its list are followed from it, and go on after the list as any, where nothing else reaches them; an Exit last in
  its list goes on to nothing more. H2077 for a value given there that nothing reads; W1036 for a variable read there
  with no value, at the read, and at the block's end where only they bring a read after them no value. After raise,
  Halt, Break and Continue nothing is followed. }

{$APPTYPE CONSOLE}

var
  G: Integer;

procedure ExitThenRead;
var I: Integer;
begin
  I := 5;
  Exit;
  WriteLn(I);
end;

procedure RaiseThenRead;
var I: Integer;
begin
  I := 5;
  raise TObject.Create;
  WriteLn(I);
end;

procedure DeadUninit;
var I: Integer;
begin
  Exit;
  WriteLn(I);
end;

procedure HaltThenRead;
var I: Integer;
begin
  I := 5;
  Halt;
  WriteLn(I);
end;

procedure BreakDeadUninit;
var I, K: Integer;
begin
  for K := 1 to 3 do
  begin
    Break;
    WriteLn(I);
  end;
end;

procedure ExitValueThenRead;
var I: Integer;
begin
  I := 5;
  if G > 0 then Exit;
  I := 6;
  Exit;
  I := 7;
end;

function FuncExit: Integer;
begin
  Result := 1;
  Exit;
  Result := 2;
end;

procedure ExitInTry;
var I: Integer;
begin
  I := 1;
  try
    Exit;
    WriteLn(I);
  finally
    WriteLn(2);
  end;
end;

procedure ExitThenAssign;
var I: Integer;
begin
  I := 1;
  if G > 0 then
  begin
    Exit;
    I := 2;
  end;
  WriteLn(I);
end;

function CaseElseExit(C: Char): Integer;
var D: Integer;
begin
  case C of
    '0'..'9': D := Ord(C) - 48;
  else
    Exit(0);
  end;
  Result := D;
end;

procedure IfExit;
var D: Integer;
begin
  if G > 0 then
    D := 1
  else
    Exit;
  WriteLn(D);
end;

procedure IfExitBegin;
var D: Integer;
begin
  if G > 0 then
    D := 1
  else
  begin
    Exit;
  end;
  WriteLn(D);
end;

procedure BothExit;
var D: Integer;
begin
  if G > 0 then Exit else Exit;
  WriteLn(D);
end;

procedure InBranchThenOn;
var D: Integer;
begin
  if G > 0 then
  begin
    Exit;
    WriteLn(G);
  end
  else
    D := 2;
  WriteLn(D);
end;

procedure ExitThenDefine;
var D: Integer;
begin
  if G > 0 then
  begin
    Exit;
    D := 1;
  end
  else
    D := 2;
  WriteLn(D);
end;

procedure ExitInLoopThenOn;
var D, I: Integer;
begin
  D := 0;
  for I := 1 to G do
  begin
    if I = 3 then
    begin
      Exit;
      WriteLn(I);
    end;
    D := I;
  end;
  WriteLn(D);
end;

procedure ExitThenReadInBranch;
var D: Integer;
begin
  if G > 0 then
  begin
    Exit;
    WriteLn(D);
  end;
  D := 1;
  WriteLn(D);
end;

begin
  ExitThenRead; RaiseThenRead; DeadUninit; HaltThenRead; BreakDeadUninit; ExitValueThenRead; WriteLn(FuncExit);
  ExitInTry; ExitThenAssign; WriteLn(CaseElseExit('1')); IfExit; IfExitBegin; BothExit; InBranchThenOn;
  ExitThenDefine; ExitInLoopThenOn; ExitThenReadInBranch;
end.
