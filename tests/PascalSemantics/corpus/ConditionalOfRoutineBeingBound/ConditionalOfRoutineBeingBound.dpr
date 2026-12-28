program ConditionalOfRoutineBeingBound;
{ A conditional expression whose values both name the routine being compiled, or a routine it is nested in (TO-DO-PAS
  "Native Pascal: What Follows a System Routine's Extra Argument Ended at a Bracket, Read as dcc64"): dcc64 37.0 takes it
  as the routine's procedural value, not called, E2010 naming it 'Procedure' where an Integer, a string, a Pointer or a
  Variant is wanted, in parentheses too, a method's 'Procedure of object', E2012 as a condition, E2054 written; a nested
  routine's is E2094; a function's is its call. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TProc = procedure;
  TFoo = class
    procedure M;
  end;

var
  I: Integer;
  S: string;
  B: Boolean;
  P: Pointer;
  PF: TProc;
  V: Variant;

procedure TakeI(X: Integer);
begin
end;

procedure TakeP(X: TProc);
begin
end;

procedure R;
begin
  I := if B then R else R;
  I := 'x1';
  S := if B then R else R;
  I := 'x2';
  TakeI(if B then R else R);
  I := 'x3';
  P := if B then R else R;
  I := 'x4';
  if (if B then R else R) then;
  I := 'x5';
  WriteLn(if B then R else R);
  I := 'x6';
  I := if B then R else R                ;
  I := 'x7';
  PF := if B then R else R;
  I := 'x8';
  TakeP(if B then R else R);
  I := 'x9';
  V := if B then R else R;
  I := 'x10';
  I := (if B then R else R);
  I := 'x11';
end;

function F: Integer;
begin
  I := if B then F else F;
  I := 'y1';
  Result := if B then F else F;
  I := 'y2';
  P := if B then F else F;
  I := 'y3';
end;

procedure TFoo.M;
begin
  I := if B then M else M;
  I := 'z1';
end;

procedure Outer;

  procedure Inner;
  begin
    I := if B then Inner else Inner;
    I := 'z2';
    I := if B then Outer else Outer;
    I := 'z3';
  end;

begin
  Inner;
end;

begin
  R;
  F;
  Outer;
end.
