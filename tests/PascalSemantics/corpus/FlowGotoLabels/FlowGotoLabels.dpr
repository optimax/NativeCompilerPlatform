program FlowGotoLabels;

{ The data flow's hints and warnings in a block with goto statements and labels, as dcc64 37.0 gives them (TO-DO-PAS
  "Native Pascal: The Data Flow's Hints Where Section 16, Item 48 Still Leaves Them", its probes): a goto goes on to its
  label, and the statement before a label too, as any branch and join; a goto to the label of the statement after it as
  no goto. H2077 for a value a goto passes by and for one given after a goto, where nothing reaches it; W1036 for a
  variable a goto passes by the assignment of, at the block's end where only a goto brings its read no value (at the
  finalization of a unit's initialization), at the read where the block's start does without a goto. }

{$APPTYPE CONSOLE}

uses
  FlowGotoLabelsUnit;

var
  G: Integer;

procedure Passed;
label L;
var I, J: Integer;
begin
  I := 1;
  goto L;
  I := 2;
L:
  J := 3;
end;

procedure Backward;
label L;
var I: Integer;
begin
  I := 0;
L:
  I := I + 1;
  if I < 10 then goto L;
end;

procedure Skipped;
label L;
var I, K: Integer;
begin
  goto L;
  I := 5;
L:
  K := I;
  WriteLn(K);
end;

procedure Branches;
label L1, L2;
var I: Integer;
begin
  I := 1;
  if G > 0 then goto L1;
  I := 2;
  goto L2;
L1:
  WriteLn(I);
L2:
end;

procedure Unused;
label L;
var I, J: Integer;
begin
  WriteLn(I);
  J := 7;
L: ;
  J := 8;
end;

procedure Conditional;
label L;
var I, J: Integer;
begin
  I := 1;
  if I > 0 then goto L;
  WriteLn(J);
L:
  WriteLn(I);
end;

procedure OutOfLoop;
label Done;
var I, K: Integer;
begin
  K := 0;
  for I := 1 to 10 do
  begin
    if I = G then goto Done;
    K := I;
  end;
  K := 1;
Done:
  WriteLn(K);
end;

procedure Numbered;
label 10, 20;
var I, J: Integer;
begin
  J := 1;
  goto 20;
10:
  I := 1;
20:
  WriteLn(J, I);
end;

procedure InCase;
label L;
var I, J: Integer;
begin
  case G of
    1: begin J := 1; goto L; end;
    2: J := 2;
  end;
  WriteLn(J);
L:
  I := 4;
end;

procedure AfterJoin;
label L;
var I: Integer;
begin
  if G > 0 then goto L;
  I := 5;
L:
  if G > 1 then WriteLn(1);
  WriteLn(I);
  WriteLn(2);
end;

procedure InBranch;
label L;
var I: Integer;
begin
  if G > 0 then goto L;
  I := 5;
L:
  if G > 1 then WriteLn(I);
  WriteLn(2);
end;

procedure OnlyGotos;
label L;
var I: Integer;
begin
  if G > 0 then goto L;
  if G > 2 then goto L;
  I := 5;
  Exit;
L:
  WriteLn(I);
  WriteLn(3);
end;

procedure OneGotoNoFall;
label L;
var I: Integer;
begin
  if G > 0 then
  begin
    I := 1;
    goto L;
  end;
  Exit;
L:
  WriteLn(I);
end;

procedure LoopBack;
label L;
var I: Integer;
begin
L:
  WriteLn(I);
  I := 1;
  if G > 0 then goto L;
end;

procedure BothReads;
label L;
var I: Integer;
begin
  if G > 0 then goto L;
  WriteLn(I);
L:
  WriteLn(I);
end;

procedure TwoVariables;
label L;
var I, J: Integer;
begin
  if G > 0 then goto L;
  I := 1;
L:
  WriteLn(J);
  WriteLn(I);
end;

function Assigned: Integer;
label L;
var I: Integer;
begin
  if G > 0 then goto L;
  I := 2;
L:
  Result := I;
end;

procedure NextLabel;
label L;
var I, J: Integer;
begin
  goto L;
L: ;
  WriteLn(I);
end;

procedure NextLabelTwice;
label L, M;
var I: Integer;
begin
  goto L;
L:
  goto M;
M:
  WriteLn(I);
end;

procedure DeadRead;
label L;
var I: Integer;
begin
  goto L;
  WriteLn(I);
L:
end;

label Main;
var
  K: Integer;

begin
  Passed; Backward; Skipped; Branches; Unused; Conditional; OutOfLoop; Numbered; InCase;
  AfterJoin; InBranch; OnlyGotos; OneGotoNoFall; LoopBack; BothReads; TwoVariables; WriteLn(Assigned);
  NextLabel; NextLabelTwice; DeadRead; Touch;
  if ParamCount > 0 then goto Main;
  K := 5;
Main:
  WriteLn(K);
end.
